using System;
using Lilly.Framework.Tags;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Shared name and background-color editor. The consumer owns the object,
    /// duplicate-name rules, and persistence. Color selection is embedded below the name.
    /// </summary>
    public sealed class FrameworkLabelEditorWindow : Window
    {
        private const string NameControl = "LillyFrameworkLabelEditorName";
        private readonly string title;
        private readonly Func<string, string, bool> onApply;
        private string nameDraft;
        private string colorDraft;
        private bool focusInputOnOpen = true;
        private readonly FrameworkColorPickerWindow colorPicker;

        public override Vector2 InitialSize => new Vector2(480f, 470f);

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
            colorPicker = new FrameworkColorPickerWindow(colorDraft, null);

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
            // The picker is embedded in this editor; no secondary window is opened.
            colorPicker.DrawInline(new Rect(0f, 94f, rect.width, 300f), ref colorDraft);
            if (Widgets.ButtonText(new Rect(0f, rect.height - 32f, 88f, 28f),
                "LillyFramework_LabelEditorRandom".Translate()))
            {
                colorDraft = FrameworkLabelColorUtility.GetRandomHex();
                colorPicker.SetInlineColor(colorDraft);
            }
            if (Widgets.ButtonText(new Rect(94f, rect.height - 32f, 88f, 28f),
                "LillyFramework_LabelEditorReset".Translate()))
            {
                colorDraft = string.Empty;
                colorPicker.SetInlineColor(FrameworkLabelColorUtility.DefaultColorHex);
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