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
    /// Assigns or removes tags for one or multiple consumer-defined target keys.
    /// Mixed assignments are displayed as counts; clicking a mixed tag assigns it to all.
    /// </summary>
    public sealed class FrameworkTagSelectionWindow : Window
    {
        private const float RowHeight = 42f;
        private readonly FrameworkTagLibrary library;
        private readonly FrameworkTagAssignments assignments;
        private readonly List<string> targetKeys;
        private readonly Action onChanged;
        private readonly string windowTitle;
        private Vector2 scrollPosition;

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
            Widgets.Label(new Rect(inner.x, inner.y, inner.width - 125f, 30f), windowTitle);
            Text.Font = GameFont.Small;
            Rect manageRect = new Rect(inner.xMax - 120f, inner.y, 120f, 27f);
            if (Widgets.ButtonText(manageRect, "LillyFramework_TagManage".Translate()))
            {
                Find.WindowStack.Add(new FrameworkTagManagerWindow(
                    library, assignments, onChanged));
            }

            Widgets.Label(new Rect(inner.x, inner.y + 34f, inner.width, 24f),
                "LillyFramework_TagTargetCount".Translate(targetKeys.Count));

            float listY = inner.y + 63f;
            Rect listRect = new Rect(inner.x, listY, inner.width,
                Mathf.Max(80f, inner.yMax - listY - 40f));
            List<FrameworkTagDefinition> tags = library.GetOrderedTags().ToList();
            Rect viewRect = new Rect(0f, 0f, listRect.width - 18f,
                Mathf.Max(listRect.height, tags.Count * RowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            for (int i = 0; i < tags.Count; i++)
                DrawTagRow(new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 1f), tags[i]);

            if (tags.Count == 0)
                Widgets.Label(new Rect(6f, 6f, viewRect.width - 12f, 26f),
                    "LillyFramework_TagNoTags".Translate());
            Widgets.EndScrollView();

            Rect closeRect = new Rect(inner.xMax - 110f, inner.yMax - 30f, 110f, 26f);
            if (Widgets.ButtonText(closeRect, "LillyFramework_Cancel".Translate()))
                Close();
        }

        private void DrawTagRow(Rect rect, FrameworkTagDefinition tag)
        {
            int assignedCount = assignments.CountAssigned(targetKeys, tag.Id);
            bool allAssigned = targetKeys.Count > 0 && assignedCount == targetKeys.Count;
            bool partiallyAssigned = assignedCount > 0 && !allAssigned;

            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.10f, 0.10f, 0.32f));
            bool next = allAssigned;
            Rect checkboxRect = new Rect(rect.x + 5f, rect.y + 8f, 24f, 24f);
            Widgets.Checkbox(checkboxRect.position, ref next, checkboxRect.width);
            if (next != allAssigned)
                SetForAll(tag.Id, next);

            Rect chipRect = new Rect(rect.x + 37f, rect.y + 7f, 170f, 27f);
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
                Mathf.Max(60f, rect.xMax - chipRect.xMax - 16f), 24f);
            Widgets.Label(statusRect, status);
            if (partiallyAssigned)
                TooltipHandler.TipRegion(rect, "LillyFramework_TagPartialAssignment".Translate());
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