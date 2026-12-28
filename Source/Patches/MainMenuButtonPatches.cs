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
            if (Current.ProgramState != ProgramState.Entry)
                return;

            if (addedWidth > 0f)
            {
                // Match the original compact title-menu layout: extend the button
                // column to the left while preserving the right edge.
                rect.x -= addedWidth;
                rect.width += addedWidth;
            }

            // Use the upper area freed by the shorter buttons. Keep the bottom edge
            // in place so the menu remains aligned with the title-screen artwork.
            float extraHeight = Mathf.Min(
                MainMenuButtonRegistry.TopExpansion,
                Mathf.Max(0f, rect.y - 20f));
            rect.y -= extraHeight;
            rect.height += extraHeight;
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

        private static readonly HashSet<string> MissingTargetWarnings =
            new HashSet<string>(StringComparer.Ordinal);

        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(
                typeof(OptionListingUtility),
                "DrawOptionListing",
                new[] { typeof(Rect), typeof(List<ListableOption>) });
        }

        private static string NormalizeLabel(string label)
        {
            return string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        }

        private static bool ContainsLabel(
            List<ListableOption> options,
            string expectedLabel)
        {
            string expected = NormalizeLabel(expectedLabel);
            if (options == null || expected == null)
                return false;

            foreach (ListableOption option in options)
            {
                string actual = option == null ? null : NormalizeLabel(option.label);
                if (actual != null &&
                    string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Adds the visible Framework registrations to an option list while preserving
        /// the registration order for buttons sharing the same target label.
        /// This method is also the integration point for third-party custom renderers.
        /// </summary>
        internal static int InsertRegisteredButtons(List<ListableOption> options)
        {
            if (options == null)
                return 0;

            List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations =
                MainMenuButtonRegistry.GetVisibleButtons();
            if (registrations.Count == 0)
                return 0;

            // Always rebuild from the original non-Framework options. Main-menu option
            // lists can be retained and reused by other mods over multiple GUI frames.
            var originalOptions = new List<ListableOption>(options.Count);
            foreach (ListableOption option in options)
            {
                if (!(option is RegisteredMainMenuListableOption))
                    originalOptions.Add(option);
            }

            var registrationsByTarget =
                new Dictionary<string, List<MainMenuButtonRegistry.MainMenuButtonRegistration>>(
                    StringComparer.OrdinalIgnoreCase);
            var appendRegistrations =
                new List<MainMenuButtonRegistry.MainMenuButtonRegistration>();

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in registrations)
            {
                string target = NormalizeLabel(registration.TargetButtonLabel);
                if (target == null)
                {
                    appendRegistrations.Add(registration);
                    continue;
                }

                List<MainMenuButtonRegistry.MainMenuButtonRegistration> targetRegistrations;
                if (!registrationsByTarget.TryGetValue(target, out targetRegistrations))
                {
                    targetRegistrations =
                        new List<MainMenuButtonRegistry.MainMenuButtonRegistration>();
                    registrationsByTarget.Add(target, targetRegistrations);
                }

                targetRegistrations.Add(registration);
            }

            var result = new List<ListableOption>(
                originalOptions.Count + registrations.Count);
            var matchedTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ListableOption option in originalOptions)
            {
                string label = option == null ? null : NormalizeLabel(option.label);
                List<MainMenuButtonRegistry.MainMenuButtonRegistration> matchingRegistrations;
                if (label != null && registrationsByTarget.TryGetValue(label, out matchingRegistrations))
                {
                    foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration
                        in matchingRegistrations)
                    {
                        result.Add(new RegisteredMainMenuListableOption(registration.Button));
                    }

                    matchedTargets.Add(label);
                }

                result.Add(option);
            }

            // Missing target labels do not make a registered action disappear. Append
            // those buttons in their declared order and emit one diagnostic per button.
            foreach (KeyValuePair<string,
                List<MainMenuButtonRegistry.MainMenuButtonRegistration>> pair in registrationsByTarget)
            {
                if (matchedTargets.Contains(pair.Key))
                    continue;

                foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in pair.Value)
                {
                    result.Add(new RegisteredMainMenuListableOption(registration.Button));
                    WarnMissingTarget(registration);
                }
            }

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in appendRegistrations)
                result.Add(new RegisteredMainMenuListableOption(registration.Button));

            options.Clear();
            options.AddRange(result);
            return registrations.Count;
        }

        private static void WarnMissingTarget(
            MainMenuButtonRegistry.MainMenuButtonRegistration registration)
        {
            lock (MissingTargetWarnings)
            {
                if (!MissingTargetWarnings.Add(registration.Button.Id))
                    return;
            }

            Log.Warning(
                "[Lilly Framework] Main-menu target label '" +
                registration.TargetButtonLabel +
                "' was not found for button '" +
                registration.Button.Id +
                "'. The button was appended to the primary list.");
        }

        private static bool IsPrimaryMainMenuList(
            List<ListableOption> options,
            List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations)
        {
            // NewColony is the normal vanilla marker. A currently registered target
            // is a second marker for game builds or other mods that alter the list.
            if (ContainsLabel(options, "NewColony".Translate().ToString()))
                return true;

            if (ContainsLabel(options, "Mods".Translate().ToString()))
                return true;

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in registrations)
            {
                if (ContainsLabel(options, registration.TargetButtonLabel))
                    return true;
            }

            return false;
        }

        private static void UpdateWebLinksColumn()
        {
            // The vanilla drawer initializes webRect immediately before the option
            // listing. Move it with the Framework-owned button column so widening the
            // button area cannot leave the link column overlapping it.
            FieldInfo webRectField = AccessTools.Field(
                typeof(MainMenuDrawer),
                "webRect");
            if (webRectField == null || webRectField.FieldType != typeof(Rect))
                return;

            try
            {
                Rect webRect = (Rect)webRectField.GetValue(null);
                float targetX = MainMenuButtonRegistry.ColumnWidth + 17f;
                if (Mathf.Abs(webRect.x - targetX) < 0.1f)
                    return;

                webRect.x = targetX;
                webRectField.SetValue(null, webRect);
            }
            catch (Exception exception)
            {
                Log.Warning(
                    "[Lilly Framework] Could not align the main-menu web-links column: " +
                    exception.Message);
            }
        }

        [HarmonyPriority(Priority.First)]
        private static void Prefix(ref Rect rect, List<ListableOption> optList)
        {
            if (Current.ProgramState != ProgramState.Entry || optList == null)
                return;

            List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations =
                MainMenuButtonRegistry.GetVisibleButtons();
            if (registrations.Count == 0 ||
                !IsPrimaryMainMenuList(optList, registrations))
                return;

            // Run before other option-list renderers so their own additions and
            // rendering can see the Framework items. Pawn Editor now registers its
            // action through the same API rather than replacing this renderer.
            InsertRegisteredButtons(optList);
            UpdateWebLinksColumn();

            Rect viewport = rect;
            viewport.width = MainMenuButtonRegistry.ColumnWidth;

            float viewWidth = Mathf.Max(0f, viewport.width - ScrollbarWidth);
            float contentHeight = 8f;
            foreach (ListableOption option in optList)
            {
                if (option == null)
                    continue;

                if (option is RegisteredMainMenuListableOption)
                {
                    contentHeight += MainMenuButtonRegistry.RegisteredButtonHeight;
                }
                else
                {
                    float labelHeight = Text.CalcHeight(option.label ?? string.Empty, viewWidth);
                    float naturalHeight = Mathf.Max(option.minHeight, labelHeight);
                    contentHeight += naturalHeight * MainMenuButtonRegistry.VanillaButtonHeightScale;
                }

                contentHeight += MainMenuButtonRegistry.OptionSpacing;
            }

            if (optList.Count > 0)
                contentHeight -= MainMenuButtonRegistry.OptionSpacing;

            contentHeight = Mathf.Max(viewport.height, contentHeight);
            var viewRect = new Rect(0f, 0f, viewWidth, contentHeight);

            Widgets.BeginScrollView(viewport, ref MainMenuButtonPatchState.ScrollPosition, viewRect);
            rect = new Rect(0f, 0f, viewRect.width, viewRect.height);
            MainMenuButtonPatchState.DrawingPrimaryList = true;
        }

        /// <summary>
        /// Allows another mod that replaces OptionListingUtility with its own renderer
        /// to insert Framework registrations into the same option list before drawing.
        /// </summary>
        internal static int PrepareCustomOptionList(List<ListableOption> options)
        {
            return InsertRegisteredButtons(options);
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
