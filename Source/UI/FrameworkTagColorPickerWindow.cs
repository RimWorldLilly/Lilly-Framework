using System;
using Lilly.Framework.Tags;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Shared palette and hexadecimal color picker for Framework tags.
    /// </summary>
    public sealed class FrameworkTagColorPickerWindow : Window
    {
        private readonly Action<string> onColorSelected;
        private string colorHexDraft;

        public override Vector2 InitialSize => new Vector2(460f, 470f);

        public FrameworkTagColorPickerWindow(string initialColorHex, Action<string> onColorSelected)
        {
            this.onColorSelected = onColorSelected;
            colorHexDraft = FrameworkTagColorUtility.TryNormalizeHex(
                initialColorHex, out string normalized)
                ? normalized
                : FrameworkTagColorUtility.DefaultColorHex;

            absorbInputAroundWindow = true;
            closeOnCancel = true;
            closeOnAccept = false;
            doCloseX = true;
            draggable = true;
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, rect.width, 30f),
                "LillyFramework_TagColorPickerTitle".Translate());
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0f, 32f, rect.width, 24f),
                "LillyFramework_TagColorPalette".Translate());

            const int columns = 8;
            const float swatchWidth = 48f;
            const float swatchHeight = 36f;
            const float gap = 5f;
            for (int i = 0; i < FrameworkTagColorUtility.Palette.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                string colorHex = FrameworkTagColorUtility.Palette[i];
                Rect swatch = new Rect(
                    column * (swatchWidth + gap),
                    62f + row * (swatchHeight + gap),
                    swatchWidth,
                    swatchHeight);
                Color background = FrameworkTagColorUtility.GetBackgroundColor(colorHex);
                Widgets.DrawBoxSolid(swatch, background);
                if (string.Equals(colorHex, colorHexDraft, StringComparison.OrdinalIgnoreCase))
                    Widgets.DrawBox(swatch, 2);

                Color oldColor = GUI.color;
                GUI.color = FrameworkTagColorUtility.GetForegroundColor(background);
                Widgets.Label(swatch, "Aa");
                GUI.color = oldColor;

                if (Widgets.ButtonInvisible(swatch))
                {
                    SelectColor(colorHex);
                    Close();
                    return;
                }
            }

            float customY = 62f + 7f * (swatchHeight + gap) + 3f;
            Widgets.Label(new Rect(0f, customY, 92f, 28f),
                "LillyFramework_TagColorHex".Translate());
            colorHexDraft = Widgets.TextField(
                new Rect(96f, customY, 115f, 28f), colorHexDraft);
            Rect applyRect = new Rect(218f, customY, 88f, 28f);
            if (Widgets.ButtonText(applyRect, "LillyFramework_TagColorApply".Translate()))
            {
                if (FrameworkTagColorUtility.TryNormalizeHex(colorHexDraft, out string normalizedColor))
                {
                    SelectColor(normalizedColor);
                    Close();
                    return;
                }

                Messages.Message("LillyFramework_TagColorInvalid".Translate(),
                    MessageTypeDefOf.RejectInput, false);
            }

            Rect randomRect = new Rect(0f, rect.height - 34f, 110f, 28f);
            if (Widgets.ButtonText(randomRect, "LillyFramework_TagColorRandom".Translate()))
                colorHexDraft = FrameworkTagColorUtility.GetRandomHex();

            Rect closeRect = new Rect(rect.width - 110f, rect.height - 34f, 110f, 28f);
            if (Widgets.ButtonText(closeRect, "LillyFramework_Cancel".Translate()))
                Close();
        }

        private void SelectColor(string colorHex)
        {
            if (FrameworkTagColorUtility.TryNormalizeHex(colorHex, out string normalized))
                onColorSelected?.Invoke(normalized);
        }
    }
}