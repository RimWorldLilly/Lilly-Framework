using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Settings
{
    public sealed class EquipmentPresetCategory : IExposable
    {
        public string Id;
        public string Name;

        public EquipmentPresetCategory() { }
        public EquipmentPresetCategory(string name)
        {
            Id = Guid.NewGuid().ToString("N");
            Name = name ?? string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", string.Empty);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (string.IsNullOrWhiteSpace(Id))
                    Id = Guid.NewGuid().ToString("N");
                Name ??= string.Empty;
            }
        }
    }

    public sealed class EquipmentPresetDefinition : IExposable
    {
        public string Id;
        public string Name;
        public string Description = string.Empty;
        public string CategoryId;
        public EquipmentSettingsProfile Profile = new EquipmentSettingsProfile();

        public EquipmentPresetDefinition()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "새 프리셋";
        }

        public EquipmentPresetDefinition(string categoryId, string name, EquipmentSettingsProfile profile = null)
        {
            Id = Guid.NewGuid().ToString("N");
            CategoryId = categoryId;
            Name = string.IsNullOrWhiteSpace(name) ? "새 프리셋" : name;
            Profile = profile ?? new EquipmentSettingsProfile();
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(Name))
                Name = "새 프리셋";
            Description ??= string.Empty;
            Profile ??= new EquipmentSettingsProfile();
            Profile.EnsureDefaults();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "새 프리셋");
            Scribe_Values.Look(ref Description, "description", string.Empty);
            Scribe_Values.Look(ref CategoryId, "categoryId");
            Scribe_Deep.Look(ref Profile, "profile");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    /// <summary>
    /// Maps a stable mod-owned Def identity to a preset. DefName is retained separately
    /// for display and recovery when the source mod is not currently loaded.
    /// </summary>
    public sealed class EquipmentPresetTargetAssignment : IExposable
    {
        public string DefKey;
        public string DefName;
        public string PresetId;

        public EquipmentPresetTargetAssignment() { }
        public EquipmentPresetTargetAssignment(string defKey, string defName, string presetId)
        {
            DefKey = defKey;
            DefName = defName;
            PresetId = presetId;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref DefKey, "defKey");
            Scribe_Values.Look(ref DefName, "defName");
            Scribe_Values.Look(ref PresetId, "presetId");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                DefKey ??= string.Empty;
                DefName ??= string.Empty;
                PresetId ??= string.Empty;
            }
        }
    }

    public sealed class EquipmentNamedListTemplate : IExposable
    {
        public string Id;
        public string Name;
        public string ListType;
        public List<string> Values = new List<string>();
        public List<EquipmentCraftingCost> CraftingCosts = new List<EquipmentCraftingCost>();

        public EquipmentNamedListTemplate()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "새 목록";
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = Guid.NewGuid().ToString("N");
            Name ??= "새 목록";
            ListType ??= string.Empty;
            Values ??= new List<string>();
            CraftingCosts ??= new List<EquipmentCraftingCost>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            Values.RemoveAll(value => string.IsNullOrWhiteSpace(value) || !seen.Add(value));
            CraftingCosts.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.ThingDefName));
            foreach (EquipmentCraftingCost item in CraftingCosts)
                item.Count = Math.Max(1, item.Count);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "새 목록");
            Scribe_Values.Look(ref ListType, "listType", string.Empty);
            Scribe_Collections.Look(ref Values, "values", LookMode.Value);
            Scribe_Collections.Look(ref CraftingCosts, "craftingCosts", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    public sealed class EquipmentCommonStatTemplate : IExposable
    {
        public string Id;
        public string Name;
        public bool ClearOriginalStats;
        public List<EquipmentStatValue> StatBases = new List<EquipmentStatValue>();
        public List<EquipmentStatValue> StatFactors = new List<EquipmentStatValue>();
        public List<EquipmentStatValue> StatOffsets = new List<EquipmentStatValue>();

        public EquipmentCommonStatTemplate()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "새 공통 스탯";
        }

        public void Capture(EquipmentSettingsProfile profile)
        {
            if (profile == null)
                return;
            profile.EnsureDefaults();
            ClearOriginalStats = profile.ClearOriginalStats;
            StatBases = CloneStats(profile.StatBases);
            StatFactors = CloneStats(profile.StatFactors);
            StatOffsets = CloneStats(profile.StatOffsets);
        }

        public void ApplyTo(EquipmentSettingsProfile profile)
        {
            if (profile == null)
                return;
            profile.ClearOriginalStats = ClearOriginalStats;
            profile.StatBases = CloneStats(StatBases);
            profile.StatFactors = CloneStats(StatFactors);
            profile.StatOffsets = CloneStats(StatOffsets);
            profile.EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = Guid.NewGuid().ToString("N");
            Name ??= "새 공통 스탯";
            StatBases ??= new List<EquipmentStatValue>();
            StatFactors ??= new List<EquipmentStatValue>();
            StatOffsets ??= new List<EquipmentStatValue>();
            StatBases.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.StatDefName));
            StatFactors.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.StatDefName));
            StatOffsets.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.StatDefName));
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", "새 공통 스탯");
            Scribe_Values.Look(ref ClearOriginalStats, "clearOriginalStats", false);
            Scribe_Collections.Look(ref StatBases, "statBases", LookMode.Deep);
            Scribe_Collections.Look(ref StatFactors, "statFactors", LookMode.Deep);
            Scribe_Collections.Look(ref StatOffsets, "statOffsets", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        private static List<EquipmentStatValue> CloneStats(IEnumerable<EquipmentStatValue> source)
        {
            return (source ?? Enumerable.Empty<EquipmentStatValue>())
                .Where(item => item != null)
                .Select(item => new EquipmentStatValue
                {
                    StatDefName = item.StatDefName,
                    Mode = item.Mode,
                    Value = item.Value
                }).ToList();
        }
    }

    public sealed class EquipmentSharedTemplateLibrary : IExposable
    {
        public List<EquipmentSettingsTemplate> TabTemplates = new List<EquipmentSettingsTemplate>();
        public List<EquipmentNamedListTemplate> ListTemplates = new List<EquipmentNamedListTemplate>();
        public List<EquipmentCommonStatTemplate> CommonStatTemplates = new List<EquipmentCommonStatTemplate>();

        public void EnsureDefaults()
        {
            TabTemplates ??= new List<EquipmentSettingsTemplate>();
            ListTemplates ??= new List<EquipmentNamedListTemplate>();
            CommonStatTemplates ??= new List<EquipmentCommonStatTemplate>();
            TabTemplates.RemoveAll(item => item == null || item.Snapshot == null
                || string.IsNullOrWhiteSpace(item.TabId) || string.IsNullOrWhiteSpace(item.Name));
            foreach (EquipmentSettingsTemplate item in TabTemplates)
            {
                item.Snapshot ??= new EquipmentSettingsProfile();
                item.Snapshot.Templates = new List<EquipmentSettingsTemplate>();
                item.Snapshot.EnsureDefaults();
            }
            ListTemplates.RemoveAll(item => item == null);
            foreach (EquipmentNamedListTemplate item in ListTemplates)
                item.EnsureDefaults();
            CommonStatTemplates.RemoveAll(item => item == null);
            foreach (EquipmentCommonStatTemplate item in CommonStatTemplates)
                item.EnsureDefaults();
        }

        public void SaveTabTemplate(EquipmentSettingsProfile profile, string tabId, string name)
        {
            if (profile == null || string.IsNullOrWhiteSpace(tabId))
                return;
            string safeName = string.IsNullOrWhiteSpace(name) ? tabId : name.Trim();
            TabTemplates.RemoveAll(item => item.TabId == tabId
                && string.Equals(item.Name, safeName, StringComparison.OrdinalIgnoreCase));
            TabTemplates.Add(new EquipmentSettingsTemplate
            {
                Name = safeName,
                TabId = tabId,
                Snapshot = profile.CreateTabSnapshot(tabId)
            });
        }

        public bool ApplyTabTemplate(EquipmentSettingsProfile profile, string tabId, string templateId)
        {
            EquipmentSettingsTemplate template = TabTemplates.FirstOrDefault(item =>
                item != null && item.Id == templateId && item.TabId == tabId);
            if (profile == null || template?.Snapshot == null)
                return false;
            profile.CopyTabFrom(template.Snapshot, tabId);
            return true;
        }

        public void SaveListTemplate(string listType, string name, IEnumerable<string> values)
        {
            if (string.IsNullOrWhiteSpace(listType))
                return;
            string safeName = string.IsNullOrWhiteSpace(name) ? listType : name.Trim();
            ListTemplates.RemoveAll(item => item.ListType == listType
                && string.Equals(item.Name, safeName, StringComparison.OrdinalIgnoreCase));
            ListTemplates.Add(new EquipmentNamedListTemplate
            {
                Name = safeName,
                ListType = listType,
                Values = (values ?? Enumerable.Empty<string>())
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Distinct(StringComparer.Ordinal).ToList()
            });
        }

        public void SaveCraftingCostTemplate(string name, IEnumerable<EquipmentCraftingCost> costs)
        {
            const string type = "CraftingMaterials";
            string safeName = string.IsNullOrWhiteSpace(name) ? type : name.Trim();
            ListTemplates.RemoveAll(item => item.ListType == type
                && string.Equals(item.Name, safeName, StringComparison.OrdinalIgnoreCase));
            ListTemplates.Add(new EquipmentNamedListTemplate
            {
                Name = safeName,
                ListType = type,
                CraftingCosts = (costs ?? Enumerable.Empty<EquipmentCraftingCost>())
                    .Where(item => item != null && !string.IsNullOrWhiteSpace(item.ThingDefName))
                    .Select(item => new EquipmentCraftingCost(item.ThingDefName, item.Count)).ToList()
            });
        }

        public EquipmentNamedListTemplate FindListTemplate(string listType, string id)
        {
            return ListTemplates.FirstOrDefault(item => item != null
                && item.ListType == listType && item.Id == id);
        }

        public void SaveCommonStats(EquipmentSettingsProfile profile, string name)
        {
            if (profile == null)
                return;
            string safeName = string.IsNullOrWhiteSpace(name) ? "공통 스탯" : name.Trim();
            CommonStatTemplates.RemoveAll(item =>
                string.Equals(item.Name, safeName, StringComparison.OrdinalIgnoreCase));
            var template = new EquipmentCommonStatTemplate { Name = safeName };
            template.Capture(profile);
            CommonStatTemplates.Add(template);
        }

        public bool ApplyCommonStats(EquipmentSettingsProfile profile, string id)
        {
            EquipmentCommonStatTemplate template =
                CommonStatTemplates.FirstOrDefault(item => item != null && item.Id == id);
            if (profile == null || template == null)
                return false;
            template.ApplyTo(profile);
            return true;
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref TabTemplates, "tabTemplates", LookMode.Deep);
            Scribe_Collections.Look(ref ListTemplates, "listTemplates", LookMode.Deep);
            Scribe_Collections.Look(ref CommonStatTemplates, "commonStatTemplates", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }

    /// <summary>
    /// Optional preset system for hosts that need a distinct profile per target Def.
    /// Existing single-profile hosts can continue using EquipmentSettingsHostBase unchanged.
    /// </summary>
    public sealed class EquipmentPresetLibrary : IExposable
    {
        public List<EquipmentPresetCategory> Categories = new List<EquipmentPresetCategory>();
        public List<EquipmentPresetDefinition> Presets = new List<EquipmentPresetDefinition>();
        public List<EquipmentPresetTargetAssignment> TargetAssignments =
            new List<EquipmentPresetTargetAssignment>();
        public string DefaultPresetId;
        public string ActivePresetId;
        public EquipmentSharedTemplateLibrary SharedTemplates = new EquipmentSharedTemplateLibrary();

        public void EnsureDefaults()
        {
            Categories ??= new List<EquipmentPresetCategory>();
            Presets ??= new List<EquipmentPresetDefinition>();
            TargetAssignments ??= new List<EquipmentPresetTargetAssignment>();
            SharedTemplates ??= new EquipmentSharedTemplateLibrary();
            SharedTemplates.EnsureDefaults();

            Categories.RemoveAll(item => item == null);
            foreach (EquipmentPresetCategory category in Categories)
            {
                if (string.IsNullOrWhiteSpace(category.Id))
                    category.Id = Guid.NewGuid().ToString("N");
                category.Name ??= string.Empty;
            }
            if (Categories.Count == 0)
                Categories.Add(new EquipmentPresetCategory("일반"));

            Presets.RemoveAll(item => item == null);
            foreach (EquipmentPresetDefinition preset in Presets)
            {
                preset.EnsureDefaults();
                if (!Categories.Any(category => category.Id == preset.CategoryId))
                    preset.CategoryId = Categories[0].Id;
            }
            if (Presets.Count == 0)
            {
                var preset = new EquipmentPresetDefinition(Categories[0].Id, "기본 설정");
                Presets.Add(preset);
            }

            if (!Presets.Any(item => item.Id == DefaultPresetId))
                DefaultPresetId = Presets[0].Id;
            if (!Presets.Any(item => item.Id == ActivePresetId))
                ActivePresetId = DefaultPresetId;

            TargetAssignments.RemoveAll(item => item == null);
            foreach (EquipmentPresetTargetAssignment assignment in TargetAssignments)
            {
                assignment.DefKey ??= string.Empty;
                assignment.DefName ??= string.Empty;
                assignment.PresetId ??= string.Empty;
            }
            TargetAssignments = TargetAssignments
                .Where(item => !string.IsNullOrWhiteSpace(item.DefKey))
                .GroupBy(item => item.DefKey, StringComparer.Ordinal)
                .Select(group => group.Last())
                .ToList();
        }

        public EquipmentPresetDefinition GetPreset(string id)
        {
            return Presets.FirstOrDefault(item => item != null && item.Id == id);
        }

        public EquipmentPresetDefinition GetActivePreset()
        {
            EnsureDefaults();
            return GetPreset(ActivePresetId) ?? GetPreset(DefaultPresetId);
        }

        public EquipmentPresetDefinition GetDefaultPreset()
        {
            EnsureDefaults();
            return GetPreset(DefaultPresetId);
        }

        public EquipmentPresetDefinition GetPresetForTarget(ThingDef target)
        {
            if (target == null)
                return GetDefaultPreset();
            string key = GetTargetKey(target);
            EquipmentPresetTargetAssignment assignment = TargetAssignments.FirstOrDefault(item =>
                item != null && item.DefKey == key);
            return GetPreset(assignment?.PresetId) ?? GetDefaultPreset();
        }

        public EquipmentSettingsProfile GetProfileForTarget(ThingDef target)
        {
            return GetPresetForTarget(target)?.Profile ?? GetActivePreset()?.Profile;
        }

        public void AssignTarget(ThingDef target, string presetId)
        {
            if (target == null || GetPreset(presetId) == null)
                return;
            string key = GetTargetKey(target);
            TargetAssignments.RemoveAll(item => item != null && item.DefKey == key);
            TargetAssignments.Add(new EquipmentPresetTargetAssignment(key, target.defName, presetId));
        }

        public void UnassignTarget(ThingDef target)
        {
            if (target == null)
                return;
            string key = GetTargetKey(target);
            TargetAssignments.RemoveAll(item => item != null && item.DefKey == key);
        }

        public string GetAssignedPresetId(ThingDef target)
        {
            if (target == null)
                return null;
            string key = GetTargetKey(target);
            return TargetAssignments.FirstOrDefault(item => item != null && item.DefKey == key)?.PresetId;
        }

        public static string GetTargetKey(ThingDef target)
        {
            if (target == null)
                return string.Empty;
            string packageId = target.modContentPack?.PackageId;
            if (string.IsNullOrWhiteSpace(packageId))
                packageId = "Core";
            return packageId.Trim().ToLowerInvariant() + "|" + target.defName;
        }

        public bool DeletePreset(string id)
        {
            if (Presets.Count <= 1)
                return false;
            EquipmentPresetDefinition removed = GetPreset(id);
            if (removed == null)
                return false;
            Presets.Remove(removed);
            TargetAssignments.RemoveAll(item => item != null && item.PresetId == id);
            if (DefaultPresetId == id)
                DefaultPresetId = Presets[0].Id;
            if (ActivePresetId == id)
                ActivePresetId = DefaultPresetId;
            return true;
        }

        public void CopyFrom(EquipmentPresetLibrary source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            Categories = source.Categories ?? new List<EquipmentPresetCategory>();
            Presets = source.Presets ?? new List<EquipmentPresetDefinition>();
            TargetAssignments = source.TargetAssignments ?? new List<EquipmentPresetTargetAssignment>();
            DefaultPresetId = source.DefaultPresetId;
            ActivePresetId = source.ActivePresetId;
            SharedTemplates = source.SharedTemplates ?? new EquipmentSharedTemplateLibrary();
            EnsureDefaults();
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Categories, "categories", LookMode.Deep);
            Scribe_Collections.Look(ref Presets, "presets", LookMode.Deep);
            Scribe_Collections.Look(ref TargetAssignments, "targetAssignments", LookMode.Deep);
            Scribe_Values.Look(ref DefaultPresetId, "defaultPresetId");
            Scribe_Values.Look(ref ActivePresetId, "activePresetId");
            Scribe_Deep.Look(ref SharedTemplates, "sharedTemplates");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }
}
