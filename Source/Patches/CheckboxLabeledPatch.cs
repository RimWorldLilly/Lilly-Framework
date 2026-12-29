using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace Lilly.Framework.Patches
{
    /// <summary>
    /// Mirrors the vanilla CheckboxLabeled layout when the Framework preference
    /// is enabled, placing the checkbox before the label without changing the
    /// original click/drag or drawing behavior.
    /// </summary>
    [HarmonyPatch]
    internal static class CheckboxLabeledPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(
                typeof(Widgets),
                nameof(Widgets.CheckboxLabeled),
                new[]
                {
                    typeof(Rect),
                    typeof(string),
                    typeof(bool).MakeByRefType(),
                    typeof(bool),
                    typeof(Texture2D),
                    typeof(Texture2D),
                    typeof(bool),
                    typeof(bool)
                });
        }

        private static bool Prefix(
            Rect rect,
            string label,
            ref bool checkOn,
            bool disabled,
            Texture2D texChecked,
            Texture2D texUnchecked,
            bool placeCheckboxNearText,
            bool paintable)
        {
            if (!LillyFrameworkMod.CheckboxBeforeLabel)
                return true;

            TextAnchor previousAnchor = Text.Anchor;
            try
            {
                Text.Anchor = TextAnchor.MiddleLeft;

                if (placeCheckboxNearText)
                {
                    rect.width = Mathf.Min(
                        rect.width,
                        Text.CalcSize(label).x + 24f + 10f);
                }

                // Move the label region to the right of the checkbox.
                Rect labelRect = rect;
                labelRect.xMin += 24f;
                Widgets.Label(labelRect, label);

                // Keep the same full-row invisible draggable hit region as vanilla.
                if (!disabled)
                    Widgets.ToggleInvisibleDraggable(rect, ref checkOn, true, paintable);

                Widgets.CheckboxDraw(
                    rect.x,
                    rect.y + (rect.height - 24f) / 2f,
                    checkOn,
                    disabled,
                    24f,
                    texChecked,
                    texUnchecked);
            }
            finally
            {
                Text.Anchor = previousAnchor;
            }

            // The mirrored vanilla-equivalent drawing above replaces the original.
            return false;
        }
    }
}
