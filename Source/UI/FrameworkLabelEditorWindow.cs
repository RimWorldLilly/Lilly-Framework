using System;
using Lilly.Framework.Tags;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Shared name and background-color editor. The consumer owns the object,
    /// duplicate-name rules, and persistence.
    /// </summary>
    public sealed class FrameworkLabelEditorWindow : Window
    {
        private const string NameControl = "LillyFrameworkLabelEditorName";
        private readonly string title;
        private readonly Func<string, string, bool> onApply;
        private string nameDraft;
        private string colorDraft;
        private bool focusInputOnOpen = true;

        public override Vector2 InitialSize => new Vector2(460f, 430f);

        public FrameworkLabelEditorWindow(
            string title,
            string initialName,
            string initialBackgroundColorHex,
            Func<string, string, bool> onApply)
        {
            this.title = title ?? string.Empty;
            nameDraft = initialName ?? string.Empty;
            colorDraft = FrameworkLabelColorUtility.TryNormalizeHex(
                initialBackgroundColorHex, out string normalized)
                ? normalized
                : string.Empty;
            this.onApply = onApply;

            forcePause = false;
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
                title.NullOrEmpty() ? "LillyFramework_LabelEditorTitle".Translate().ToString() : title);
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(0f, 34f, 88f, 24f),
                "LillyFramework_LabelEditorName".Translate());
            GUI.SetNextControlName(NameControl);
            nameDraft = Widgets.TextField(new Rect(92f, 34f, rect.width - 92f, 26f), nameDraft);

            Widgets.Label(new Rect(0f, 67f, 110f, 24f),
                "LillyFramework_LabelEditorBackground".Translate());
            Rect preview = new Rect(0f, 93f, 48f, 26f);
            if (string.IsNullOrEmpty(colorDraft))
            {
                Widgets.DrawBoxSolid(preview, new Color(0.23f, 0.23f, 0.23f, 1f));
                Widgets.DrawBox(preview);
                Widgets.Label(preview, "-");
            }
            else
            {
                FrameworkLabelWidgets.DrawLabel(preview, "Aa", colorDraft);
            }

            Widgets.Label(new Rect(54f, 93f, 72f, 26f),
                "LillyFramework_LabelEditorHex".Translate());
            colorDraft = Widgets.TextField(new Rect(130f, 93f, 112f, 26f), colorDraft);
            if (Widgets.ButtonText(new Rect(249f, 93f, 76f, 26f),
                "LillyFramework_LabelEditorRandom".Translate()))
                colorDraft = FrameworkLabelColorUtility.GetRandomHex();
            if (Widgets.ButtonText(new Rect(330f, 93f, 82f, 26f),
                "LillyFramework_LabelEditorReset".Translate()))
                colorDraft = string.Empty;

            Widgets.Label(new Rect(0f, 126f, rect.width, 20f),
                "LillyFramework_LabelEditorBackground".Translate());

            const int columns = 8;
            const float cellWidth = 50f;
            const float cellHeight = 26f;
            const float gap = 4f;
            for (int i = 0; i < FrameworkLabelColorUtility.Palette.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                string hex = FrameworkLabelColorUtility.Palette[i];
                Rect swatch = new Rect(column * (cellWidth + gap),
                    150f + row * (cellHeight + gap), cellWidth, cellHeight);
                Color background = FrameworkLabelColorUtility.GetBackgroundColor(hex);
                Widgets.DrawBoxSolid(swatch, background);
                if (string.Equals(hex, colorDraft, StringComparison.OrdinalIgnoreCase))
                    Widgets.DrawBox(swatch, 2);

                Color previous = GUI.color;
                GUI.color = FrameworkLabelColorUtility.GetForegroundColor(background);
                Widgets.Label(swatch, "Aa");
                GUI.color = previous;

                if (Widgets.ButtonInvisible(swatch))
                    colorDraft = hex;
            }

            Event current = Event.current;
            bool enterPressed = current.type == EventType.KeyDown
                && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter)
                && string.IsNullOrEmpty(UnityEngine.Input.compositionString);
            if (focusInputOnOpen && current.type == EventType.Repaint)
            {
                GUI.FocusControl(NameControl);
                focusInputOnOpen = false;
            }
            if (enterPressed)
            {
                current.Use();
                Apply();
                return;
            }

            const float buttonWidth = 100f;
            float buttonY = rect.height - 32f;
            if (Widgets.ButtonText(new Rect(rect.width - buttonWidth * 2f - 8f,
                buttonY, buttonWidth, 28f), "LillyFramework_LabelEditorCancel".Translate()))
                Close();
            if (Widgets.ButtonText(new Rect(rect.width - buttonWidth, buttonY,
                buttonWidth, 28f), "LillyFramework_LabelEditorApply".Translate()))
                Apply();
        }

        private void Apply()
        {
            string normalizedName = string.IsNullOrWhiteSpace(nameDraft)
                ? string.Empty
                : nameDraft.Trim();
            if (normalizedName.Length == 0)
            {
                Messages.Message("LillyFramework_LabelEditorInvalid".Translate(),
                    RimWorld.MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (!string.IsNullOrWhiteSpace(colorDraft))
            {
                if (!FrameworkLabelColorUtility.TryNormalizeHex(colorDraft, out string normalizedColor))
                {
                    Messages.Message("LillyFramework_LabelColorInvalid".Translate(),
                        RimWorld.MessageTypeDefOf.RejectInput, false);
                    return;
                }
                colorDraft = normalizedColor;
            }

            if (onApply == null || !onApply(normalizedName, colorDraft))
            {
                Messages.Message("LillyFramework_LabelEditorInvalid".Translate(),
                    RimWorld.MessageTypeDefOf.RejectInput, false);
                return;
            }
            Close();
        }
    }
}
