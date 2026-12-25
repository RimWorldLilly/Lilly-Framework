using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lilly.Framework;
using Lilly.Framework.Settings;
using Lilly.Framework.Defs;
using RimWorld;
using Verse;

namespace Lilly.Framework.Application
{
    public sealed class EquipmentSettingsApplyResult
    {
        public int ChangedSettings;
        public int UpdatedRecipes;
        public readonly List<string> MissingReferences = new List<string>();
        public readonly List<string> Warnings = new List<string>();

        internal void Missing(string type, string defName, string owner)
        {
            string message = type + ": " + defName + " (" + owner + ")";
            if (!MissingReferences.Contains(message))
                MissingReferences.Add(message);
        }
    }

    /// <summary>
    /// Applies common settings to an already registered ThingDef.
    /// It does not clone or register ThingDefs; clone workflows should create their target first.
    /// </summary>
    public static class EquipmentSettingsApplier
    {
        private static readonly FieldInfo ThingDefAllRecipesCache =
            typeof(ThingDef).GetField("allRecipesCached", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecipePremultipliedSmallIngredients =
            typeof(RecipeDef).GetField("premultipliedSmallIngredients", BindingFlags.Instance | BindingFlags.NonPublic);

        public static EquipmentSettingsApplyResult Apply(
            ThingDef def,
            EquipmentSettingsProfile profile,
            ModContentPack content,
            bool synchronizeImpliedRecipes = true,
            EquipmentSettingsFeatures enabledFeatures = EquipmentSettingsFeatures.AllEquipment)
        {
            var result = new EquipmentSettingsApplyResult();
            if (def == null || profile == null)
                return result;

            profile.EnsureDefaults();
            if ((enabledFeatures & EquipmentSettingsFeatures.General) != 0)
                ApplyGeneralSettings(def, profile);
            if ((enabledFeatures & EquipmentSettingsFeatures.Stats) != 0)
                ApplyStats(def, profile, result);
            if ((enabledFeatures & EquipmentSettingsFeatures.ThingCategories) != 0)
                ApplyThingCategories(def, profile, result);
            if ((enabledFeatures & EquipmentSettingsFeatures.TradeTags) != 0)
                ApplyTradeTags(def, profile);
            ApplyCrafting(def, profile, result, enabledFeatures);
            if ((enabledFeatures & (EquipmentSettingsFeatures.ApparelTags
                | EquipmentSettingsFeatures.BodyParts | EquipmentSettingsFeatures.ApparelLayers)) != 0)
                ApplyApparel(def, profile, result, enabledFeatures);
            if ((enabledFeatures & EquipmentSettingsFeatures.ApparelAppearance) != 0)
                ApplyApparelAppearance(def, profile, result);
            if ((enabledFeatures & EquipmentSettingsFeatures.Weapon) != 0)
                ApplyWeapon(def, profile);

            if (synchronizeImpliedRecipes)
                result.UpdatedRecipes = SynchronizeImpliedRecipes(def);

            def.ClearCachedData();
            return result;
        }

        private static void ApplyGeneralSettings(ThingDef def, EquipmentSettingsProfile profile)
        {
            if (profile.OverrideDescription)
                def.description = profile.Description ?? string.Empty;
            if (profile.OverrideStackLimit)
                def.stackLimit = Math.Max(1, profile.StackLimit);
            if (profile.AppendLabelSuffix && !string.IsNullOrEmpty(profile.LabelSuffix))
                def.label = (def.label.NullOrEmpty() ? def.defName : def.label) + profile.LabelSuffix;
        }

        private static void ApplyStats(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result)
        {
            def.statBases ??= new List<StatModifier>();
            def.equippedStatOffsets ??= new List<StatModifier>();

            List<string> missing = GetMissingStats(profile);
            bool clearOriginal = profile.ClearOriginalStats && missing.Count == 0;
            if (profile.ClearOriginalStats && missing.Count > 0)
                result.Warnings.Add("StatDef 참조가 누락되어 원본 스탯 전체 초기화를 보류했습니다: " + string.Join(", ", missing));

            if (clearOriginal)
            {
                def.statBases.Clear();
                def.equippedStatOffsets.Clear();
            }

            ApplyStatList(def.statBases, profile.StatBases, def.defName, result);
            ApplyStatList(def.equippedStatOffsets, profile.StatOffsets, def.defName, result);

            List<StatModifier> factors = new List<StatModifier>();
            EquipmentStatFactorsExtension existing =
                def.GetModExtension<EquipmentStatFactorsExtension>();
            if (!clearOriginal && existing?.StatFactors != null)
                factors.AddRange(CloneStats(existing.StatFactors));

            foreach (EquipmentStatValue setting in profile.StatFactors)
            {
                if (setting == null || setting.Mode == EquipmentStatMode.KeepOriginal
                    || string.IsNullOrWhiteSpace(setting.StatDefName))
                    continue;

                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(setting.StatDefName);
                if (stat == null)
                {
                    result.Missing("StatDef", setting.StatDefName, def.defName);
                    continue;
                }

                factors.RemoveAll(item => item != null && item.stat == stat);
                if (setting.Mode == EquipmentStatMode.SetValue)
                    factors.Add(new StatModifier { stat = stat, value = setting.Value });
            }

            def.modExtensions ??= new List<DefModExtension>();
            def.modExtensions.RemoveAll(extension => extension is EquipmentStatFactorsExtension);
            if (factors.Count > 0)
                def.modExtensions.Add(new EquipmentStatFactorsExtension { StatFactors = factors });
        }

        private static List<string> GetMissingStats(EquipmentSettingsProfile profile)
        {
            return profile.StatBases.Concat(profile.StatFactors).Concat(profile.StatOffsets)
                .Where(entry => entry != null && entry.Mode != EquipmentStatMode.KeepOriginal
                    && !string.IsNullOrWhiteSpace(entry.StatDefName)
                    && DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName) == null)
                .Select(entry => entry.StatDefName)
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        private static void ApplyStatList(
            List<StatModifier> target,
            IEnumerable<EquipmentStatValue> settings,
            string owner,
            EquipmentSettingsApplyResult result)
        {
            foreach (EquipmentStatValue setting in settings ?? Enumerable.Empty<EquipmentStatValue>())
            {
                if (setting == null || setting.Mode == EquipmentStatMode.KeepOriginal
                    || string.IsNullOrWhiteSpace(setting.StatDefName))
                    continue;

                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(setting.StatDefName);
                if (stat == null)
                {
                    result.Missing("StatDef", setting.StatDefName, owner);
                    continue;
                }

                target.RemoveAll(modifier => modifier != null && modifier.stat == stat);
                if (setting.Mode == EquipmentStatMode.SetValue)
                    target.Add(new StatModifier { stat = stat, value = setting.Value });
            }
        }

        private static void ApplyThingCategories(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result)
        {
            ApplyDefList(
                profile.ThingCategoryMode,
                profile.ThingCategoryDefNames,
                def.thingCategories,
                name => DefDatabase<ThingCategoryDef>.GetNamedSilentFail(name),
                value => value.defName,
                "ThingCategoryDef",
                def.defName,
                result,
                resolved => def.thingCategories = resolved);
        }

        private static void ApplyTradeTags(ThingDef def, EquipmentSettingsProfile profile)
        {
            if (profile.TradeTagMode == EquipmentListMode.KeepOriginal)
                return;
            def.tradeTags ??= new List<string>();
            ApplyStringList(def.tradeTags, profile.TradeTags, profile.TradeTagMode);
        }

        private static void ApplyCrafting(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result,
            EquipmentSettingsFeatures enabledFeatures)
        {
            if ((enabledFeatures & EquipmentSettingsFeatures.CraftingMaterials) != 0
                && profile.OverrideCraftingCosts)
            {
                var costs = new List<ThingDefCountClass>();
                foreach (EquipmentCraftingCost entry in profile.CraftingCosts)
                {
                    if (entry == null || entry.Count <= 0 || string.IsNullOrWhiteSpace(entry.ThingDefName))
                        continue;
                    ThingDef material = DefDatabase<ThingDef>.GetNamedSilentFail(entry.ThingDefName);
                    if (material == null)
                    {
                        result.Missing("제작 재료 ThingDef", entry.ThingDefName, def.defName);
                        continue;
                    }
                    costs.Add(new ThingDefCountClass(material, entry.Count));
                }

                bool hasRequestedCosts = profile.CraftingCosts.Count > 0;
                if (!hasRequestedCosts || costs.Count > 0)
                {
                    def.costList = costs;
                    def.costListForDifficulty = null;
                }
                else
                {
                    result.Warnings.Add("유효한 제작 재료가 없어 원본 제작 비용을 유지했습니다: " + def.defName);
                }
            }

            if ((enabledFeatures & EquipmentSettingsFeatures.CraftingOptions) != 0
                && (profile.OverrideRecipeProductCount || profile.OverrideRecipeWorkAmount))
            {
                if (def.recipeMaker == null)
                    result.Warnings.Add("recipeMaker가 없어 제작 수량/작업량을 적용하지 못했습니다: " + def.defName);
                else
                {
                    if (profile.OverrideRecipeProductCount)
                        def.recipeMaker.productCount = Math.Max(1, profile.RecipeProductCount);
                    if (profile.OverrideRecipeWorkAmount)
                        def.recipeMaker.workAmount = Math.Max(1, profile.RecipeWorkAmount);
                }
            }

            if ((enabledFeatures & EquipmentSettingsFeatures.CraftingOptions) != 0
                && profile.OverrideCostStuffCount)
            {
                int count = Math.Max(0, profile.CostStuffCount);
                def.costStuffCount = count;
                if (def.costListForDifficulty != null)
                    def.costListForDifficulty.costStuffCount = count;
            }

            if ((enabledFeatures & EquipmentSettingsFeatures.CraftingOptions) != 0
                && profile.OverrideStuffCategories)
            {
                var categories = new List<StuffCategoryDef>();
                foreach (string defName in profile.StuffCategoryDefNames)
                {
                    StuffCategoryDef category = DefDatabase<StuffCategoryDef>.GetNamedSilentFail(defName);
                    if (category == null)
                        result.Missing("StuffCategoryDef", defName, def.defName);
                    else if (!categories.Contains(category))
                        categories.Add(category);
                }

                if (profile.StuffCategoryDefNames.Count == 0 || categories.Count > 0)
                {
                    def.stuffCategories = categories;
                    def.stuffCategorySummary = null;
                }
                else
                {
                    result.Warnings.Add("유효한 StuffCategoryDef가 없어 원본 목록을 유지했습니다: " + def.defName);
                }
            }

            if ((enabledFeatures & EquipmentSettingsFeatures.CraftingOptions) != 0
                && profile.OverrideCostStuffCount && profile.CostStuffCount == 0)
            {
                def.stuffCategories = new List<StuffCategoryDef>();
                def.stuffCategorySummary = null;
            }

            if ((enabledFeatures & EquipmentSettingsFeatures.RecipeWorktables) != 0)
                ApplyRecipeUsers(def, profile, result);
        }

        private static void ApplyRecipeUsers(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result)
        {
            if (profile.RecipeUserMode == EquipmentRecipeUserMode.KeepOriginal)
                return;
            if (profile.RecipeUserMode == EquipmentRecipeUserMode.None)
            {
                def.recipeMaker = null;
                return;
            }

            List<ThingDef> selected = new List<ThingDef>();
            foreach (string defName in profile.RecipeUserDefNames)
            {
                ThingDef table = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (table == null)
                {
                    result.Missing("제작대 ThingDef", defName, def.defName);
                    continue;
                }
                if (!table.IsWorkTable)
                {
                    result.Warnings.Add("저장된 제작대 Def가 작업대가 아니므로 제외했습니다: " + defName);
                    continue;
                }
                if (!selected.Contains(table))
                    selected.Add(table);
            }

            if (def.recipeMaker == null)
            {
                result.Warnings.Add("recipeMaker가 없어 제작대 연결을 ThingDef에 적용하지 못했습니다: " + def.defName);
                return;
            }

            if (profile.RecipeUserMode == EquipmentRecipeUserMode.Replace)
            {
                if (selected.Count > 0 || profile.RecipeUserDefNames.Count == 0)
                    def.recipeMaker.recipeUsers = selected;
                else
                    result.Warnings.Add("선택한 제작대를 찾지 못해 원본 제작대 목록을 유지했습니다: " + def.defName);
            }
            else
            {
                def.recipeMaker.recipeUsers ??= new List<ThingDef>();
                foreach (ThingDef table in selected)
                    if (!def.recipeMaker.recipeUsers.Contains(table))
                        def.recipeMaker.recipeUsers.Add(table);
            }
        }

        private static void ApplyApparel(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result,
            EquipmentSettingsFeatures enabledFeatures)
        {
            bool useApparelTags = (enabledFeatures & EquipmentSettingsFeatures.ApparelTags) != 0;
            bool useBodyParts = (enabledFeatures & EquipmentSettingsFeatures.BodyParts) != 0;
            bool useApparelLayers = (enabledFeatures & EquipmentSettingsFeatures.ApparelLayers) != 0;

            if (!def.IsApparel || def.apparel == null)
            {
                if ((useApparelTags && profile.ApparelTagMode != EquipmentListMode.KeepOriginal)
                    || (useBodyParts && profile.BodyPartGroupMode != EquipmentListMode.KeepOriginal)
                    || (useApparelLayers && profile.ApparelLayerMode != EquipmentListMode.KeepOriginal))
                    result.Warnings.Add("의류가 아닌 대상에는 어필 전용 설정을 적용하지 않았습니다: " + def.defName);
                return;
            }

            if (useApparelTags && profile.ApparelTagMode != EquipmentListMode.KeepOriginal)
            {
                def.apparel.tags ??= new List<string>();
                ApplyStringList(def.apparel.tags, profile.ApparelTags, profile.ApparelTagMode);
            }

            if (useBodyParts && profile.BodyPartGroupMode != EquipmentListMode.KeepOriginal)
            {
                List<BodyPartGroupDef> original = def.apparel.bodyPartGroups ?? new List<BodyPartGroupDef>();
                ApplyDefList(
                    profile.BodyPartGroupMode,
                    profile.BodyPartGroupDefNames,
                    original,
                    name => DefDatabase<BodyPartGroupDef>.GetNamedSilentFail(name),
                    value => value.defName,
                    "BodyPartGroupDef",
                    def.defName,
                    result,
                    resolved => def.apparel.bodyPartGroups = resolved);
            }

            if (useApparelLayers && profile.ApparelLayerMode != EquipmentListMode.KeepOriginal)
            {
                List<ApparelLayerDef> original = def.apparel.layers ?? new List<ApparelLayerDef>();
                ApplyDefList(
                    profile.ApparelLayerMode,
                    profile.ApparelLayerDefNames,
                    original,
                    name => DefDatabase<ApparelLayerDef>.GetNamedSilentFail(name),
                    value => value.defName,
                    "ApparelLayerDef",
                    def.defName,
                    result,
                    resolved => def.apparel.layers = resolved);
                def.apparel.PostLoadSpecial(def);
            }

            if (useApparelLayers)
                ApplyLayerDrawOrders(def, profile, result);
        }

        private static void ApplyLayerDrawOrders(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result)
        {
            List<EquipmentApparelLayerDrawOrderOverride> entries =
                profile.LayerDrawOrders.Where(item => item != null
                    && !string.IsNullOrWhiteSpace(item.ApparelLayerDefName))
                    .Select(item => new EquipmentApparelLayerDrawOrderOverride
                    {
                        ApparelLayerDefName = item.ApparelLayerDefName,
                        DrawOrder = item.DrawOrder
                    }).ToList();

            foreach (EquipmentApparelLayerDrawOrderOverride item in entries)
            {
                if (DefDatabase<ApparelLayerDef>.GetNamedSilentFail(item.ApparelLayerDefName) == null)
                    result.Missing("ApparelLayerDef(drawOrder)", item.ApparelLayerDefName, def.defName);
            }

            def.modExtensions ??= new List<DefModExtension>();
            def.modExtensions.RemoveAll(extension => extension is EquipmentApparelLayerDrawOrderExtension);
            if (entries.Count > 0)
                def.modExtensions.Add(new EquipmentApparelLayerDrawOrderExtension { Overrides = entries });
        }

        private static void ApplyApparelAppearance(
            ThingDef def,
            EquipmentSettingsProfile profile,
            EquipmentSettingsApplyResult result)
        {
            if (!def.IsApparel || def.apparel == null)
            {
                if (profile.RemoveCompColorable || profile.HideBaseBodyWhenWorn
                    || profile.OverrideUseIngredientsForColor)
                    result.Warnings.Add("의상 외형 설정은 의류 대상에만 적용됩니다: " + def.defName);
                return;
            }

            if (profile.RemoveCompColorable)
            {
                def.comps ??= new List<CompProperties>();
                int removed = def.comps.RemoveAll(comp =>
                    string.Equals(comp?.compClass?.Name, "CompColorable", StringComparison.Ordinal));
                if (removed > 0)
                    result.ChangedSettings += removed;
            }

            if (profile.OverrideUseIngredientsForColor)
            {
                if (def.recipeMaker == null)
                    result.Warnings.Add("recipeMaker가 없어 재료 색상 전달 설정을 적용하지 못했습니다: " + def.defName);
                else
                    def.recipeMaker.useIngredientsForColor = profile.UseIngredientsForColor;
            }

            def.modExtensions ??= new List<DefModExtension>();
            def.modExtensions.RemoveAll(extension => extension is EquipmentApparelAppearanceExtension);
            if (profile.HideBaseBodyWhenWorn)
            {
                def.modExtensions.Add(new EquipmentApparelAppearanceExtension
                {
                    HideBaseBodyWhenWorn = true
                });
            }
        }

        private static void ApplyWeapon(ThingDef def, EquipmentSettingsProfile profile)
        {
            if (!def.IsWeapon)
                return;

            foreach (Tool tool in def.tools ?? Enumerable.Empty<Tool>())
            {
                if (tool == null)
                    continue;
                if (profile.OverrideMeleePower)
                    tool.power = profile.MeleePower;
                if (profile.OverrideMeleeArmorPenetration)
                    tool.armorPenetration = profile.MeleeArmorPenetration;
                if (profile.OverrideMeleeCooldown)
                    tool.cooldownTime = Math.Max(0f, profile.MeleeCooldown);
            }

            foreach (VerbProperties verb in def.Verbs.Where(item => item != null && !item.IsMeleeAttack))
            {
                if (profile.OverrideRangedRange)
                    verb.range = Math.Max(0f, profile.RangedRange);
                if (profile.OverrideBurstShotCount)
                    verb.burstShotCount = Math.Max(1, profile.BurstShotCount);
                if (profile.OverrideRangedWarmup)
                    verb.warmupTime = Math.Max(0f, profile.RangedWarmup);
                if (profile.OverrideRangedCooldown)
                    verb.defaultCooldownTime = Math.Max(0f, profile.RangedCooldown);
            }
        }

        private static void ApplyStringList(List<string> target, IEnumerable<string> requested, EquipmentListMode mode)
        {
            List<string> names = (requested ?? Enumerable.Empty<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            switch (mode)
            {
                case EquipmentListMode.Replace:
                    target.Clear();
                    target.AddRange(names);
                    break;
                case EquipmentListMode.Add:
                    foreach (string name in names)
                        if (!target.Contains(name))
                            target.Add(name);
                    break;
                case EquipmentListMode.Remove:
                    target.RemoveAll(name => names.Contains(name, StringComparer.Ordinal));
                    break;
            }
        }

        private static void ApplyDefList<T>(
            EquipmentListMode mode,
            IEnumerable<string> requestedNames,
            List<T> current,
            Func<string, T> resolver,
            Func<T, string> getName,
            string defType,
            string owner,
            EquipmentSettingsApplyResult result,
            Action<List<T>> assign) where T : class
        {
            if (mode == EquipmentListMode.KeepOriginal)
                return;

            List<string> names = (requestedNames ?? Enumerable.Empty<string>())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal).ToList();
            var resolved = new List<T>();
            foreach (string name in names)
            {
                T item = resolver(name);
                if (item == null)
                {
                    result.Missing(defType, name, owner);
                    continue;
                }
                if (!resolved.Contains(item))
                    resolved.Add(item);
            }

            switch (mode)
            {
                case EquipmentListMode.Replace:
                    if (resolved.Count > 0 || names.Count == 0)
                        assign(resolved);
                    else
                        result.Warnings.Add("유효한 " + defType + "이 없어 원본 목록을 유지했습니다: " + owner);
                    break;
                case EquipmentListMode.Add:
                    current ??= new List<T>();
                    foreach (T item in resolved)
                        if (!current.Contains(item))
                            current.Add(item);
                    assign(current);
                    break;
                case EquipmentListMode.Remove:
                    current ??= new List<T>();
                    current.RemoveAll(item => item != null && names.Contains(getName(item), StringComparer.Ordinal));
                    assign(current);
                    break;
            }
        }

        private static List<StatModifier> CloneStats(IEnumerable<StatModifier> source)
        {
            return (source ?? Enumerable.Empty<StatModifier>())
                .Where(item => item != null)
                .Select(item => new StatModifier { stat = item.stat, value = item.value })
                .ToList();
        }

        public static int SynchronizeImpliedRecipes(ThingDef def)
        {
            if (def == null)
                return 0;

            string baseName = "Make_" + def.defName;
            List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading
                .Where(recipe => recipe != null
                    && (recipe.defName == baseName
                        || recipe.defName.StartsWith(baseName + "Bulk", StringComparison.Ordinal))
                    && recipe.products != null
                    && recipe.products.Any(product => product != null && product.thingDef == def))
                .ToList();

            if (def.recipeMaker == null)
            {
                foreach (RecipeDef recipe in recipes)
                {
                    recipe.recipeUsers = new List<ThingDef>();
                    recipe.ClearCachedData();
                    RecipePremultipliedSmallIngredients?.SetValue(recipe, null);
                }
                return 0;
            }

            int updated = 0;
            foreach (RecipeDef recipe in recipes)
            {
                try
                {
                    int adjustedCount = Math.Max(1, recipe.adjustedCount);
                    recipe.products.Clear();
                    recipe.products.Add(new ThingDefCountClass(
                        def, def.recipeMaker.productCount * adjustedCount));
                    recipe.fixedIngredientFilter = new ThingFilter();
                    recipe.productHasIngredientStuff = false;
                    RecipeDefGenerator.SetIngredients(recipe, def, adjustedCount);
                    recipe.useIngredientsForColor = def.recipeMaker.useIngredientsForColor;
                    recipe.regenerateOnDifficultyChange = def.costListForDifficulty != null;
                    recipe.workAmount = def.recipeMaker.workAmount * adjustedCount;
                    if (adjustedCount != 1 && recipe.workAmount < 0f)
                        recipe.workAmount = recipe.WorkAmountTotal(null) * adjustedCount;
                    recipe.defaultIngredientFilter = def.recipeMaker.defaultIngredientFilter;
                    recipe.ResolveReferences();
                    recipe.recipeUsers = def.recipeMaker.recipeUsers == null
                        ? null : new List<ThingDef>(def.recipeMaker.recipeUsers);
                    recipe.ClearCachedData();
                    RecipePremultipliedSmallIngredients?.SetValue(recipe, null);
                    updated++;
                }
                catch (Exception exception)
                {
                    Log.Error("[Lilly Framework] Implied recipe synchronization failed: "
                        + recipe.defName + "\n" + exception);
                }
            }
            return updated;
        }

        public static void RefreshSharedCaches(IEnumerable<ThingDef> targets)
        {
            List<ThingDef> defs = (targets ?? Enumerable.Empty<ThingDef>())
                .Where(def => def != null).Distinct().ToList();
            if (defs.Count == 0)
                return;

            var affected = new HashSet<ThingCategoryDef>();
            var targetSet = new HashSet<ThingDef>(defs);
            foreach (ThingCategoryDef category in DefDatabase<ThingCategoryDef>.AllDefsListForReading)
            {
                if (category?.childThingDefs == null)
                    continue;
                if (category.childThingDefs.RemoveAll(def => targetSet.Contains(def)) > 0)
                    affected.Add(category);
            }

            foreach (ThingDef def in defs)
            {
                foreach (ThingCategoryDef category in def.thingCategories ?? new List<ThingCategoryDef>())
                {
                    if (category == null)
                        continue;
                    category.childThingDefs ??= new List<ThingDef>();
                    if (!category.childThingDefs.Contains(def))
                        category.childThingDefs.Add(def);
                    for (ThingCategoryDef parent = category; parent != null; parent = parent.parent)
                        affected.Add(parent);
                }
            }

            foreach (ThingCategoryDef category in affected)
                category.ResolveReferences();

            if (ThingDefAllRecipesCache != null)
            {
                foreach (ThingDef worktable in DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(def => def != null && def.IsWorkTable))
                    ThingDefAllRecipesCache.SetValue(worktable, null);
            }

            StorageSettings.ResetStaticData();
            ApparelProperties.ResetStaticData();
            PawnApparelGenerator.Reset();
        }
    }
}