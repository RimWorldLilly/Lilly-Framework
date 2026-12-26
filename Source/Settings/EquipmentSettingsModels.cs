using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Settings
{
    public enum EquipmentStatMode
    {
        KeepOriginal,
        SetValue,
        RemoveOriginal
    }

    public enum EquipmentListMode
    {
        KeepOriginal,
        Add,
        Replace,
        Remove
    }

    public enum EquipmentRecipeUserMode
    {
        KeepOriginal,
        Add,
        Replace,
        None
    }

    public sealed class EquipmentStatValue : IExposable
    {
        public string StatDefName;
        public EquipmentStatMode Mode = EquipmentStatMode.KeepOriginal;
        public float Value;

        public EquipmentStatValue() { }
        public EquipmentStatValue(string statDefName) { StatDefName = statDefName; }

        public void ExposeData()
        {
            Scribe_Values.Look(ref StatDefName, "statDefName");
            Scribe_Values.Look(ref Mode, "mode", EquipmentStatMode.KeepOriginal);
            Scribe_Values.Look(ref Value, "value", 0f);
        }

        public void EnsureDefaults() { StatDefName ??= string.Empty; }
    }

    public sealed class EquipmentCraftingCost : IExposable
    {
        public string ThingDefName;
        public int Count = 1;

        public EquipmentCraftingCost() { }
        public EquipmentCraftingCost(string thingDefName, int count)
        {
            ThingDefName = thingDefName;
            Count = Math.Max(1, count);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref ThingDefName, "thingDefName");
            Scribe_Values.Look(ref Count, "count", 1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                Count = Math.Max(1, Count);
        }
    }

    public sealed class EquipmentLayerDrawOrderSetting : IExposable
    {
        public string ApparelLayerDefName;
        public int DrawOrder;

        public EquipmentLayerDrawOrderSetting() { }
        public EquipmentLayerDrawOrderSetting(string defName, int drawOrder)
        {
            ApparelLayerDefName = defName;
            DrawOrder = drawOrder;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref ApparelLayerDefName, "apparelLayerDefName");
            Scribe_Values.Look(ref DrawOrder, "drawOrder", 0);
        }
    }

    public sealed class EquipmentCustomApparelLayer : IExposable
    {
        public string DefName;
        public string Label;
        public int DrawOrder;

        public void ExposeData()
        {
            Scribe_Values.Look(ref DefName, "defName", string.Empty);
            Scribe_Values.Look(ref Label, "label", string.Empty);
            Scribe_Values.Look(ref DrawOrder, "drawOrder", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                DefName ??= string.Empty;
                Label ??= DefName;
            }
        }
    }

    public sealed class EquipmentSettingsTemplate : IExposable
    {
        public string Id;
        public string Name;
        public string TabId;
        public EquipmentSettingsProfile Snapshot;

        public EquipmentSettingsTemplate()
        {
            Id = Guid.NewGuid().ToString("N");
            Snapshot = new EquipmentSettingsProfile();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", string.Empty);
            Scribe_Values.Look(ref TabId, "tabId", string.Empty);
            Scribe_Deep.Look(ref Snapshot, "snapshot");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (string.IsNullOrWhiteSpace(Id))
                    Id = Guid.NewGuid().ToString("N");
                Name ??= string.Empty;
                TabId ??= string.Empty;
                Snapshot ??= new EquipmentSettingsProfile();
                Snapshot.Templates = new List<EquipmentSettingsTemplate>();
                Snapshot.EnsureDefaults();
            }
        }
    }

    /// <summary>
    /// Serializable shared settings. Hosts may store one profile globally or one profile per preset.
    /// Definition references are stored by defName so missing mods do not erase user selections.
    /// </summary>
    public sealed class EquipmentSettingsProfile : IExposable
    {
        public string Name = "새 설정";
        public List<string> DisabledTabIds = new List<string>();
        public bool OverrideDescription;
        public string Description = string.Empty;
        public bool OverrideStackLimit;
        public int StackLimit = 1;
        public bool AppendLabelSuffix;
        public string LabelSuffix = string.Empty;

        public bool ClearOriginalStats;
        public string ComparisonDefName;
        public string ComparisonDefPackageId;
        public List<EquipmentStatValue> StatBases = new List<EquipmentStatValue>();
        public List<EquipmentStatValue> StatFactors = new List<EquipmentStatValue>();
        public List<EquipmentStatValue> StatOffsets = new List<EquipmentStatValue>();

        public EquipmentListMode ThingCategoryMode = EquipmentListMode.KeepOriginal;
        public List<string> ThingCategoryDefNames = new List<string>();
        public EquipmentListMode TradeTagMode = EquipmentListMode.KeepOriginal;
        public List<string> TradeTags = new List<string>();

        public bool OverrideCraftingCosts;
        public List<EquipmentCraftingCost> CraftingCosts = new List<EquipmentCraftingCost>();
        public bool OverrideRecipeProductCount;
        public int RecipeProductCount = 1;
        public bool OverrideRecipeWorkAmount;
        public int RecipeWorkAmount = 1000;
        public bool OverrideCostStuffCount;
        public int CostStuffCount = 75;
        public bool OverrideStuffCategories;
        public List<string> StuffCategoryDefNames = new List<string>();

        public EquipmentRecipeUserMode RecipeUserMode = EquipmentRecipeUserMode.KeepOriginal;
        public List<string> RecipeUserDefNames = new List<string>();

        public EquipmentListMode ApparelTagMode = EquipmentListMode.KeepOriginal;
        public List<string> ApparelTags = new List<string>();
        public EquipmentListMode BodyPartGroupMode = EquipmentListMode.KeepOriginal;
        public List<string> BodyPartGroupDefNames = new List<string>();
        public EquipmentListMode ApparelLayerMode = EquipmentListMode.KeepOriginal;
        public List<string> ApparelLayerDefNames = new List<string>();
        public List<EquipmentLayerDrawOrderSetting> LayerDrawOrders = new List<EquipmentLayerDrawOrderSetting>();
        public List<EquipmentCustomApparelLayer> CustomApparelLayers = new List<EquipmentCustomApparelLayer>();

        public bool RemoveCompColorable;
        public bool HideBaseBodyWhenWorn;
        public bool OverrideUseIngredientsForColor;
        public bool UseIngredientsForColor;

        public bool OverrideMeleePower;
        public float MeleePower = 1f;
        public bool OverrideMeleeArmorPenetration;
        public float MeleeArmorPenetration = -1f;
        public bool OverrideMeleeCooldown;
        public float MeleeCooldown = 1f;
        public bool OverrideRangedRange;
        public float RangedRange = 30f;
        public bool OverrideBurstShotCount;
        public int BurstShotCount = 1;
        public bool OverrideRangedWarmup;
        public float RangedWarmup = 1f;
        public bool OverrideRangedCooldown;
        public float RangedCooldown = 1f;

        // Template snapshots never contain nested templates.
        public List<EquipmentSettingsTemplate> Templates = new List<EquipmentSettingsTemplate>();

        public void EnsureDefaults()
        {
            Name ??= "새 설정";
            DisabledTabIds ??= new List<string>();
            RemoveDuplicates(DisabledTabIds);
            Description ??= string.Empty;
            LabelSuffix ??= string.Empty;
            ComparisonDefName ??= string.Empty;
            ComparisonDefPackageId ??= string.Empty;
            StatBases ??= new List<EquipmentStatValue>();
            StatFactors ??= new List<EquipmentStatValue>();
            StatOffsets ??= new List<EquipmentStatValue>();
            ThingCategoryDefNames ??= new List<string>();
            TradeTags ??= new List<string>();
            CraftingCosts ??= new List<EquipmentCraftingCost>();
            StuffCategoryDefNames ??= new List<string>();
            RecipeUserDefNames ??= new List<string>();
            ApparelTags ??= new List<string>();
            BodyPartGroupDefNames ??= new List<string>();
            ApparelLayerDefNames ??= new List<string>();
            LayerDrawOrders ??= new List<EquipmentLayerDrawOrderSetting>();
            CustomApparelLayers ??= new List<EquipmentCustomApparelLayer>();
            Templates ??= new List<EquipmentSettingsTemplate>();

            StatBases.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.StatDefName));
            StatFactors.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.StatDefName));
            StatOffsets.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.StatDefName));
            foreach (EquipmentStatValue item in StatBases.Concat(StatFactors).Concat(StatOffsets))
                item.EnsureDefaults();

            CraftingCosts.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.ThingDefName));
            foreach (EquipmentCraftingCost item in CraftingCosts)
                item.Count = Math.Max(1, item.Count);

            RemoveDuplicates(ThingCategoryDefNames);
            RemoveDuplicates(TradeTags);
            RemoveDuplicates(StuffCategoryDefNames);
            RemoveDuplicates(RecipeUserDefNames);
            RemoveDuplicates(ApparelTags);
            RemoveDuplicates(BodyPartGroupDefNames);
            RemoveDuplicates(ApparelLayerDefNames);

            LayerDrawOrders.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.ApparelLayerDefName));
            CustomApparelLayers.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.DefName));
            CustomApparelLayers = CustomApparelLayers
                .GroupBy(item => item.DefName, StringComparer.Ordinal)
                .Select(group => group.First()).ToList();

            Templates.RemoveAll(item => item == null || item.Snapshot == null
                || string.IsNullOrWhiteSpace(item.TabId) || string.IsNullOrWhiteSpace(item.Name));
            foreach (EquipmentSettingsTemplate template in Templates)
            {
                template.Snapshot ??= new EquipmentSettingsProfile();
                template.Snapshot.Templates = new List<EquipmentSettingsTemplate>();
                template.Snapshot.EnsureDefaults();
            }

            StackLimit = Math.Max(1, StackLimit);
            RecipeProductCount = Math.Max(1, RecipeProductCount);
            RecipeWorkAmount = Math.Max(1, RecipeWorkAmount);
            CostStuffCount = Math.Max(0, CostStuffCount);
            BurstShotCount = Math.Max(1, BurstShotCount);
        }

        private static void RemoveDuplicates(List<string> values)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            values.RemoveAll(value => string.IsNullOrWhiteSpace(value) || !seen.Add(value.Trim()));
            for (int i = 0; i < values.Count; i++)
                values[i] = values[i].Trim();
        }

        public bool IsTabEnabled(string tabId)
        {
            return EquipmentSettingsFeatureUtility.GetFeatureForTab(tabId) != EquipmentSettingsFeatures.None
                && !DisabledTabIds.Contains(tabId);
        }

        public void SetTabEnabled(string tabId, bool enabled)
        {
            if (EquipmentSettingsFeatureUtility.GetFeatureForTab(tabId) == EquipmentSettingsFeatures.None)
                return;

            DisabledTabIds ??= new List<string>();
            if (enabled)
                DisabledTabIds.RemoveAll(item => string.Equals(item, tabId, StringComparison.Ordinal));
            else if (!DisabledTabIds.Contains(tabId))
                DisabledTabIds.Add(tabId);
        }

        public EquipmentSettingsFeatures GetEnabledFeatures(EquipmentSettingsFeatures availableFeatures)
        {
            return EquipmentSettingsFeatureUtility.GetEnabledFeatures(
                availableFeatures, DisabledTabIds);
        }

        public EquipmentSettingsProfile CreateTabSnapshot(string tabId)
        {
            var snapshot = new EquipmentSettingsProfile();
            snapshot.CopyTabFrom(this, tabId);
            snapshot.Templates.Clear();
            return snapshot;
        }

        public void CopyTabFrom(EquipmentSettingsProfile source, string tabId)
        {
            if (source == null || string.IsNullOrWhiteSpace(tabId))
                return;

            switch (tabId)
            {
                case "General":
                    Name = source.Name;
                    OverrideDescription = source.OverrideDescription;
                    Description = source.Description;
                    OverrideStackLimit = source.OverrideStackLimit;
                    StackLimit = source.StackLimit;
                    AppendLabelSuffix = source.AppendLabelSuffix;
                    LabelSuffix = source.LabelSuffix;
                    break;
                case "Stats":
                    ClearOriginalStats = source.ClearOriginalStats;
                    ComparisonDefName = source.ComparisonDefName;
                    ComparisonDefPackageId = source.ComparisonDefPackageId;
                    StatBases = CloneStats(source.StatBases);
                    StatFactors = CloneStats(source.StatFactors);
                    StatOffsets = CloneStats(source.StatOffsets);
                    break;
                case "ThingCategories":
                    ThingCategoryMode = source.ThingCategoryMode;
                    ThingCategoryDefNames = CloneStrings(source.ThingCategoryDefNames);
                    break;
                case "TradeTags":
                    TradeTagMode = source.TradeTagMode;
                    TradeTags = CloneStrings(source.TradeTags);
                    break;
                case "CraftingMaterials":
                    OverrideCraftingCosts = source.OverrideCraftingCosts;
                    CraftingCosts = (source.CraftingCosts ?? new List<EquipmentCraftingCost>())
                        .Where(item => item != null)
                        .Select(item => new EquipmentCraftingCost(item.ThingDefName, item.Count)).ToList();
                    break;
                case "CraftingOptions":
                    OverrideRecipeProductCount = source.OverrideRecipeProductCount;
                    RecipeProductCount = source.RecipeProductCount;
                    OverrideRecipeWorkAmount = source.OverrideRecipeWorkAmount;
                    RecipeWorkAmount = source.RecipeWorkAmount;
                    OverrideCostStuffCount = source.OverrideCostStuffCount;
                    CostStuffCount = source.CostStuffCount;
                    OverrideStuffCategories = source.OverrideStuffCategories;
                    StuffCategoryDefNames = CloneStrings(source.StuffCategoryDefNames);
                    break;
                case "RecipeWorktables":
                    RecipeUserMode = source.RecipeUserMode;
                    RecipeUserDefNames = CloneStrings(source.RecipeUserDefNames);
                    break;
                case "ApparelTags":
                    ApparelTagMode = source.ApparelTagMode;
                    ApparelTags = CloneStrings(source.ApparelTags);
                    break;
                case "BodyParts":
                    BodyPartGroupMode = source.BodyPartGroupMode;
                    BodyPartGroupDefNames = CloneStrings(source.BodyPartGroupDefNames);
                    break;
                case "ApparelLayers":
                    ApparelLayerMode = source.ApparelLayerMode;
                    ApparelLayerDefNames = CloneStrings(source.ApparelLayerDefNames);
                    LayerDrawOrders = (source.LayerDrawOrders ?? new List<EquipmentLayerDrawOrderSetting>())
                        .Where(item => item != null)
                        .Select(item => new EquipmentLayerDrawOrderSetting(item.ApparelLayerDefName, item.DrawOrder)).ToList();
                    CustomApparelLayers = (source.CustomApparelLayers ?? new List<EquipmentCustomApparelLayer>())
                        .Where(item => item != null)
                        .Select(item => new EquipmentCustomApparelLayer
                        {
                            DefName = item.DefName, Label = item.Label, DrawOrder = item.DrawOrder
                        }).ToList();
                    break;
                case "ApparelAppearance":
                    RemoveCompColorable = source.RemoveCompColorable;
                    HideBaseBodyWhenWorn = source.HideBaseBodyWhenWorn;
                    OverrideUseIngredientsForColor = source.OverrideUseIngredientsForColor;
                    UseIngredientsForColor = source.UseIngredientsForColor;
                    break;
                case "Weapon":
                    OverrideMeleePower = source.OverrideMeleePower;
                    MeleePower = source.MeleePower;
                    OverrideMeleeArmorPenetration = source.OverrideMeleeArmorPenetration;
                    MeleeArmorPenetration = source.MeleeArmorPenetration;
                    OverrideMeleeCooldown = source.OverrideMeleeCooldown;
                    MeleeCooldown = source.MeleeCooldown;
                    OverrideRangedRange = source.OverrideRangedRange;
                    RangedRange = source.RangedRange;
                    OverrideBurstShotCount = source.OverrideBurstShotCount;
                    BurstShotCount = source.BurstShotCount;
                    OverrideRangedWarmup = source.OverrideRangedWarmup;
                    RangedWarmup = source.RangedWarmup;
                    OverrideRangedCooldown = source.OverrideRangedCooldown;
                    RangedCooldown = source.RangedCooldown;
                    break;
            }
            EnsureDefaults();
        }

        private static List<string> CloneStrings(List<string> source)
        {
            return source == null ? new List<string>() : new List<string>(source);
        }

        private static List<EquipmentStatValue> CloneStats(List<EquipmentStatValue> source)
        {
            return source == null ? new List<EquipmentStatValue>() : source.Select(item => new EquipmentStatValue
            {
                StatDefName = item.StatDefName,
                Mode = item.Mode,
                Value = item.Value
            }).ToList();
        }

        public void CopyAllFrom(EquipmentSettingsProfile source)
        {
            if (source == null)
                return;
            string[] tabIds =
            {
                "General", "Stats", "ThingCategories", "TradeTags", "CraftingMaterials",
                "CraftingOptions", "RecipeWorktables", "ApparelTags", "BodyParts",
                "ApparelLayers", "ApparelAppearance", "Weapon"
            };
            foreach (string tabId in tabIds)
                CopyTabFrom(source, tabId);
            DisabledTabIds = CloneStrings(source.DisabledTabIds);
            Templates = new List<EquipmentSettingsTemplate>();
            EnsureDefaults();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Name, "name", "새 설정");
            Scribe_Collections.Look(ref DisabledTabIds, "disabledTabIds", LookMode.Value);
            Scribe_Values.Look(ref OverrideDescription, "overrideDescription", false);
            Scribe_Values.Look(ref Description, "description", string.Empty);
            Scribe_Values.Look(ref OverrideStackLimit, "overrideStackLimit", false);
            Scribe_Values.Look(ref StackLimit, "stackLimit", 1);
            Scribe_Values.Look(ref AppendLabelSuffix, "appendLabelSuffix", false);
            Scribe_Values.Look(ref LabelSuffix, "labelSuffix", string.Empty);

            Scribe_Values.Look(ref ClearOriginalStats, "clearOriginalStats", false);
            Scribe_Values.Look(ref ComparisonDefName, "comparisonDefName", string.Empty);
            Scribe_Values.Look(ref ComparisonDefPackageId, "comparisonDefPackageId", string.Empty);
            Scribe_Collections.Look(ref StatBases, "statBases", LookMode.Deep);
            Scribe_Collections.Look(ref StatFactors, "statFactors", LookMode.Deep);
            Scribe_Collections.Look(ref StatOffsets, "statOffsets", LookMode.Deep);

            Scribe_Values.Look(ref ThingCategoryMode, "thingCategoryMode", EquipmentListMode.KeepOriginal);
            Scribe_Collections.Look(ref ThingCategoryDefNames, "thingCategoryDefNames", LookMode.Value);
            Scribe_Values.Look(ref TradeTagMode, "tradeTagMode", EquipmentListMode.KeepOriginal);
            Scribe_Collections.Look(ref TradeTags, "tradeTags", LookMode.Value);

            Scribe_Values.Look(ref OverrideCraftingCosts, "overrideCraftingCosts", false);
            Scribe_Collections.Look(ref CraftingCosts, "craftingCosts", LookMode.Deep);
            Scribe_Values.Look(ref OverrideRecipeProductCount, "overrideRecipeProductCount", false);
            Scribe_Values.Look(ref RecipeProductCount, "recipeProductCount", 1);
            Scribe_Values.Look(ref OverrideRecipeWorkAmount, "overrideRecipeWorkAmount", false);
            Scribe_Values.Look(ref RecipeWorkAmount, "recipeWorkAmount", 1000);
            Scribe_Values.Look(ref OverrideCostStuffCount, "overrideCostStuffCount", false);
            Scribe_Values.Look(ref CostStuffCount, "costStuffCount", 75);
            Scribe_Values.Look(ref OverrideStuffCategories, "overrideStuffCategories", false);
            Scribe_Collections.Look(ref StuffCategoryDefNames, "stuffCategoryDefNames", LookMode.Value);

            Scribe_Values.Look(ref RecipeUserMode, "recipeUserMode", EquipmentRecipeUserMode.KeepOriginal);
            Scribe_Collections.Look(ref RecipeUserDefNames, "recipeUserDefNames", LookMode.Value);

            Scribe_Values.Look(ref ApparelTagMode, "apparelTagMode", EquipmentListMode.KeepOriginal);
            Scribe_Collections.Look(ref ApparelTags, "apparelTags", LookMode.Value);
            Scribe_Values.Look(ref BodyPartGroupMode, "bodyPartGroupMode", EquipmentListMode.KeepOriginal);
            Scribe_Collections.Look(ref BodyPartGroupDefNames, "bodyPartGroupDefNames", LookMode.Value);
            Scribe_Values.Look(ref ApparelLayerMode, "apparelLayerMode", EquipmentListMode.KeepOriginal);
            Scribe_Collections.Look(ref ApparelLayerDefNames, "apparelLayerDefNames", LookMode.Value);
            Scribe_Collections.Look(ref LayerDrawOrders, "layerDrawOrders", LookMode.Deep);
            Scribe_Collections.Look(ref CustomApparelLayers, "customApparelLayers", LookMode.Deep);

            Scribe_Values.Look(ref RemoveCompColorable, "removeCompColorable", false);
            Scribe_Values.Look(ref HideBaseBodyWhenWorn, "hideBaseBodyWhenWorn", false);
            Scribe_Values.Look(ref OverrideUseIngredientsForColor, "overrideUseIngredientsForColor", false);
            Scribe_Values.Look(ref UseIngredientsForColor, "useIngredientsForColor", false);

            Scribe_Values.Look(ref OverrideMeleePower, "overrideMeleePower", false);
            Scribe_Values.Look(ref MeleePower, "meleePower", 1f);
            Scribe_Values.Look(ref OverrideMeleeArmorPenetration, "overrideMeleeArmorPenetration", false);
            Scribe_Values.Look(ref MeleeArmorPenetration, "meleeArmorPenetration", -1f);
            Scribe_Values.Look(ref OverrideMeleeCooldown, "overrideMeleeCooldown", false);
            Scribe_Values.Look(ref MeleeCooldown, "meleeCooldown", 1f);
            Scribe_Values.Look(ref OverrideRangedRange, "overrideRangedRange", false);
            Scribe_Values.Look(ref RangedRange, "rangedRange", 30f);
            Scribe_Values.Look(ref OverrideBurstShotCount, "overrideBurstShotCount", false);
            Scribe_Values.Look(ref BurstShotCount, "burstShotCount", 1);
            Scribe_Values.Look(ref OverrideRangedWarmup, "overrideRangedWarmup", false);
            Scribe_Values.Look(ref RangedWarmup, "rangedWarmup", 1f);
            Scribe_Values.Look(ref OverrideRangedCooldown, "overrideRangedCooldown", false);
            Scribe_Values.Look(ref RangedCooldown, "rangedCooldown", 1f);

            Scribe_Collections.Look(ref Templates, "templates", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }
    }
}