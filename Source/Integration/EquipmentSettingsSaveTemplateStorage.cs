using System;
using System.Collections.Generic;
using Lilly.Framework.Application;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.Framework.Integration
{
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
