using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Tags;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    public sealed class FrameworkTagFolderSelectionWindow : Window
    {
        private const float RowHeight = 40f;
        private readonly FrameworkTagLibrary library;
        private readonly FrameworkTagAssignments assignments;
        private readonly FrameworkTagFolderAssignments folderAssignments;
        private readonly string tagId;
        private readonly List<string> targetKeys;
        private readonly Action onChanged;
        private Vector2 scrollPosition;

        public override Vector2 InitialSize => new Vector2(
            Mathf.Clamp(global::Verse.UI.screenWidth * 0.36f, 420f, 620f),
            Mathf.Clamp(global::Verse.UI.screenHeight * 0.58f, 420f, 680f));

        public FrameworkTagFolderSelectionWindow(
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            FrameworkTagFolderAssignments folderAssignments,
            string tagId,
            IEnumerable<string> targetKeys,
            Action onChanged = null)
        {
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            this.assignments = assignments ?? throw new ArgumentNullException(nameof(assignments));
            this.folderAssignments = folderAssignments ?? throw new ArgumentNullException(nameof(folderAssignments));
            this.tagId = tagId ?? string.Empty;
            this.targetKeys = (targetKeys ?? Enumerable.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            this.onChanged = onChanged;
            library.EnsureDefaults();
            assignments.EnsureDefaults();
            folderAssignments.EnsureDefaults();

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnCancel = true;
            closeOnAccept = false;
            doCloseX = true;
            draggable = true;
            resizeable = true;
            preventCameraMotion = true;
        }

        public override void DoWindowContents(Rect inRect)
        {
            FrameworkTagDefinition tag = library.Find(tagId);
            if (tag == null || tag.IsSystem)
            {
                Widgets.Label(inRect, "LillyFramework_TagFolderUnavailable".Translate());
                return;
            }

            Widgets.DrawMenuSection(inRect);
            Rect inner = inRect.ContractedBy(7f);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width - 112f, 30f),
                "LillyFramework_TagFolderSelectionTitle".Translate(tag.Name));
            Text.Font = GameFont.Small;
            Rect manageRect = new Rect(inner.xMax - 108f, inner.y + 1f, 108f, 27f);
            if (Widgets.ButtonText(manageRect, "LillyFramework_TagFolderManage".Translate()))
                Find.WindowStack.Add(new FrameworkTagFolderManagerWindow(
                    library, assignments, folderAssignments, tagId, onChanged));

            Widgets.Label(new Rect(inner.x, inner.y + 34f, inner.width, 24f),
                "LillyFramework_TagTargetCount".Translate(targetKeys.Count));

            float listY = inner.y + 63f;
            Rect listRect = new Rect(inner.x, listY, inner.width,
                Mathf.Max(80f, inner.yMax - listY - 34f));
            var folders = FrameworkTagFolderUtility.GetOrderedFolders(tag);
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 18f),
                Mathf.Max(listRect.height, folders.Count * RowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            string defaultFolderId = FrameworkTagFolderUtility.GetDefaultFolder(tag)?.Id;
            for (int i = 0; i < folders.Count; i++)
            {
                FrameworkTagFolderDefinition folder = folders[i];
                Rect row = new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 2f);
                int count = folderAssignments.CountAssigned(
                    targetKeys, assignments, tag.Id, folder.Id, defaultFolderId);
                bool all = targetKeys.Count > 0 && count == targetKeys.Count;
                bool partial = count > 0 && !all;
                Widgets.DrawBoxSolid(row, new Color(0.10f, 0.10f, 0.10f, 0.30f));
                if (all)
                    Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row))
                    Widgets.DrawHighlight(row);
                Widgets.Label(new Rect(row.x + 8f, row.y + 6f, row.width - 16f, 25f),
                    Text.ClampTextWithEllipsis(row, folder.Name + " (" + count + " / " + targetKeys.Count + ")"));
                if (partial)
                    TooltipHandler.TipRegion(row, "LillyFramework_TagFolderPartial".Translate(count, targetKeys.Count));

                if (Widgets.ButtonInvisible(row))
                {
                    if (folderAssignments.SetFolder(targetKeys, library, assignments, tag.Id, folder.Id) > 0)
                        onChanged?.Invoke();
                    Close();
                    return;
                }
            }
            Widgets.EndScrollView();

            Rect closeRect = new Rect(inner.xMax - 110f, inner.yMax - 28f, 110f, 26f);
            if (Widgets.ButtonText(closeRect, "LillyFramework_Cancel".Translate()))
                Close();
        }
    }
}
