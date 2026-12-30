using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Tags;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    public sealed class FrameworkTagManagerWindow : Window
    {
        private const float RowHeight = 43f;
        private const float ScrollbarWidth = 18f;
        private readonly FrameworkTagLibrary library;
        private readonly FrameworkTagAssignments assignments;
        private readonly FrameworkTagFolderAssignments folderAssignments;
        private readonly Action onChanged;
        private readonly Dictionary<string, string> nameDrafts =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private Vector2 scrollPosition;
        private string newTagName = string.Empty;

        public override Vector2 InitialSize => new Vector2(
            Mathf.Clamp(global::Verse.UI.screenWidth * 0.52f, 560f, 900f),
            Mathf.Clamp(global::Verse.UI.screenHeight * 0.72f, 520f, 900f));

        public FrameworkTagManagerWindow(
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments = null,
            Action onChanged = null)
            : this(library, assignments, onChanged, null)
        {
        }

        public FrameworkTagManagerWindow(
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            Action onChanged,
            FrameworkTagFolderAssignments folderAssignments)
        {
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            this.assignments = assignments;
            this.onChanged = onChanged;
            this.folderAssignments = folderAssignments;
            library.EnsureDefaults();
            assignments?.EnsureDefaults();
            folderAssignments?.EnsureDefaults();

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
            Widgets.DrawMenuSection(inRect);
            Rect inner = inRect.ContractedBy(7f);
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 30f),
                "LillyFramework_TagManagerTitle".Translate());
            Text.Font = GameFont.Small;

            float createY = inner.y + 36f;
            const float addWidth = 100f;
            newTagName = Widgets.TextField(new Rect(inner.x, createY,
                Mathf.Max(80f, inner.width - addWidth - 7f), 30f), newTagName);
            if (Widgets.ButtonText(new Rect(inner.xMax - addWidth, createY, addWidth, 30f),
                "LillyFramework_TagCreate".Translate()))
                CreateTag();

            float listY = createY + 38f;
            Rect listRect = new Rect(inner.x, listY, inner.width,
                Mathf.Max(80f, inner.yMax - listY - 40f));
            List<FrameworkTagDefinition> tags = library.GetOrderedTags().ToList();
            Rect viewRect = new Rect(0f, 0f, listRect.width - ScrollbarWidth,
                Mathf.Max(listRect.height, tags.Count * RowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            for (int i = 0; i < tags.Count; i++)
                DrawTagRow(new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 2f), tags[i], i);
            if (tags.Count == 0)
                Widgets.Label(new Rect(8f, 8f, viewRect.width - 16f, 26f),
                    "LillyFramework_TagNoTags".Translate());
            Widgets.EndScrollView();

            Rect closeRect = new Rect(inner.xMax - 110f, inner.yMax - 32f, 110f, 28f);
            if (Widgets.ButtonText(closeRect, "LillyFramework_Cancel".Translate()))
                Close();
        }

        private void DrawTagRow(Rect rect, FrameworkTagDefinition tag, int index)
        {
            Widgets.DrawBoxSolid(rect, index % 2 == 0
                ? new Color(0.08f, 0.08f, 0.08f, 0.45f)
                : new Color(0.16f, 0.16f, 0.16f, 0.35f));

            const float swatchWidth = 34f;
            const float moveWidth = 25f;
            const float renameWidth = 58f;
            const float deleteWidth = 54f;
            const float folderWidth = 28f;
            float x = rect.x + 5f;
            Rect swatch = new Rect(x, rect.y + 6f, swatchWidth, 27f);
            Color background = FrameworkTagColorUtility.GetBackgroundColor(tag.ColorHex);
            Widgets.DrawBoxSolid(swatch, background);
            Widgets.DrawBox(swatch);
            if (!tag.IsSystem && Widgets.ButtonInvisible(swatch))
            {
                FrameworkTagDefinition selectedTag = tag;
                Find.WindowStack.Add(new FrameworkTagColorPickerWindow(selectedTag.ColorHex, colorHex =>
                {
                    if (library.TrySetColor(selectedTag.Id, colorHex))
                        NotifyChanged();
                }));
            }
            TooltipHandler.TipRegion(swatch, tag.IsSystem
                ? "LillyFramework_TagSystemTooltip".Translate()
                : "LillyFramework_TagColor".Translate());

            x = swatch.xMax + 6f;
            float optionalFolderWidth = folderAssignments == null || tag.IsSystem ? 0f : folderWidth + 3f;
            float fixedWidth = moveWidth * 2f + renameWidth + deleteWidth + optionalFolderWidth + 24f;
            Rect nameRect = new Rect(x, rect.y + 7f,
                Mathf.Max(70f, rect.width - (x - rect.x) - fixedWidth), 26f);
            if (tag.IsSystem)
                Widgets.Label(nameRect, tag.Name);
            else
            {
                if (!nameDrafts.TryGetValue(tag.Id, out string draft))
                {
                    draft = tag.Name;
                    nameDrafts[tag.Id] = draft;
                }
                string updated = Widgets.TextField(nameRect, draft);
                if (!string.Equals(updated, draft, StringComparison.Ordinal))
                    nameDrafts[tag.Id] = updated;
            }

            if (tag.IsSystem)
                return;

            x = nameRect.xMax + 4f;
            Rect renameRect = new Rect(x, rect.y + 7f, renameWidth, 26f);
            if (Widgets.ButtonText(renameRect, "LillyFramework_Rename".Translate()))
            {
                if (library.TryRename(tag.Id, nameDrafts[tag.Id]))
                {
                    nameDrafts[tag.Id] = tag.Name;
                    NotifyChanged();
                }
                else
                    Messages.Message("LillyFramework_TagRenameInvalid".Translate(),
                        MessageTypeDefOf.RejectInput, false);
            }

            x = renameRect.xMax + 3f;
            Rect upRect = new Rect(x, rect.y + 7f, moveWidth, 26f);
            if (Widgets.ButtonText(upRect, "↑") && library.Move(tag.Id, index - 1))
                NotifyChanged();

            x = upRect.xMax + 2f;
            Rect downRect = new Rect(x, rect.y + 7f, moveWidth, 26f);
            if (Widgets.ButtonText(downRect, "↓") && library.Move(tag.Id, index + 1))
                NotifyChanged();

            x = downRect.xMax + 3f;
            if (folderAssignments != null && assignments != null)
            {
                Rect folderRect = new Rect(x, rect.y + 7f, folderWidth, 26f);
                if (Widgets.ButtonText(folderRect, "F"))
                    Find.WindowStack.Add(new FrameworkTagFolderManagerWindow(
                        library, assignments, folderAssignments, tag.Id, onChanged));
                TooltipHandler.TipRegion(folderRect, "LillyFramework_TagFolderManage".Translate());
                x = folderRect.xMax + 3f;
            }

            Rect deleteRect = new Rect(x, rect.y + 7f, deleteWidth, 26f);
            if (Widgets.ButtonText(deleteRect, "LillyFramework_Delete".Translate()))
            {
                string tagId = tag.Id;
                string tagName = tag.Name;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "LillyFramework_TagDeleteConfirm".Translate(tagName),
                    () => RemoveTag(tagId)));
            }
        }

        private void CreateTag()
        {
            if (!library.TryCreate(newTagName, out FrameworkTagDefinition created))
            {
                Messages.Message("LillyFramework_TagCreateInvalid".Translate(),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            newTagName = string.Empty;
            nameDrafts[created.Id] = created.Name;
            NotifyChanged();
        }

        private void RemoveTag(string tagId)
        {
            if (!FrameworkTagManagementUtility.RemoveTag(
                library, assignments, folderAssignments, tagId))
                return;
            nameDrafts.Remove(tagId);
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            onChanged?.Invoke();
        }
    }
}
