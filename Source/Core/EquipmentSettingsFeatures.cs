using System;
using System.Collections.Generic;

namespace Lilly.Framework
{
    [Flags]
    public enum EquipmentSettingsFeatures
    {
        None = 0,
        General = 1 << 0,
        Stats = 1 << 1,
        ThingCategories = 1 << 2,
        TradeTags = 1 << 3,
        CraftingMaterials = 1 << 4,
        CraftingOptions = 1 << 5,
        RecipeWorktables = 1 << 6,
        ApparelTags = 1 << 7,
        BodyParts = 1 << 8,
        ApparelLayers = 1 << 9,
        Weapon = 1 << 10,
        TargetPicker = 1 << 11,
        ApparelAppearance = 1 << 12,

        Apparel = General | Stats | ThingCategories | TradeTags | CraftingMaterials
            | CraftingOptions | RecipeWorktables | ApparelTags | BodyParts | ApparelLayers
            | TargetPicker,
        WeaponEquipment = General | Stats | ThingCategories | TradeTags | CraftingMaterials
            | CraftingOptions | RecipeWorktables | Weapon | TargetPicker,
        AllEquipment = Apparel | Weapon,
        CraftingOnly = CraftingMaterials | CraftingOptions | RecipeWorktables
    }

    public static class EquipmentSettingsFeatureUtility
    {
        private static readonly KeyValuePair<string, EquipmentSettingsFeatures>[] TabFeatures =
        {
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.General, EquipmentSettingsFeatures.General),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.Stats, EquipmentSettingsFeatures.Stats),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.ThingCategories, EquipmentSettingsFeatures.ThingCategories),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.TradeTags, EquipmentSettingsFeatures.TradeTags),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.CraftingMaterials, EquipmentSettingsFeatures.CraftingMaterials),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.CraftingOptions, EquipmentSettingsFeatures.CraftingOptions),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.RecipeWorktables, EquipmentSettingsFeatures.RecipeWorktables),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.ApparelTags, EquipmentSettingsFeatures.ApparelTags),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.BodyParts, EquipmentSettingsFeatures.BodyParts),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.ApparelLayers, EquipmentSettingsFeatures.ApparelLayers),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.ApparelAppearance, EquipmentSettingsFeatures.ApparelAppearance),
            new KeyValuePair<string, EquipmentSettingsFeatures>(EquipmentSettingsTabIds.Weapon, EquipmentSettingsFeatures.Weapon)
        };

        public static EquipmentSettingsFeatures GetFeatureForTab(string tabId)
        {
            if (string.IsNullOrWhiteSpace(tabId))
                return EquipmentSettingsFeatures.None;

            foreach (KeyValuePair<string, EquipmentSettingsFeatures> entry in TabFeatures)
            {
                if (string.Equals(entry.Key, tabId, StringComparison.Ordinal))
                    return entry.Value;
            }

            return EquipmentSettingsFeatures.None;
        }

        public static EquipmentSettingsFeatures GetEnabledFeatures(
            EquipmentSettingsFeatures availableFeatures,
            IEnumerable<string> disabledTabIds)
        {
            var disabled = new HashSet<string>(
                disabledTabIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            EquipmentSettingsFeatures result = EquipmentSettingsFeatures.None;

            foreach (KeyValuePair<string, EquipmentSettingsFeatures> entry in TabFeatures)
            {
                if ((availableFeatures & entry.Value) == entry.Value && !disabled.Contains(entry.Key))
                    result |= entry.Value;
            }

            return result;
        }

        public static int CountEnabledTabs(
            EquipmentSettingsFeatures availableFeatures,
            IEnumerable<string> disabledTabIds)
        {
            var disabled = new HashSet<string>(
                disabledTabIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            int count = 0;
            foreach (KeyValuePair<string, EquipmentSettingsFeatures> entry in TabFeatures)
            {
                if ((availableFeatures & entry.Value) == entry.Value && !disabled.Contains(entry.Key))
                    count++;
            }
            return count;
        }
    }

    public static class EquipmentSettingsTabIds
    {
        public const string TargetPicker = "TargetPicker";
        public const string General = "General";
        public const string Stats = "Stats";
        public const string ThingCategories = "ThingCategories";
        public const string TradeTags = "TradeTags";
        public const string CraftingMaterials = "CraftingMaterials";
        public const string CraftingOptions = "CraftingOptions";
        public const string RecipeWorktables = "RecipeWorktables";
        public const string ApparelTags = "ApparelTags";
        public const string BodyParts = "BodyParts";
        public const string ApparelLayers = "ApparelLayers";
        public const string Weapon = "Weapon";
        public const string ApparelAppearance = "ApparelAppearance";
    }
}