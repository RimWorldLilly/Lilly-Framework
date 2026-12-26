using System;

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