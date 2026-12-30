using System;
using System.Collections.Generic;
using Lilly.Framework.Tags;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    public sealed class FrameworkTagFolderManagerWindow : Window
    {
        private const float RowHeight = 42f;
        private const string CreateControlName = "LillyFrameworkTagFolderCreateName";
        private readonly FrameworkTagLibrary library;
        private readonly FrameworkTagAssignments assignments;
        private readonly FrameworkTagFolderAssignments folderAssignments;
        private readonly string tagId;
        private readonly Action onChanged;
        private readonly Dictionary<string, string> drafts =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private Vector2 scrollPosition;
        private string newFolderName = string.Empty;
        private bool focusInputOnOpen = true;

        public override Vector2 InitialSize => new Vector2(
            Mathf.Clamp(global::Verse.UI.screenWidth * 0.42f, 480f, 700f),
            Mathf.Clamp(global::Verse.UI.screenHeight * 0.62f, 440f, 760f));

        public FrameworkTagFolderManagerWindow(
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            FrameworkTagFolderAssignments folderAssignments,
            string tagId,
            Action onChanged = null)
        {
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            this.assignments = assignments ?? throw new ArgumentNullException(nameof(assignments));
            this.folderAssignments = folderAssignments ?? throw new ArgumentNullException(nameof(folderAssignments));
            this.tagId = tagId ?? string.Empty;
            this.onChanged = onChanged;
            library.EnsureDefaults();
            assignments.EnsureDefaults();
            folderAssignments.EnsureDefaults();

            forcePause = false;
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
            FrameworkTagDefinition tag = library.Find(tagId);
            if (tag == null || tag.IsSystem)
            {
                Widgets.Label(inRect, "LillyFramework_TagFolderUnavailable".Translate());
                return;
            }

            Widgets.DrawMenuSection(inRect);
            Rect inner = inRect.ContractedBy(7f);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 30f),
                "LillyFramework_TagFolderManagerTitle".Translate(tag.Name));
            Text.Font = GameFont.Small;

            float createY = inner.y + 36f;
            const float addWidth = 100f;
            Rect nameRect = new Rect(inner.x, createY, Mathf.Max(80f, inner.width - addWidth - 7f), 30f);
            GUI.SetNextControlName(CreateControlName);
            newFolderName = Widgets.TextField(nameRect, newFolderName);
            if (Widgets.ButtonText(new Rect(inner.xMax - addWidth, createY, addWidth, 30f),
                "LillyFramework_TagFolderCreate".Translate()))
                CreateFolder(tag);

            Event e = Event.current;
            bool enter = e.type == EventType.KeyDown
                && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                && GUI.GetNameOfFocusedControl() == CreateControlName
                && string.IsNullOrEmpty(UnityEngine.Input.compositionString);
            if (focusInputOnOpen && e.type == EventType.Repaint)
            {
                GUI.FocusControl(CreateControlName);
                focusInputOnOpen = false;
            }
            if (enter)
            {
                e.Use();
                CreateFolder(tag);
            }

            float listY = createY + 38f;
            Rect listRect = new Rect(inner.x, listY, inner.width,
                Mathf.Max(80f, inner.yMax - listY - 34f));
            var folders = FrameworkTagFolderUtility.GetOrderedFolders(tag);
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 18f),
                Mathf.Max(listRect.height, folders.Count * RowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            for (int i = 0; i < folders.Count; i++)
                DrawFolderRow(new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 1f),
                    tag, folders[i], i);
            Widgets.EndScrollView();

            Rect closeRect = new Rect(inner.xMax - 110f, inner.yMax - 28f, 110f, 26f);
            if (Widgets.ButtonText(closeRect, "LillyFramework_Cancel".Translate()))
                Close();
        }

        private void DrawFolderRow(Rect rect, FrameworkTagDefinition tag,
            FrameworkTagFolderDefinition folder, int index)
        {
            Widgets.DrawBoxSolid(rect, index % 2 == 0
                ? new Color(0.08f, 0.08f, 0.08f, 0.45f)
                : new Color(0.16f, 0.16f, 0.16f, 0.35f));

            const float renameWidth = 58f;
            const float moveWidth = 25f;
            const float deleteWidth = 54f;
            Rect nameRect = new Rect(rect.x + 6f, rect.y + 7f,
                Mathf.Max(80f, rect.width - renameWidth - moveWidth * 2f - deleteWidth - 38f), 26f);
            if (!drafts.TryGetValue(folder.Id, out string draft))
            {
                draft = folder.Name;
                drafts[folder.Id] = draft;
            }
            string updated = Widgets.TextField(nameRect, draft);
            if (!string.Equals(updated, draft, StringComparison.Ordinal))
                drafts[folder.Id] = updated;

            int count = folderAssignments.CountAssigned(
                assignments.GetTargetKeys(tag.Id), assignments, tag.Id, folder.Id,
                FrameworkTagFolderUtility.GetDefaultFolder(tag)?.Id);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(nameRect.x, rect.y + 30f, nameRect.width, 10f), count.ToString());
            Text.Font = GameFont.Small;

            float x = nameRect.xMax + 3f;
            Rect renameRect = new Rect(x, rect.y + 7f, renameWidth, 26f);
            if (Widgets.ButtonText(renameRect, "LillyFramework_Rename".Translate()))
            {
                if (FrameworkTagFolderUtility.TryRename(tag, folder.Id, drafts[folder.Id]))
                {
                    drafts[folder.Id] = folder.Name;
                    onChanged?.Invoke();
                }
                else
                    Messages.Message("LillyFramework_TagFolderNameInvalid".Translate(),
                        MessageTypeDefOf.RejectInput, false);
            }

            x = renameRect.xMax + 3f;
            Rect upRect = new Rect(x, rect.y + 7f, moveWidth, 26f);
            if (Widgets.ButtonText(upRect, "↑") && FrameworkTagFolderUtility.Move(tag, folder.Id, index - 1))
                onChanged?.Invoke();

            x = upRect.xMax + 2f;
            Rect downRect = new Rect(x, rect.y + 7f, moveWidth, 26f);
            if (Widgets.ButtonText(downRect, "↓") && FrameworkTagFolderUtility.Move(tag, folder.Id, index + 1))
                onChanged?.Invoke();

            x = downRect.xMax + 3f;
            Rect deleteRect = new Rect(x, rect.y + 7f, deleteWidth, 26f);
            bool isDefault = string.Equals(folder.Id, FrameworkTagFolderDefinition.DefaultFolderId,
                StringComparison.Ordinal);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !isDefault;
            if (Widgets.ButtonText(deleteRect, "LillyFramework_Delete".Translate()))
            {
                string folderId = folder.Id;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "LillyFramework_TagFolderDeleteConfirm".Translate(folder.Name),
                    () => RemoveFolder(tag, folderId)));
            }
            GUI.enabled = enabled;
            if (isDefault)
                TooltipHandler.TipRegion(deleteRect, "LillyFramework_TagFolderDefaultTooltip".Translate());
        }

        private void CreateFolder(FrameworkTagDefinition tag)
        {
            if (!FrameworkTagFolderUtility.TryCreate(tag, newFolderName, out FrameworkTagFolderDefinition created))
            {
                Messages.Message("LillyFramework_TagFolderNameInvalid".Translate(),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            newFolderName = string.Empty;
            drafts[created.Id] = created.Name;
            onChanged?.Invoke();
        }

        private void RemoveFolder(FrameworkTagDefinition tag, string folderId)
        {
            if (FrameworkTagFolderUtility.Remove(tag, folderId, folderAssignments))
            {
                drafts.Remove(folderId);
                onChanged?.Invoke();
            }
        }
    }
}
