using System;
using System.Collections.Generic;
using System.Reflection;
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
        [ThreadStatic] internal static int ListingIndex;

        internal static Vector2 ScrollPosition;

        internal static void BeginMainMenu()
        {
            DrawingMainMenu = true;
            DrawingPrimaryList = false;
            ListingIndex = 0;
        }

        internal static void EndMainMenu()
        {
            DrawingPrimaryList = false;
            DrawingMainMenu = false;
            ListingIndex = 0;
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
        private const float VanillaOptionRowPitch = 35f;
        private const float ScrollbarWidth = 16f;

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

            int listingIndex = MainMenuButtonPatchState.ListingIndex++;
            if (listingIndex != 0)
            {
                // Keep the vanilla social-link column to the right of the wider button column.
                rect.x += MainMenuButtonRegistry.ColumnWidth - 170f;
                return;
            }

            if (optList == null)
                return;

            foreach (MainMenuButton button in MainMenuButtonRegistry.GetVisibleButtons())
                optList.Add(new RegisteredMainMenuListableOption(button));

            Rect viewport = rect;
            viewport.width = MainMenuButtonRegistry.ColumnWidth;

            float contentHeight = Mathf.Max(
                viewport.height,
                optList.Count * VanillaOptionRowPitch + 8f);
            var viewRect = new Rect(
                0f,
                0f,
                Mathf.Max(0f, viewport.width - ScrollbarWidth),
                contentHeight);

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

        public override void DrawOption(Vector2 pos, float width)
        {
            var rect = new Rect(
                pos.x,
                pos.y,
                width,
                MainMenuButtonRegistry.RegisteredButtonHeight);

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
        }
    }
}
