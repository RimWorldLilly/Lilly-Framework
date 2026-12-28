using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Lilly.Framework.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.Patches
{
    /// <summary>Coordinates layout changes while the vanilla main-menu controls are drawn.</summary>
    internal static class MainMenuButtonPatchState
    {
        [ThreadStatic] internal static bool DrawingMainMenu;
        [ThreadStatic] internal static bool DrawingPrimaryList;
        [ThreadStatic] internal static bool DrawingRegisteredButton;

        internal static Vector2 ScrollPosition;

        internal static void BeginMainMenu()
        {
            DrawingMainMenu = true;
            DrawingPrimaryList = false;
        }

        internal static void EndMainMenu()
        {
            DrawingPrimaryList = false;
            DrawingMainMenu = false;
        }
    }

    [HarmonyPatch]
    internal static class MainMenuDrawerLayoutPatch
    {
        private static MethodBase TargetMethod()
        {
            Type type = AccessTools.TypeByName("RimWorld.MainMenuDrawer");
            return AccessTools.Method(type, "DoMainMenuControls", new[] { typeof(Rect), typeof(bool) });
        }

        private static bool columnWidthConstantFound;

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo columnWidthGetter = AccessTools.PropertyGetter(
                typeof(MainMenuButtonRegistry),
                nameof(MainMenuButtonRegistry.ColumnWidth));
            bool replaced = false;

            foreach (CodeInstruction instruction in instructions)
            {
                if (!replaced
                    && instruction.opcode == OpCodes.Ldc_R4
                    && instruction.operand is float constant
                    && Mathf.Abs(constant - 170f) < 0.01f)
                {
                    yield return new CodeInstruction(OpCodes.Call, columnWidthGetter);
                    replaced = true;
                    continue;
                }

                yield return instruction;
            }

            columnWidthConstantFound = replaced;
            if (!replaced)
                Log.Warning("[Lilly Framework] Could not locate the vanilla 170px main-menu column width. The title-menu width adjustment may be incomplete for this game build.");
        }

        private static void Prefix(ref Rect rect)
        {
            MainMenuButtonPatchState.BeginMainMenu();

            float addedWidth = MainMenuButtonRegistry.ColumnWidth - 170f;
            if (addedWidth <= 0f)
                return;

            // The vanilla controls are centered as a single group. Expand equally on both sides.
            rect.x -= addedWidth * 0.5f;
            rect.width += addedWidth;
        }

        private static void Postfix()
        {
            MainMenuButtonPatchState.EndMainMenu();
        }

        private static Exception Finalizer(Exception __exception)
        {
            MainMenuButtonPatchState.EndMainMenu();
            return __exception;
        }
    }

    [HarmonyPatch]
    internal static class MainMenuOptionListingPatch
    {
        private const float ScrollbarWidth = 16f;
        private const float VanillaOptionSpacing = 7f;

        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(
                typeof(OptionListingUtility),
                "DrawOptionListing",
                new[] { typeof(Rect), typeof(List<ListableOption>) });
        }

        private static readonly HashSet<string> MissingTargetWarnings =
            new HashSet<string>(StringComparer.Ordinal);

        private static bool ContainsLabel(
            List<ListableOption> options,
            string expectedLabel)
        {
            if (options == null || string.IsNullOrWhiteSpace(expectedLabel))
                return false;

            string expected = expectedLabel.Trim();
            foreach (ListableOption option in options)
            {
                if (option == null || option.label == null)
                    continue;

                if (string.Equals(
                        option.label.Trim(),
                        expected,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool HasPawnEditorTitleMenuRenderer(MethodBase originalMethod)
        {
            // Pawn Editor replaces DrawOptionListing with its own scroll view and
            // returns false from its Prefix. We must inject registered ListableOptions
            // before that Prefix executes, but must not open a second scroll view.
            // This check is limited to the title-screen sandbox state: when returning
            // to the title screen with a Game instance retained, Pawn Editor delegates
            // drawing back to the normal Framework path.
            if (Current.ProgramState != ProgramState.Entry || Current.Game != null)
                return false;

            HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(originalMethod);
            if (patchInfo == null || patchInfo.Prefixes == null)
                return false;

            foreach (Patch patch in patchInfo.Prefixes)
            {
                if (patch != null &&
                    string.Equals(patch.owner, "Lilly.PawnEditor", StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        [HarmonyPriority(Priority.First)]
        private static void Prefix(
            ref Rect rect,
            List<ListableOption> optList,
            MethodBase __originalMethod)
        {
            // Identify the menu list from its contents instead of depending on a
            // separate MainMenuDrawer prefix having run first. The previous gate
            // could silently suppress all contributed buttons when that prefix did
            // not match the current game's MainMenuDrawer signature or call order.
            if (Current.ProgramState != ProgramState.Entry || optList == null)
                return;

            List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations =
                MainMenuButtonRegistry.GetVisibleButtons();
            if (registrations.Count == 0)
                return;

            string newColonyLabel = "NewColony".Translate().ToString();
            bool isPrimaryMainMenuList = ContainsLabel(optList, newColonyLabel);

            // A consumer that inserts before a known vanilla item provides a second,
            // more direct way to identify the primary list. This keeps the button
            // visible even if the NewColony label is changed by a game update or
            // another mod.
            if (!isPrimaryMainMenuList)
            {
                foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration
                    in registrations)
                {
                    if (ContainsLabel(optList, registration.TargetButtonLabel))
                    {
                        isPrimaryMainMenuList = true;
                        break;
                    }
                }
            }

            if (!isPrimaryMainMenuList)
                return;

            // Some game builds or menu extensions may reuse the option list instance.
            // Remove our previous frame's options before rebuilding the current list.
            optList.RemoveAll(option => option is RegisteredMainMenuListableOption);

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration
                in registrations)
            {
                var registeredOption =
                    new RegisteredMainMenuListableOption(registration.Button);

                int insertIndex = -1;
                if (!string.IsNullOrWhiteSpace(registration.TargetButtonLabel))
                {
                    string targetLabel = registration.TargetButtonLabel.Trim();
                    insertIndex = optList.FindIndex(option =>
                        option != null
                        && !(option is RegisteredMainMenuListableOption)
                        && option.label != null
                        && string.Equals(
                            option.label.Trim(),
                            targetLabel,
                            StringComparison.OrdinalIgnoreCase));
                }

                if (insertIndex >= 0)
                {
                    optList.Insert(insertIndex, registeredOption);
                }
                else
                {
                    // Keep the action available if a third-party menu replaces the
                    // target label. Warn once so a missing target can be diagnosed.
                    optList.Add(registeredOption);
                    lock (MissingTargetWarnings)
                    {
                        if (MissingTargetWarnings.Add(registration.Button.Id))
                        {
                            Log.Warning(
                                "[Lilly Framework] Main-menu target label '" +
                                registration.TargetButtonLabel +
                                "' was not found for button '" +
                                registration.Button.Id +
                                "'. The button was appended to the primary list.");
                        }
                    }
                }
            }

            // Pawn Editor owns the title-menu scroll view and draws the ListableOption
            // list itself. Because this prefix has Priority.First, it sees the injected
            // options immediately before Pawn Editor's custom renderer.
            if (HasPawnEditorTitleMenuRenderer(__originalMethod))
                return;

            Rect viewport = rect;
            viewport.width = MainMenuButtonRegistry.ColumnWidth;

            float viewWidth = Mathf.Max(0f, viewport.width - ScrollbarWidth);
            float contentHeight = 8f;
            foreach (ListableOption option in optList)
            {
                if (option is RegisteredMainMenuListableOption)
                {
                    contentHeight += MainMenuButtonRegistry.RegisteredButtonHeight;
                }
                else
                {
                    float labelHeight = Text.CalcHeight(option.label, viewWidth);
                    float naturalHeight = Mathf.Max(option.minHeight, labelHeight);
                    contentHeight += naturalHeight * MainMenuButtonRegistry.VanillaButtonHeightScale;
                }

                contentHeight += VanillaOptionSpacing;
            }

            contentHeight = Mathf.Max(viewport.height, contentHeight);
            var viewRect = new Rect(0f, 0f, viewWidth, contentHeight);

            Widgets.BeginScrollView(viewport, ref MainMenuButtonPatchState.ScrollPosition, viewRect);
            rect = new Rect(0f, 0f, viewRect.width, viewRect.height);
            MainMenuButtonPatchState.DrawingPrimaryList = true;
        }

        private static Exception Finalizer(Exception __exception)
        {
            if (MainMenuButtonPatchState.DrawingPrimaryList)
            {
                MainMenuButtonPatchState.DrawingPrimaryList = false;
                Widgets.EndScrollView();
            }

            return __exception;
        }
    }

    [HarmonyPatch(typeof(ListableOption), nameof(ListableOption.DrawOption))]
    internal static class MainMenuVanillaOptionSpacingPatch
    {
        private static void Postfix(ref float __result)
        {
            if (MainMenuButtonPatchState.DrawingPrimaryList)
                __result *= MainMenuButtonRegistry.VanillaButtonHeightScale;
        }
    }

    [HarmonyPatch]
    internal static class MainMenuVanillaButtonHeightPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            foreach (MethodInfo method in typeof(Widgets).GetMethods(flags))
            {
                if (method.Name != "ButtonText")
                    continue;

                ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length >= 2
                    && parameters[0].ParameterType == typeof(Rect)
                    && parameters[1].ParameterType == typeof(string))
                    yield return method;
            }
        }

        private static void Prefix(ref Rect __0)
        {
            if (!MainMenuButtonPatchState.DrawingPrimaryList
                || MainMenuButtonPatchState.DrawingRegisteredButton)
                return;

            __0.height *= MainMenuButtonRegistry.VanillaButtonHeightScale;
        }
    }

    internal sealed class RegisteredMainMenuListableOption : ListableOption
    {
        private readonly MainMenuButton button;

        internal RegisteredMainMenuListableOption(MainMenuButton button)
            : base(button.Label, () => MainMenuButtonRegistry.Invoke(button), null)
        {
            this.button = button;
        }

        public override float DrawOption(Vector2 pos, float width)
        {
            float height = MainMenuButtonRegistry.RegisteredButtonHeight;
            var rect = new Rect(pos.x, pos.y, width, height);

            bool enabled = MainMenuButtonRegistry.IsButtonEnabled(button);
            MainMenuButtonPatchState.DrawingRegisteredButton = true;
            try
            {
                if (Widgets.ButtonText(rect, button.Label, true, true, enabled) && enabled)
                    MainMenuButtonRegistry.Invoke(button);
            }
            finally
            {
                MainMenuButtonPatchState.DrawingRegisteredButton = false;
            }

            if (!string.IsNullOrWhiteSpace(button.Tooltip))
                TooltipHandler.TipRegion(rect, button.Tooltip);

            return height;
        }
    }
}
