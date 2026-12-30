using System;
using System.Collections.Generic;
using Lilly.Framework.Tags;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Reusable color selection window with RimWorld's native HSV color wheel,
    /// brightness control, preset palette, and six-digit RGB hex input.
    /// </summary>
    public class FrameworkColorPickerWindow : Window
    {
        private const int WheelMode = 0;
        private const int PaletteMode = 1;
        private const int PaletteColumns = 8;

        private readonly Action<string> onColorSelected;
        private readonly List<string> presetPalette = new List<string>();
        private readonly string titleKey;
        private string colorHexDraft;
        private string hexInput;
        private int selectedMode;
        private bool colorWheelDragging;
        private bool inlineColorChanged;

        public override Vector2 InitialSize => new Vector2(460f, 470f);

        /// <summary>
        /// Creates a color picker using the shared Framework label palette.
        /// The callback is invoked only when the user presses Apply.
        /// </summary>
        public FrameworkColorPickerWindow(
            string initialColorHex,
            Action<string> onColorSelected)
            : this(
                initialColorHex,
                onColorSelected,
                FrameworkLabelColorUtility.Palette,
                "LillyFramework_ColorPickerTitle")
        {
        }

        /// <summary>
        /// Creates a color picker with a consumer-provided RGB hex preset palette.
        /// Palette entries may include or omit the leading '#'.
        /// </summary>
        public FrameworkColorPickerWindow(
            string initialColorHex,
            Action<string> onColorSelected,
            IReadOnlyList<string> presetPalette)
            : this(
                initialColorHex,
                onColorSelected,
                presetPalette,
                "LillyFramework_ColorPickerTitle")
        {
        }

        protected FrameworkColorPickerWindow(
            string initialColorHex,
            Action<string> onColorSelected,
            IReadOnlyList<string> presetPalette,
            string titleKey)
        {
            this.onColorSelected = onColorSelected;
            this.titleKey = string.IsNullOrWhiteSpace(titleKey)
                ? "LillyFramework_ColorPickerTitle"
                : titleKey;

            if (presetPalette != null)
            {
                for (int i = 0; i < presetPalette.Count; i++)
                {
                    if (FrameworkLabelColorUtility.TryNormalizeHex(
                        presetPalette[i], out string normalized))
                        this.presetPalette.Add(normalized);
                }
            }

            if (this.presetPalette.Count == 0)
            {
                foreach (string color in FrameworkLabelColorUtility.Palette)
                    this.presetPalette.Add(color);
            }

            colorHexDraft = FrameworkLabelColorUtility.TryNormalizeHex(
                initialColorHex, out string initialNormalized)
                ? initialNormalized
                : FrameworkLabelColorUtility.DefaultColorHex;
            hexInput = colorHexDraft;

            absorbInputAroundWindow = true;
            closeOnCancel = true;
            closeOnAccept = false;
            doCloseX = true;
            draggable = true;
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, rect.width, 28f), titleKey.Translate());
            Text.Font = GameFont.Small;

            const float tabGap = 5f;
            const float tabHeight = 26f;
            float tabWidth = (rect.width - tabGap) / 2f;
            DrawModeButton(
                new Rect(0f, 32f, tabWidth, tabHeight),
                "LillyFramework_ColorPickerWheel".Translate(),
                WheelMode);
            DrawModeButton(
                new Rect(tabWidth + tabGap, 32f, tabWidth, tabHeight),
                "LillyFramework_ColorPickerPalette".Translate(),
                PaletteMode);

            const float contentY = 66f;
            float contentBottom = selectedMode == WheelMode
                ? DrawNativeColorWheel(rect, contentY)
                : DrawPresetPalette(rect, contentY);
            DrawHexInput(rect, contentBottom + 8f);

            float buttonY = rect.height - 32f;
            if (Widgets.ButtonText(
                new Rect(0f, buttonY, 104f, 28f),
                "LillyFramework_ColorPickerRandom".Translate()))
            {
                int index = UnityEngine.Random.Range(0, presetPalette.Count);
                SetColor(presetPalette[index]);
            }

            if (Widgets.ButtonText(
                new Rect(rect.width - 220f, buttonY, 104f, 28f),
                "LillyFramework_ColorPickerCancel".Translate()))
                Close();

            if (Widgets.ButtonText(
                new Rect(rect.width - 108f, buttonY, 108f, 28f),
                "LillyFramework_ColorPickerApply".Translate()))
                ApplySelection();
        }

        /// <summary>Draw the same picker controls inside a parent editor, without opening a window.</summary>
        public void DrawInline(Rect rect, ref string draft)
        {
            const float tabHeight = 26f;
            float tabWidth = (rect.width - 5f) / 2f;
            DrawModeButton(new Rect(rect.x, rect.y, tabWidth, tabHeight),
                "LillyFramework_ColorPickerWheel".Translate(), WheelMode);
            DrawModeButton(new Rect(rect.x + tabWidth + 5f, rect.y, tabWidth, tabHeight),
                "LillyFramework_ColorPickerPalette".Translate(), PaletteMode);

            float y = rect.y + 34f;
            float bottom = selectedMode == WheelMode
                ? DrawNativeColorWheel(rect, y)
                : DrawPresetPalette(rect, y);
            DrawHexInput(rect, bottom + 8f);
            if (inlineColorChanged)
            {
                draft = hexInput;
                inlineColorChanged = false;
            }
        }

        private float DrawNativeColorWheel(Rect rect, float y)
        {
            float wheelSize = Mathf.Min(190f, rect.width * 0.43f);
            Rect wheelRect = new Rect(2f, y, wheelSize, wheelSize);
            Color wheelColor = FrameworkLabelColorUtility.GetBackgroundColor(colorHexDraft);
            Color previousColor = wheelColor;

            Color.RGBToHSV(wheelColor, out float hue, out float saturation, out float value);
            Widgets.HSVColorWheel(
                wheelRect,
                ref wheelColor,
                ref colorWheelDragging,
                value);

            if (!SameColor(previousColor, wheelColor))
            {
                SetColor(ColorUtility.ToHtmlStringRGB(wheelColor));
                Color.RGBToHSV(wheelColor, out hue, out saturation, out value);
            }

            float controlX = wheelRect.xMax + 12f;
            float controlWidth = Mathf.Max(90f, rect.xMax - controlX);
            Widgets.Label(
                new Rect(controlX, y + 12f, controlWidth, 24f),
                "LillyFramework_ColorPickerBrightness".Translate());

            float updatedValue = Widgets.HorizontalSlider(
                new Rect(controlX, y + 38f, controlWidth, 18f),
                value,
                0f,
                1f,
                false,
                null,
                "0%",
                "100%");

            if (Mathf.Abs(updatedValue - value) > 0.0001f)
            {
                Color.RGBToHSV(wheelColor, out hue, out saturation, out value);
                wheelColor = Color.HSVToRGB(hue, saturation, updatedValue);
                SetColor(ColorUtility.ToHtmlStringRGB(wheelColor));
                value = updatedValue;
            }

            Widgets.Label(
                new Rect(controlX, y + 66f, controlWidth, 22f),
                "H: " + Mathf.RoundToInt(hue * 360f) + "°");
            Widgets.Label(
                new Rect(controlX, y + 90f, controlWidth, 22f),
                "S: " + Mathf.RoundToInt(saturation * 100f) + "%");
            Widgets.Label(
                new Rect(controlX, y + 114f, controlWidth, 22f),
                "V: " + Mathf.RoundToInt(value * 100f) + "%");

            return y + wheelSize;
        }

        private float DrawPresetPalette(Rect rect, float y)
        {
            const float gap = 4f;
            const float cellHeight = 28f;
            float cellWidth = (rect.width - gap * (PaletteColumns - 1)) / PaletteColumns;

            for (int i = 0; i < presetPalette.Count; i++)
            {
                int column = i % PaletteColumns;
                int row = i / PaletteColumns;
                string colorHex = presetPalette[i];
                Rect swatch = new Rect(
                    column * (cellWidth + gap),
                    y + row * (cellHeight + gap),
                    cellWidth,
                    cellHeight);

                Color background = FrameworkLabelColorUtility.GetBackgroundColor(colorHex);
                Widgets.DrawBoxSolid(swatch, background);
                if (string.Equals(
                    colorHex,
                    colorHexDraft,
                    StringComparison.OrdinalIgnoreCase))
                    Widgets.DrawBox(swatch, 2);

                Color previous = GUI.color;
                GUI.color = FrameworkLabelColorUtility.GetForegroundColor(background);
                Widgets.Label(swatch, "Aa");
                GUI.color = previous;

                if (Widgets.ButtonInvisible(swatch))
                    SetColor(colorHex);
            }

            int rowCount = (presetPalette.Count + PaletteColumns - 1) / PaletteColumns;
            return y + rowCount * (cellHeight + gap) - gap;
        }

        private void DrawHexInput(Rect rect, float y)
        {
            Widgets.Label(
                new Rect(0f, y, 88f, 26f),
                "LillyFramework_ColorPickerHex".Translate());

            string updatedHex = Widgets.TextField(
                new Rect(92f, y, 130f, 26f),
                hexInput);
            if (!string.Equals(updatedHex, hexInput, StringComparison.Ordinal))
            {
                hexInput = updatedHex;
                inlineColorChanged = true;
                if (FrameworkLabelColorUtility.TryNormalizeHex(
                    hexInput, out string normalized))
                    colorHexDraft = normalized;
            }

            Rect preview = new Rect(230f, y, 38f, 26f);
            Widgets.DrawBoxSolid(
                preview,
                FrameworkLabelColorUtility.GetBackgroundColor(colorHexDraft));
            Widgets.DrawBox(preview);
        }

        private void DrawModeButton(Rect rect, string label, int mode)
        {
            bool selected = selectedMode == mode;
            Color previousColor = GUI.color;
            if (selected)
                GUI.color = new Color(0.88f, 0.72f, 0.34f, 1f);

            if (Widgets.ButtonText(rect, label))
            {
                selectedMode = mode;
                if (mode != WheelMode)
                    colorWheelDragging = false;
            }

            GUI.color = previousColor;
            if (selected)
                Widgets.DrawBox(rect, 2);
        }

        /// <summary>Synchronize an embedded picker after a reset or random selection.</summary>
        public void SetInlineColor(string value)
        {
            SetColor(value);
            inlineColorChanged = false;
        }

        private void SetColor(string value)
        {
            if (!FrameworkLabelColorUtility.TryNormalizeHex(value, out string normalized))
                return;

            colorHexDraft = normalized;
            hexInput = normalized;
            inlineColorChanged = true;
        }

        private void ApplySelection()
        {
            if (!FrameworkLabelColorUtility.TryNormalizeHex(
                hexInput, out string normalized))
            {
                Messages.Message(
                    "LillyFramework_ColorPickerInvalid".Translate(),
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            onColorSelected?.Invoke(normalized);
            Close();
        }

        private static bool SameColor(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) < 0.0001f
                && Mathf.Abs(left.g - right.g) < 0.0001f
                && Mathf.Abs(left.b - right.b) < 0.0001f
                && Mathf.Abs(left.a - right.a) < 0.0001f;
        }
    }
}