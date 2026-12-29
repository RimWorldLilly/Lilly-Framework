using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Tags;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Small reusable renderers for consumer-owned tag metadata.
    /// </summary>
    public static class FrameworkTagWidgets
    {
        /// <summary>
        /// Draws tag chips on one line. When not all tags fit, a '+N' chip is drawn
        /// when possible and the complete tag list is available through the tooltip.
        /// </summary>
        public static void DrawChips(
            Rect rect,
            FrameworkTagLibrary library,
            IEnumerable<string> tagIds,
            int maxVisible = 6)
        {
            if (library == null || rect.width <= 0f || rect.height <= 0f)
                return;

            List<FrameworkTagDefinition> tags = (tagIds ?? Enumerable.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .Select(library.Find)
                .Where(tag => tag != null)
                .ToList();
            if (tags.Count == 0)
                return;

            string tooltip = string.Join("\n", tags.Select(tag => tag.Name));
            GameFont oldFont = Text.Font;
            Text.Font = GameFont.Tiny;

            const float gap = 3f;
            const float horizontalPadding = 8f;
            float x = rect.x;
            int visibleCount = 0;
            int limit = Math.Max(1, maxVisible);

            for (int i = 0; i < tags.Count && i < limit; i++)
            {
                float width = Mathf.Max(28f,
                    Text.CalcSize(tags[i].Name).x + horizontalPadding * 2f);
                float overflowWidth = i < tags.Count - 1 ? 34f : 0f;
                if (x + width > rect.xMax
                    || (i < tags.Count - 1 && x + width + gap + overflowWidth > rect.xMax))
                    break;

                Rect chip = new Rect(x, rect.y + 1f, width, Mathf.Max(1f, rect.height - 2f));
                DrawChip(chip, tags[i].Name, tags[i].ColorHex);
                x = chip.xMax + gap;
                visibleCount++;
            }

            int remaining = tags.Count - visibleCount;
            if (remaining > 0)
            {
                const float overflowChipWidth = 32f;
                if (x + overflowChipWidth <= rect.xMax)
                    DrawChip(new Rect(x, rect.y + 1f, overflowChipWidth,
                        Mathf.Max(1f, rect.height - 2f)), "+" + remaining, "4B5563");
            }

            TooltipHandler.TipRegion(rect, tooltip);
            Text.Font = oldFont;
        }

        private static void DrawChip(Rect rect, string label, string colorHex)
        {
            Color oldGuiColor = GUI.color;
            Color background = FrameworkTagColorUtility.GetBackgroundColor(colorHex);
            Widgets.DrawBoxSolid(rect, background);
            Widgets.DrawBox(rect);
            GUI.color = FrameworkTagColorUtility.GetForegroundColor(background);
            Widgets.Label(new Rect(rect.x + 3f, rect.y,
                Mathf.Max(0f, rect.width - 6f), rect.height),
                Text.ClampTextWithEllipsis(rect, label));
            GUI.color = oldGuiColor;
        }
    }
}