using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Application;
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
            if (Widgets.ButtonText(backupSelectRect,
                string.IsNullOrWhiteSpace(selectedBackup)
                    ? "LillyFramework_BackupSelect".Translate()
                    : selectedBackup))
            {
                List<FloatMenuOption> options = backupNames.Select(name =>
                    new FloatMenuOption(name, () => selectedBackup = name)).ToList();
                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_BackupEmpty".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }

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

            float addWidth = 58f;
            newCategoryName = Widgets.TextField(
                new Rect(inner.x, y, Mathf.Max(60f, inner.width - addWidth - 4f), 24f),
                newCategoryName);
            Rect addCategoryRect = new Rect(inner.xMax - addWidth, y, addWidth, 24f);
            if (Widgets.ButtonText(addCategoryRect, "LillyFramework_Add".Translate()))
                AddCategory(library);
            y += 29f;

            presetSearch = Widgets.TextField(new Rect(inner.x, y, inner.width, 24f), presetSearch);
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
                float actionWidth = 48f;
                float renameWidth = 54f;
                Rect categoryRect = new Rect(0f, rowY, viewRect.width, 23f);
                if (categorySelected)
                    Widgets.DrawHighlight(categoryRect);

                if (editingCategoryId == category.Id)
                {
                    float fieldWidth = Mathf.Max(70f, viewRect.width - actionWidth * 2f - 8f);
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
                    if (Widgets.ButtonText(new Rect(2f, rowY, labelWidth, 22f), category.Name))
                        selectedCategoryId = category.Id;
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
            float gap = 4f;
            float buttonWidth = (inner.width - gap * 2f) / 3f;
            if (Widgets.ButtonText(new Rect(inner.x, buttonsY, buttonWidth, 27f),
                "LillyFramework_NewPreset".Translate()))
                CreatePreset(library);
            if (Widgets.ButtonText(new Rect(inner.x + buttonWidth + gap, buttonsY, buttonWidth, 27f),
                "LillyFramework_DuplicatePreset".Translate()))
                DuplicatePreset(library);
            EquipmentPresetDefinition activePreset = library.GetActivePreset();
            bool canDelete = library.Presets.Count > 1 && activePreset != null;
            if (Widgets.ButtonText(new Rect(inner.x + (buttonWidth + gap) * 2f, buttonsY,
                buttonWidth, 27f), "LillyFramework_DeletePreset".Translate(), true, true, canDelete))
            {
                if (library.DeletePreset(activePreset.Id))
                    host.WriteSettings();
            }

            Rect defaultRect = new Rect(inner.x, buttonsY + 32f, inner.width, 25f);
            if (Widgets.ButtonText(defaultRect,
                "LillyFramework_SetDefaultPreset".Translate(library.GetDefaultPreset()?.Name ?? string.Empty)))
            {
                if (activePreset != null)
                {
                    library.DefaultPresetId = activePreset.Id;
                    host.WriteSettings();
                }
            }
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
                inner.width - 116f, 24f), preset.Name);
            y += 29f;

            Widgets.Label(new Rect(inner.x, y, 112f, 24f),
                "LillyFramework_PresetDescription".Translate());
            preset.Description = Widgets.TextField(new Rect(inner.x + 116f, y,
                inner.width - 116f, 24f), preset.Description ?? string.Empty);
            y += 29f;

            Widgets.Label(new Rect(inner.x, y, 112f, 24f), "LillyFramework_PresetCategory".Translate());
            Rect categoryButton = new Rect(inner.x + 116f, y,
                inner.width - 116f, 24f);
            string categoryLabel = library.Categories.FirstOrDefault(item => item.Id == preset.CategoryId)?.Name
                ?? "LillyFramework_Uncategorized".Translate();
            if (Widgets.ButtonText(categoryButton, categoryLabel))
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
            targetSearch = Widgets.TextField(new Rect(inner.x, y, inner.width, 24f), targetSearch);
            y += 28f;

            List<ThingDef> targets = (host.GetTargets() ?? Enumerable.Empty<ThingDef>())
                .Where(def => def != null)
                .Distinct()
                .Where(def => MatchesText(def.label, targetSearch)
                    || MatchesText(def.defName, targetSearch)
                    || MatchesText(def.modContentPack?.Name, targetSearch)
                    || MatchesText(def.modContentPack?.PackageId, targetSearch))
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            Rect targetListRect = new Rect(inner.x, y, inner.width, inner.yMax - y - 32f);
            int modGroups = targets.Select(def => def.modContentPack?.PackageId ?? "Core")
                .Distinct(StringComparer.OrdinalIgnoreCase).Count();
            float targetContentHeight = targets.Count * 25f + modGroups * 21f + 8f;
            Rect targetViewRect = new Rect(0f, 0f, targetListRect.width - 16f,
                Mathf.Max(targetListRect.height, targetContentHeight));
            Widgets.BeginScrollView(targetListRect, ref targetScroll, targetViewRect);
            float rowY = 0f;
            string previousMod = null;
            foreach (ThingDef target in targets)
            {
                string modName = target.modContentPack?.Name ?? "Core";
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
