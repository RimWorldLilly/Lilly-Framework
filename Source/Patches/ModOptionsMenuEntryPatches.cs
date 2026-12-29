using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Lilly.Framework.UI;

namespace Lilly.Framework.Patches
{
    /// <summary>
    /// Limits registry rendering to Dialog_Options.DoWindowContents so the new
    /// entries cannot appear in unrelated Listing_Standard windows.
    /// </summary>
    [HarmonyPatch(typeof(Dialog_Options), nameof(Dialog_Options.DoWindowContents), new Type[] { typeof(Rect) })]
    internal static class DialogOptionsEntryDrawScopePatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            ModOptionsMenuEntryRegistry.BeginOptionsDialogDraw();
        }

        [HarmonyPostfix]
        private static void Postfix()
        {
            ModOptionsMenuEntryRegistry.EndOptionsDialogDraw();
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception)
        {
            ModOptionsMenuEntryRegistry.EndOptionsDialogDraw();
            return __exception;
        }
    }

    /// <summary>
    /// Adds registered entries after the vanilla Mod Options button has consumed
    /// its normal Listing_Standard row. The original button is not replaced or patched.
    /// </summary>
    [HarmonyPatch(typeof(Listing_Standard), nameof(Listing_Standard.ButtonText),
        new Type[] { typeof(string), typeof(string) })]
    internal static class ModOptionsMenuEntryDrawPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Listing_Standard __instance, string label)
        {
            if (!ModOptionsMenuEntryRegistry.IsDrawingOptionsDialog
                || !ModOptionsMenuEntryRegistry.IsVanillaModOptionsLabel(label))
                return;

            ModOptionsMenuEntryRegistry.DrawEntries(__instance);
        }
    }
}