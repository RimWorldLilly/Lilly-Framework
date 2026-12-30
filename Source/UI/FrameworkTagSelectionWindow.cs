using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Tags;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Assigns, creates, and edits tags for one or multiple consumer-defined target keys.
    /// Mixed assignments are displayed as counts; clicking a mixed tag assigns it to all.
    /// </summary>
    public sealed class FrameworkTagSelectionWindow : Window
    {
        private const float RowHeight = 42f;
        private const string CreateNameControl = "LillyFrameworkTagSelectionCreateName";
        private readonly FrameworkTagLibrary library;
        private readonly FrameworkTagAssignments assignments;
        private readonly List<string> targetKeys;
        private readonly Action onChanged;
        private readonly string windowTitle;
        private Vector2 scrollPosition;
        private string newTagName = string.Empty;
        private string newTagColorHex = FrameworkTagColorUtility.DefaultColorHex;
        private bool focusCreateInputOnOpen = true;

        public override Vector2 InitialSize => new Vector2(
            Mathf.Clamp(global::Verse.UI.screenWidth * 0.38f, 440f, 680f),
            Mathf.Clamp(global::Verse.UI.screenHeight * 0.68f, 460f, 800f));

        public FrameworkTagSelectionWindow(
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            IEnumerable<string> targetKeys,
            Action onChanged = null,
            string windowTitle = null)
        {
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            this.assignments = assignments ?? throw new ArgumentNullException(nameof(assignments));
            this.targetKeys = (targetKeys ?? Enumerable.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            this.onChanged = onChanged;
            this.windowTitle = string.IsNullOrWhiteSpace(windowTitle)
                ? "LillyFramework_TagSelectionTitle".Translate().ToString()
                : windowTitle;

            library.EnsureDefaults();
            assignments.EnsureDefaults();
            absorbInputAroundWindow = true;
            closeOnCancel = true;
            closeOnAccept = false;
            closeOnClickedOutside = false;
            doCloseX = true;
            draggable = true;
            resizeable = true;
            preventCameraMotion = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.DrawMenuSection(inRect);
            Rect inner = inRect.ContractedBy(7f);

            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 30f), windowTitle);
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(inner.x, inner.y + 34f, inner.width, 24f),
                "LillyFramework_TagTargetCount".Translate(targetKeys.Count));

            float createLabelY = inner.yMax - 62f;
            float listY = inner.y + 63f;
            Rect listRect = new Rect(inner.x, listY, inner.width,
                Mathf.Max(70f, createLabelY - listY - 7f));
            List<FrameworkTagDefinition> tags = library.GetOrderedTags().ToList();
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 18f),
                Mathf.Max(listRect.height, tags.Count * RowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            for (int i = 0; i < tags.Count; i++)
                DrawTagRow(new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 1f), tags[i]);

            if (tags.Count == 0)
                Widgets.Label(new Rect(6f, 6f, viewRect.width - 12f, 26f),
                    "LillyFramework_TagNoTags".Translate());
            Widgets.EndScrollView();

            Widgets.Label(new Rect(inner.x, createLabelY, inner.width, 20f),
                "LillyFramework_TagCreatePrompt".Translate());

            const float colorWidth = 34f;
            const float addWidth = 82f;
            const float gap = 5f;
            float rowY = createLabelY + 21f;
            float inputWidth = Mathf.Max(100f, inner.width - colorWidth - addWidth - gap * 2f);
            Rect nameRect = new Rect(inner.x, rowY, inputWidth, 30f);
            GUI.SetNextControlName(CreateNameControl);
            newTagName = Widgets.TextField(nameRect, newTagName);

            Rect colorRect = new Rect(nameRect.xMax + gap, rowY + 2f, colorWidth, 26f);
            Color colorBackground = FrameworkTagColorUtility.GetBackgroundColor(newTagColorHex);
            Widgets.DrawBoxSolid(colorRect, colorBackground);
            Widgets.DrawBox(colorRect);
            if (Widgets.ButtonInvisible(colorRect))
            {
                Find.WindowStack.Add(new FrameworkColorPickerWindow(
                    newTagColorHex,
                    selectedColor => newTagColorHex = selectedColor));
            }
            TooltipHandler.TipRegion(colorRect, "LillyFramework_TagColor".Translate());

            Rect addRect = new Rect(colorRect.xMax + gap, rowY, addWidth, 30f);
            bool addPressed = Widgets.ButtonText(addRect, "LillyFramework_TagAdd".Translate());

            Event current = Event.current;
            bool enterPressed = current.type == EventType.KeyDown
                && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter)
                && GUI.GetNameOfFocusedControl() == CreateNameControl
                && string.IsNullOrEmpty(UnityEngine.Input.compositionString);

            if (focusCreateInputOnOpen && current.type == EventType.Repaint)
            {
                GUI.FocusControl(CreateNameControl);
                focusCreateInputOnOpen = false;
            }

            if (addPressed || enterPressed)
            {
                if (enterPressed)
                    current.Use();
                CreateOrAssignTag();
            }
        }

        private void DrawTagRow(Rect rect, FrameworkTagDefinition tag)
        {
            if (tag == null)
                return;

            int assignedCount = assignments.CountAssigned(targetKeys, tag.Id);
            bool allAssigned = targetKeys.Count > 0 && assignedCount == targetKeys.Count;
            bool partiallyAssigned = assignedCount > 0 && !allAssigned;

            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.10f, 0.10f, 0.32f));
            bool next = allAssigned;
            Rect checkboxRect = new Rect(rect.x + 5f, rect.y + 8f, 24f, 24f);
            Widgets.Checkbox(checkboxRect.position, ref next, checkboxRect.width);
            if (next != allAssigned)
                SetForAll(tag.Id, next);

            Rect editRect = new Rect(rect.xMax - 38f, rect.y + 7f, 32f, 27f);
            float chipWidth = Mathf.Min(170f, Mathf.Max(100f, rect.width * 0.43f));
            Rect chipRect = new Rect(rect.x + 37f, rect.y + 7f, chipWidth, 27f);
            Color background = FrameworkTagColorUtility.GetBackgroundColor(tag.ColorHex);
            Widgets.DrawBoxSolid(chipRect, background);
            Widgets.DrawBox(chipRect);
            Color oldColor = GUI.color;
            GUI.color = FrameworkTagColorUtility.GetForegroundColor(background);
            Widgets.Label(new Rect(chipRect.x + 6f, chipRect.y,
                chipRect.width - 12f, chipRect.height),
                Text.ClampTextWithEllipsis(chipRect, tag.Name));
            GUI.color = oldColor;
            if (Widgets.ButtonInvisible(chipRect))
                SetForAll(tag.Id, !allAssigned);

            string status = targetKeys.Count == 0
                ? "LillyFramework_TagNoTargets".Translate().ToString()
                : assignedCount + " / " + targetKeys.Count;
            Rect statusRect = new Rect(chipRect.xMax + 8f, rect.y + 8f,
                Mathf.Max(48f, editRect.x - chipRect.xMax - 14f), 24f);
            Widgets.Label(statusRect, status);

            if (Widgets.ButtonText(editRect, "E"))
                OpenTagEditor(tag);
            TooltipHandler.TipRegion(editRect, "LillyFramework_TagEditTooltip".Translate());

            if (partiallyAssigned)
                TooltipHandler.TipRegion(rect, "LillyFramework_TagPartialAssignment".Translate());
        }

        private void OpenTagEditor(FrameworkTagDefinition tag)
        {
            FrameworkTagDefinition selectedTag = tag;
            Find.WindowStack.Add(new FrameworkLabelEditorWindow(
                "LillyFramework_TagEditTitle".Translate().ToString(),
                selectedTag.Name,
                selectedTag.ColorHex,
                (name, colorHex) =>
                {
                    string requestedColor = string.IsNullOrWhiteSpace(colorHex)
                        ? FrameworkTagColorUtility.DefaultColorHex
                        : colorHex;
                    if (!FrameworkTagColorUtility.TryNormalizeHex(
                        requestedColor, out string normalizedColor))
                        return false;

                    if (!library.TryRename(selectedTag.Id, name))
                        return false;
                    if (!library.TrySetColor(selectedTag.Id, normalizedColor))
                        return false;

                    onChanged?.Invoke();
                    return true;
                }));
        }

        private void CreateOrAssignTag()
        {
            string name = string.IsNullOrWhiteSpace(newTagName)
                ? string.Empty
                : newTagName.Trim();
            if (name.Length == 0)
            {
                Messages.Message("LillyFramework_TagCreateInvalid".Translate(),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }

            FrameworkTagDefinition existing = library.GetOrderedTags().FirstOrDefault(tag =>
                string.Equals(tag.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                newTagName = string.Empty;
                if (assignments.SetAssigned(targetKeys, existing.Id, true) > 0)
                    onChanged?.Invoke();
                return;
            }

            if (!library.TryCreate(name, out FrameworkTagDefinition created, newTagColorHex))
            {
                Messages.Message("LillyFramework_TagCreateInvalid".Translate(),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }

            assignments.SetAssigned(targetKeys, created.Id, true);
            newTagName = string.Empty;
            newTagColorHex = FrameworkTagColorUtility.DefaultColorHex;
            onChanged?.Invoke();
        }

        private void SetForAll(string tagId, bool assigned)
        {
            if (targetKeys.Count == 0)
                return;

            int changed = assignments.SetAssigned(targetKeys, tagId, assigned);
            if (changed > 0)
                onChanged?.Invoke();
        }
    }
}
