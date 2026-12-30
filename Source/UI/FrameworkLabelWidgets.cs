using Lilly.Framework.Tags;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>Shared renderer for consumer-owned labels with optional background colors.</summary>
    public static class FrameworkLabelWidgets
    {
        /// <summary>
        /// Draw normal RimWorld text if the color is empty. Otherwise draw a solid
        /// background and choose black or white foreground text for contrast.
        /// </summary>
        public static void DrawLabel(Rect rect, string label, string backgroundColorHex)
        {
            if (string.IsNullOrWhiteSpace(backgroundColorHex)
                || !FrameworkLabelColorUtility.TryNormalizeHex(backgroundColorHex, out string normalized))
            {
                Widgets.Label(rect, label ?? string.Empty);
                return;
            }

            Color background = FrameworkLabelColorUtility.GetBackgroundColor(normalized);
            Widgets.DrawBoxSolid(rect, background);
            Widgets.DrawBox(rect);

            Color previousColor = GUI.color;
            TextAnchor previousAnchor = Text.Anchor;
            GUI.color = FrameworkLabelColorUtility.GetForegroundColor(background);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect.ContractedBy(5f), label ?? string.Empty);
            Text.Anchor = previousAnchor;
            GUI.color = previousColor;
        }
    }
}
