using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Application;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.Framework.Integration
{
    /// <summary>One source mod and its saved templates for a single common tab.</summary>
    public sealed class EquipmentSettingsTemplateSource
    {
        public string PackageId { get; }
        public string DisplayName { get; }
        public List<EquipmentSettingsTemplate> Templates { get; }

        public EquipmentSettingsTemplateSource(
            string packageId,
            string displayName,
            List<EquipmentSettingsTemplate> templates)
        {
            PackageId = packageId ?? string.Empty;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? PackageId : displayName;
            Templates = templates ?? new List<EquipmentSettingsTemplate>();
        }
    }

    /// <summary>
    /// Provides per-save template storage for the common equipment-settings Save/Load controls.
    /// Legacy ModSettings templates are copied into a save once, the first time it opens this UI.
    /// </summary>
    public static class EquipmentSettingsSaveTemplateStorage
    {
        private const string CollectionName = "EquipmentSettings";
        private const string StorageKey = "SharedTemplates";

        public static bool TryGetForCurrentGame(
            IEquipmentSettingsHost host,
            out EquipmentSharedTemplateLibrary templates)
        {
            templates = null;
            if (host == null || Current.Game == null)
                return false;

            string packageId = host.Content?.PackageId;
            if (string.IsNullOrWhiteSpace(packageId))
                return false;

            if (SaveGameDataStorage.TryLoad(packageId, CollectionName, StorageKey, out templates))
            {
                templates.EnsureDefaults();
                return true;
            }

            templates = ImportLegacyTemplates(host);
            SaveGameDataStorage.Save(packageId, CollectionName, StorageKey, templates);
            return true;
        }

        /// <summary>
        /// Returns templates for the requested tab stored by other mod PackageIds in the current save.
        /// Entries remain discoverable even when their owning mod is currently disabled or missing.
        /// </summary>
        public static List<EquipmentSettingsTemplateSource> GetOtherModTemplates(
            IEquipmentSettingsHost host,
            string tabId)
        {
            var result = new List<EquipmentSettingsTemplateSource>();
            if (host == null || Current.Game == null || string.IsNullOrWhiteSpace(tabId))
                return result;

            string currentPackageId = host.Content?.PackageId;
            List<ModContentPack> runningMods = LoadedModManager.RunningModsListForReading
                ?? new List<ModContentPack>();

            foreach (string packageId in SaveGameDataStorage.GetPackageIds(CollectionName, StorageKey))
            {
                if (string.Equals(packageId, currentPackageId, StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    if (!SaveGameDataStorage.TryLoad(
                        packageId, CollectionName, StorageKey,
                        out EquipmentSharedTemplateLibrary library)
                        || library == null)
                        continue;

                    library.EnsureDefaults();
                    List<EquipmentSettingsTemplate> tabTemplates = library.TabTemplates
                        .Where(item => item != null && item.Snapshot != null
                            && string.Equals(item.TabId, tabId, StringComparison.Ordinal))
                        .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    if (tabTemplates.Count == 0)
                        continue;

                    ModContentPack content = runningMods.FirstOrDefault(mod =>
                        mod != null && string.Equals(
                            mod.PackageId, packageId, StringComparison.OrdinalIgnoreCase));
                    string displayName = content?.Name;
                    if (string.IsNullOrWhiteSpace(displayName))
                        displayName = packageId;

                    result.Add(new EquipmentSettingsTemplateSource(
                        packageId, displayName, tabTemplates));
                }
                catch (Exception ex)
                {
                    Log.Warning("[Lilly Framework] Could not read saved templates for PackageId '"
                        + packageId + "': " + ex.GetType().Name + ": " + ex.Message);
                }
            }

            return result
                .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.PackageId, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static EquipmentSharedTemplateLibrary ImportLegacyTemplates(IEquipmentSettingsHost host)
        {
            var result = new EquipmentSharedTemplateLibrary();
            if (host is IEquipmentSettingsPresetLibraryHost presetHost && presetHost.PresetLibrary != null)
            {
                presetHost.PresetLibrary.EnsureDefaults();
                CopySharedTemplates(result, presetHost.PresetLibrary.SharedTemplates);
            }

            if (host.Profile != null)
            {
                host.Profile.EnsureDefaults();
                CopyTabTemplates(result, host.Profile.Templates);
            }

            result.EnsureDefaults();
            return result;
        }

        private static void CopySharedTemplates(
            EquipmentSharedTemplateLibrary destination,
            EquipmentSharedTemplateLibrary source)
        {
            if (destination == null || source == null)
                return;

            foreach (EquipmentSettingsTemplate item in source.TabTemplates ?? new List<EquipmentSettingsTemplate>())
                CopyTabTemplate(destination, item);

            foreach (EquipmentNamedListTemplate item in source.ListTemplates ?? new List<EquipmentNamedListTemplate>())
            {
                if (item == null)
                    continue;
                if (string.Equals(item.ListType, "CraftingMaterials", StringComparison.Ordinal))
                    destination.SaveCraftingCostTemplate(item.Name, item.CraftingCosts);
                else
                    destination.SaveListTemplate(item.ListType, item.Name, item.Values);
            }

            foreach (EquipmentCommonStatTemplate item in source.CommonStatTemplates ?? new List<EquipmentCommonStatTemplate>())
            {
                if (item == null)
                    continue;
                var snapshot = new EquipmentSettingsProfile();
                item.ApplyTo(snapshot);
                destination.SaveCommonStats(snapshot, item.Name);
            }
        }

        private static void CopyTabTemplates(
            EquipmentSharedTemplateLibrary destination,
            List<EquipmentSettingsTemplate> source)
        {
            if (destination == null || source == null)
                return;
            foreach (EquipmentSettingsTemplate item in source)
                CopyTabTemplate(destination, item);
        }

        private static void CopyTabTemplate(
            EquipmentSharedTemplateLibrary destination,
            EquipmentSettingsTemplate source)
        {
            if (destination == null || source?.Snapshot == null || string.IsNullOrWhiteSpace(source.TabId))
                return;
            destination.SaveTabTemplate(source.Snapshot, source.TabId, source.Name);
        }
    }
}
