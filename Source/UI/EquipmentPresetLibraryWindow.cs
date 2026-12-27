using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Application;
using Lilly.Framework.Core;
using RimWorld;
using Lilly.Framework.Integration;
using Lilly.Framework.Settings;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Management UI for optional per-target equipment preset libraries.
    /// </summary>
    public sealed class EquipmentPresetLibraryWindow : Window
    {
        private readonly IEquipmentSettingsPresetLibraryHost host;
        private string selectedCategoryId;
        private string newCategoryName = string.Empty;
        private string editingCategoryId = string.Empty;
        private string editingCategoryName = string.Empty;
        private string presetSearch = string.Empty;
        private string targetSearch = string.Empty;
        private string backupName = "기본 설정";
        private string selectedBackup;
        private Vector2 presetScroll;
        private Vector2 targetScroll;

        public EquipmentPresetLibraryWindow(IEquipmentSettingsPresetLibraryHost host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            host.PresetLibrary.EnsureDefaults();
            selectedCategoryId = host.PresetLibrary.GetActivePreset()?.CategoryId;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = true;
            doCloseButton = false;
            draggable = true;
            resizeable = true;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize =>
            new Vector2(
                Mathf.Clamp(global::Verse.UI.screenWidth * 0.82f, 820f, 1400f),
                Mathf.Clamp(global::Verse.UI.screenHeight * 0.82f, 600f, 1050f));

        public override void PreClose()
        {
            host.WriteSettings();
            base.PreClose();
        }

        public override void DoWindowContents(Rect inRect)
        {
            EquipmentPresetLibrary library = host.PresetLibrary;
            library.EnsureDefaults();
            Widgets.DrawMenuSection(inRect);
            Rect inner = inRect.ContractedBy(8f);

            float headerHeight = 34f;
            Widgets.Label(new Rect(inner.x, inner.y, 170f, headerHeight),
                "LillyFramework_PresetLibraryTitle".Translate());

            Rect backupNameRect = new Rect(inner.x + 178f, inner.y + 3f, 155f, 26f);
            backupName = Widgets.TextField(backupNameRect, backupName);
            Rect saveBackupRect = new Rect(backupNameRect.xMax + 5f, inner.y + 3f, 78f, 26f);
            if (Widgets.ButtonText(saveBackupRect, "LillyFramework_BackupSave".Translate()))
                SaveBackup();

            List<string> backupNames = EquipmentSettingsBackupManager.GetBackupNames(host.Content?.PackageId);
            Rect backupSelectRect = new Rect(saveBackupRect.xMax + 5f, inner.y + 3f, 145f, 26f);
            string backupButtonLabel = string.IsNullOrWhiteSpace(selectedBackup)
                ? "LillyFramework_BackupSelect".Translate().ToString()
                : selectedBackup;
            if (Widgets.ButtonText(backupSelectRect,
                Text.ClampTextWithEllipsis(backupSelectRect, backupButtonLabel)))
            {
                List<FloatMenuOption> options = backupNames.Select(name =>
                    new FloatMenuOption(name, () => selectedBackup = name)).ToList();
                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_BackupEmpty".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(backupSelectRect, backupButtonLabel);

            Rect loadBackupRect = new Rect(backupSelectRect.xMax + 5f, inner.y + 3f, 78f, 26f);
            bool canLoad = !string.IsNullOrWhiteSpace(selectedBackup);
            if (Widgets.ButtonText(loadBackupRect, "LillyFramework_BackupLoad".Translate(), true, true, canLoad))
                LoadBackup();

            float bodyY = inner.y + headerHeight + 6f;
            float leftWidth = Mathf.Clamp(inner.width * 0.31f, 250f, 390f);
            Rect left = new Rect(inner.x, bodyY, leftWidth, inner.height - headerHeight - 6f);
            Rect right = new Rect(left.xMax + 7f, bodyY,
                inner.width - leftWidth - 7f, left.height);
            DrawPresetList(left, library);
            DrawPresetEditor(right, library);
        }

        private void DrawPresetList(Rect rect, EquipmentPresetLibrary library)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            float y = inner.y;
            Widgets.Label(new Rect(inner.x, y, inner.width, 22f),
                "LillyFramework_CategoriesAndPresets".Translate());
            y += 24f;

            const float addWidth = 58f;
            const float categoryNameWidth = 170f;
            newCategoryName = Widgets.TextField(
                new Rect(inner.x, y, categoryNameWidth, 24f),
                newCategoryName);
            Rect addCategoryRect = new Rect(inner.xMax - addWidth, y, addWidth, 24f);
            if (Widgets.ButtonText(addCategoryRect, "LillyFramework_Add".Translate()))
                AddCategory(library);
            y += 29f;

            const float searchLabelWidth = 55f;
            Widgets.Label(new Rect(inner.x, y, searchLabelWidth, 24f), "LillyFramework_Search".Translate());
            Rect searchRect = new Rect(inner.x + searchLabelWidth + 3f, y, 230f, 24f);
            presetSearch = Widgets.TextField(searchRect, presetSearch);
            y += 29f;
            Rect listRect = new Rect(inner.x, y, inner.width, inner.yMax - y - 94f);
            float contentHeight = library.Categories.Sum(category =>
                24f + library.Presets.Count(preset => preset.CategoryId == category.Id
                    && MatchesPreset(preset, presetSearch)) * 27f) + 8f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f,
                Mathf.Max(listRect.height, contentHeight));
            Widgets.BeginScrollView(listRect, ref presetScroll, viewRect);
            float rowY = 0f;

            foreach (EquipmentPresetCategory category in library.Categories)
            {
                List<EquipmentPresetDefinition> presets = library.Presets
                    .Where(preset => preset.CategoryId == category.Id && MatchesPreset(preset, presetSearch))
                    .OrderBy(preset => preset.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (presets.Count == 0 && !MatchesText(category.Name, presetSearch))
                    continue;

                bool categorySelected = selectedCategoryId == category.Id;
                const float actionWidth = 64f;
                const float renameWidth = 72f;
                Rect categoryRect = new Rect(0f, rowY, viewRect.width, 23f);
                if (categorySelected)
                    Widgets.DrawHighlight(categoryRect);

                if (editingCategoryId == category.Id)
                {
                    float fieldWidth = Mathf.Min(180f,
                        Mathf.Max(70f, viewRect.width - actionWidth * 2f - 8f));
                    editingCategoryName = Widgets.TextField(
                        new Rect(2f, rowY, fieldWidth, 22f), editingCategoryName);
                    if (Widgets.ButtonText(new Rect(fieldWidth + 4f, rowY, actionWidth, 22f),
                        "LillyFramework_Save".Translate()))
                    {
                        string renamed = (editingCategoryName ?? string.Empty).Trim();
                        if (renamed.Length > 0 && !library.Categories.Any(item => item.Id != category.Id
                            && string.Equals(item.Name, renamed, StringComparison.OrdinalIgnoreCase)))
                            category.Name = renamed;
                        editingCategoryId = string.Empty;
                        editingCategoryName = string.Empty;
                        host.WriteSettings();
                    }
                    if (Widgets.ButtonText(new Rect(fieldWidth + actionWidth + 7f, rowY, actionWidth, 22f),
                        "LillyFramework_Cancel".Translate()))
                    {
                        editingCategoryId = string.Empty;
                        editingCategoryName = string.Empty;
                    }
                }
                else
                {
                    float labelWidth = Mathf.Max(70f, viewRect.width - actionWidth - renameWidth - 10f);
                    Rect categoryLabelRect = new Rect(2f, rowY, labelWidth, 22f);
                    if (Widgets.ButtonInvisible(categoryLabelRect))
                        selectedCategoryId = category.Id;
                    Widgets.Label(categoryLabelRect,
                        Text.ClampTextWithEllipsis(categoryLabelRect, category.Name));
                    TooltipHandler.TipRegion(categoryLabelRect, category.Name);
                    if (Widgets.ButtonText(new Rect(labelWidth + 4f, rowY, renameWidth, 22f),
                        "LillyFramework_Rename".Translate()))
                    {
                        editingCategoryId = category.Id;
                        editingCategoryName = category.Name;
                    }
                    bool canDeleteCategory = library.Categories.Count > 1;
                    if (Widgets.ButtonText(new Rect(labelWidth + renameWidth + 8f, rowY,
                        actionWidth, 22f), "LillyFramework_Delete".Translate(), true, true, canDeleteCategory))
                        DeleteCategory(library, category);
                }
                rowY += 25f;

                foreach (EquipmentPresetDefinition preset in presets)
                {
                    bool active = preset.Id == library.ActivePresetId;
                    Rect presetRect = new Rect(9f, rowY, viewRect.width - 12f, 25f);
                    if (active)
                        Widgets.DrawHighlight(presetRect);
                    if (Widgets.ButtonInvisible(presetRect))
                    {
                        library.ActivePresetId = preset.Id;
                        selectedCategoryId = preset.CategoryId;
                        host.WriteSettings();
                    }
                    Color old = GUI.color;
                    GUI.color = active ? Color.white : new Color(0.84f, 0.87f, 0.90f, 1f);
                    string marker = preset.Id == library.DefaultPresetId ? "★ " : string.Empty;
                    Widgets.Label(presetRect.ContractedBy(4f), marker + preset.Name);
                    GUI.color = old;
                    rowY += 27f;
                }
            }

            if (rowY <= 0f)
                Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();

            float buttonsY = listRect.yMax + 6f;
            const float gap = 5f;
            const float buttonWidth = 74f;
            Rect newPresetRect = new Rect(inner.x, buttonsY, buttonWidth, 27f);
            if (Widgets.ButtonText(newPresetRect, "LillyFramework_NewPresetShort".Translate()))
                CreatePreset(library);
            TooltipHandler.TipRegion(newPresetRect, "LillyFramework_NewPreset".Translate());

            Rect duplicateRect = new Rect(newPresetRect.xMax + gap, buttonsY, buttonWidth, 27f);
            if (Widgets.ButtonText(duplicateRect, "LillyFramework_DuplicatePresetShort".Translate()))
                DuplicatePreset(library);
            TooltipHandler.TipRegion(duplicateRect, "LillyFramework_DuplicatePreset".Translate());

            EquipmentPresetDefinition activePreset = library.GetActivePreset();
            bool canDelete = library.Presets.Count > 1 && activePreset != null;
            Rect deletePresetRect = new Rect(duplicateRect.xMax + gap, buttonsY, buttonWidth, 27f);
            if (Widgets.ButtonText(deletePresetRect, "LillyFramework_DeletePresetShort".Translate(), true, true, canDelete))
            {
                if (library.DeletePreset(activePreset.Id))
                    host.WriteSettings();
            }
            TooltipHandler.TipRegion(deletePresetRect, "LillyFramework_DeletePreset".Translate());

            Rect defaultRect = new Rect(inner.x, buttonsY + 32f, 150f, 25f);
            if (Widgets.ButtonText(defaultRect,
                "LillyFramework_SetDefaultPresetShort".Translate()))
            {
                if (activePreset != null)
                {
                    library.DefaultPresetId = activePreset.Id;
                    host.WriteSettings();
                }
            }
            TooltipHandler.TipRegion(defaultRect,
                "LillyFramework_SetDefaultPreset".Translate(activePreset?.Name ?? string.Empty));
        }

        private void DrawPresetEditor(Rect rect, EquipmentPresetLibrary library)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(7f);
            EquipmentPresetDefinition preset = library.GetActivePreset();
            if (preset == null)
            {
                Widgets.Label(inner, "LillyFramework_NoPreset".Translate());
                return;
            }

            float y = inner.y;
            Widgets.Label(new Rect(inner.x, y, inner.width, 24f),
                "LillyFramework_PresetDetails".Translate());
            y += 28f;

            Widgets.Label(new Rect(inner.x, y, 112f, 24f), "LillyFramework_PresetName".Translate());
            preset.Name = Widgets.TextField(new Rect(inner.x + 116f, y,
                Mathf.Min(360f, Mathf.Max(0f, inner.width - 116f)), 24f), preset.Name);
            y += 29f;

            Widgets.Label(new Rect(inner.x, y, 112f, 24f),
                "LillyFramework_PresetDescription".Translate());
            preset.Description = Widgets.TextField(new Rect(inner.x + 116f, y,
                Mathf.Min(360f, Mathf.Max(0f, inner.width - 116f)), 24f), preset.Description ?? string.Empty);
            y += 29f;

            Widgets.Label(new Rect(inner.x, y, 112f, 24f), "LillyFramework_PresetCategory".Translate());
            Rect categoryButton = new Rect(inner.x + 116f, y, 250f, 24f);
            string categoryLabel = library.Categories.FirstOrDefault(item => item.Id == preset.CategoryId)?.Name
                ?? "LillyFramework_Uncategorized".Translate();
            if (Widgets.ButtonText(categoryButton,
                Text.ClampTextWithEllipsis(categoryButton, categoryLabel)))
            {
                List<FloatMenuOption> options = library.Categories.Select(category =>
                    new FloatMenuOption(category.Name, () =>
                    {
                        preset.CategoryId = category.Id;
                        selectedCategoryId = category.Id;
                        host.WriteSettings();
                    })).ToList();
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(categoryButton, categoryLabel);
            y += 30f;

            bool wasDefault = library.DefaultPresetId == preset.Id;
            bool isDefault = wasDefault;
            Widgets.CheckboxLabeled(new Rect(inner.x, y, inner.width, 25f),
                "LillyFramework_IsDefaultPreset".Translate(), ref isDefault);
            if (isDefault && !wasDefault)
            {
                library.DefaultPresetId = preset.Id;
                host.WriteSettings();
            }
            else if (!isDefault && wasDefault)
            {
                library.DefaultPresetId = library.Presets.FirstOrDefault(item => item.Id != preset.Id)?.Id;
                host.WriteSettings();
            }
            y += 31f;

            Widgets.Label(new Rect(inner.x, y, inner.width, 23f),
                "LillyFramework_TargetAssignments".Translate());
            y += 25f;
            Widgets.Label(new Rect(inner.x, y, 55f, 24f), "LillyFramework_Search".Translate());
            targetSearch = Widgets.TextField(new Rect(inner.x + 58f, y, 250f, 24f), targetSearch);
            y += 28f;

            List<ThingDef> targets = DefSelectionUtility.FilterAndSort(
                host.GetTargets(), targetSearch);

            Rect targetListRect = new Rect(inner.x, y, inner.width, inner.yMax - y - 32f);
            int modGroups = targets.Select(DefSelectionUtility.GetModGroupKey)
                .Distinct(StringComparer.Ordinal).Count();
            float targetContentHeight = targets.Count * 25f + modGroups * 21f + 8f;
            Rect targetViewRect = new Rect(0f, 0f, targetListRect.width - 16f,
                Mathf.Max(targetListRect.height, targetContentHeight));
            Widgets.BeginScrollView(targetListRect, ref targetScroll, targetViewRect);
            float rowY = 0f;
            string previousMod = null;
            foreach (ThingDef target in targets)
            {
                string modName = DefSelectionUtility.GetModGroupLabel(target);
                if (previousMod != modName)
                {
                    Widgets.Label(new Rect(2f, rowY, targetViewRect.width - 4f, 20f), modName);
                    rowY += 21f;
                    previousMod = modName;
                }

                bool assigned = library.GetAssignedPresetId(target) == preset.Id;
                bool checkedValue = assigned;
                Widgets.CheckboxLabeled(new Rect(4f, rowY, targetViewRect.width - 8f, 24f),
                    target.LabelCap + " [" + target.defName + "]", ref checkedValue);
                if (checkedValue != assigned)
                {
                    if (checkedValue)
                        library.AssignTarget(target, preset.Id);
                    else
                        library.UnassignTarget(target);
                    host.WriteSettings();
                }
                rowY += 25f;
            }

            if (targets.Count == 0)
                Widgets.Label(new Rect(4f, 4f, targetViewRect.width - 8f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

        private void DeleteCategory(
            EquipmentPresetLibrary library,
            EquipmentPresetCategory category)
        {
            if (library == null || category == null || library.Categories.Count <= 1)
                return;

            List<EquipmentPresetCategory> destinations = library.Categories
                .Where(item => item.Id != category.Id).ToList();
            List<FloatMenuOption> options = destinations.Select(destination =>
                new FloatMenuOption(destination.Name, () =>
                {
                    foreach (EquipmentPresetDefinition preset in library.Presets
                        .Where(item => item.CategoryId == category.Id))
                        preset.CategoryId = destination.Id;
                    library.Categories.Remove(category);
                    if (selectedCategoryId == category.Id)
                        selectedCategoryId = destination.Id;
                    host.WriteSettings();
                })).ToList();
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void AddCategory(EquipmentPresetLibrary library)
        {
            string name = (newCategoryName ?? string.Empty).Trim();
            if (name.Length == 0)
                return;
            if (library.Categories.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                Messages.Message("LillyFramework_CategoryAlreadyExists".Translate(name),
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            EquipmentPresetCategory category = new EquipmentPresetCategory(name);
            library.Categories.Add(category);
            selectedCategoryId = category.Id;
            newCategoryName = string.Empty;
            host.WriteSettings();
        }

        private void CreatePreset(EquipmentPresetLibrary library)
        {
            string categoryId = selectedCategoryId;
            if (string.IsNullOrWhiteSpace(categoryId)
                || !library.Categories.Any(item => item.Id == categoryId))
                categoryId = library.Categories[0].Id;
            var preset = new EquipmentPresetDefinition(categoryId,
                "새 프리셋 " + (library.Presets.Count + 1));
            EquipmentSettingsProfile active = library.GetActivePreset()?.Profile;
            if (active != null)
                preset.Profile.CopyAllFrom(active);
            preset.Profile.Name = preset.Name;
            library.Presets.Add(preset);
            library.ActivePresetId = preset.Id;
            selectedCategoryId = categoryId;
            host.WriteSettings();
        }

        private void DuplicatePreset(EquipmentPresetLibrary library)
        {
            EquipmentPresetDefinition source = library.GetActivePreset();
            if (source == null)
                return;
            var duplicate = new EquipmentPresetDefinition(source.CategoryId,
                source.Name + " Copy");
            duplicate.Profile.CopyAllFrom(source.Profile);
            duplicate.Profile.Name = duplicate.Name;
            library.Presets.Add(duplicate);
            library.ActivePresetId = duplicate.Id;
            selectedCategoryId = duplicate.CategoryId;
            host.WriteSettings();
        }

        private void SaveBackup()
        {
            try
            {
                backupName = EquipmentSettingsBackupManager.Save(
                    host.Content?.PackageId ?? "Lilly.Framework",
                    backupName,
                    host.PresetLibrary);
                selectedBackup = backupName;
                Messages.Message("LillyFramework_BackupSaved".Translate(backupName),
                    MessageTypeDefOf.PositiveEvent, false);
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] Preset library backup failed: " + exception);
                Messages.Message("LillyFramework_BackupFailed".Translate(),
                    MessageTypeDefOf.RejectInput, false);
            }
        }

        private void LoadBackup()
        {
            try
            {
                EquipmentPresetLibrary loaded = EquipmentSettingsBackupManager.Load<EquipmentPresetLibrary>(
                    host.Content?.PackageId ?? "Lilly.Framework", selectedBackup);
                host.PresetLibrary.CopyFrom(loaded);
                selectedCategoryId = host.PresetLibrary.GetActivePreset()?.CategoryId;
                host.WriteSettings();
                Messages.Message("LillyFramework_BackupLoaded".Translate(selectedBackup),
                    MessageTypeDefOf.PositiveEvent, false);
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] Preset library restore failed: " + exception);
                Messages.Message("LillyFramework_BackupFailed".Translate(),
                    MessageTypeDefOf.RejectInput, false);
            }
        }

        private static bool MatchesPreset(EquipmentPresetDefinition preset, string search)
        {
            return MatchesText(preset?.Name, search)
                || MatchesText(preset?.Description, search)
                || MatchesText(preset?.Profile?.Name, search);
        }

        private static bool MatchesText(string value, string search)
        {
            return string.IsNullOrWhiteSpace(search) || (!string.IsNullOrEmpty(value)
                && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }
}
