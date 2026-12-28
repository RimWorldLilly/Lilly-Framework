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

        private static void Prefix(ref Rect rect, List<ListableOption> optList)
        {
            if (!MainMenuButtonPatchState.DrawingMainMenu)
                return;

            if (optList == null)
                return;

            // DoMainMenuControls can draw more than one option list. Only the
            // vanilla primary title-menu list contains the NewColony option.
            // Never attach registered buttons to the language selector or other
            // adjacent option lists just because they were drawn first.
            string mainMenuMarker = "NewColony".Translate().ToString();
            bool isPrimaryMainMenuList = false;
            foreach (ListableOption option in optList)
            {
                if (option != null &&
                    string.Equals(
                        option.label,
                        mainMenuMarker,
                        StringComparison.Ordinal))
                {
                    isPrimaryMainMenuList = true;
                    break;
                }
            }

            if (!isPrimaryMainMenuList)
                return;

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration
                in MainMenuButtonRegistry.GetVisibleButtons())
            {
                var registeredOption =
                    new RegisteredMainMenuListableOption(registration.Button);

                int insertIndex = -1;
                if (!string.IsNullOrWhiteSpace(registration.TargetButtonLabel))
                {
                    insertIndex = optList.FindIndex(option =>
                        option != null
                        && !(option is RegisteredMainMenuListableOption)
                        && string.Equals(
                            option.label,
                            registration.TargetButtonLabel,
                            StringComparison.Ordinal));
                }

                // Missing or changed target labels fall back to the end so the action
                // remains accessible instead of silently disappearing.
                if (insertIndex >= 0)
                    optList.Insert(insertIndex, registeredOption);
                else
                    optList.Add(registeredOption);
            }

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
