using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lilly.Framework.Defs;
using RimWorld;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>
    /// Runtime-only original state cache for Modify hosts. Capture once, then Restore before each re-apply.
    /// It intentionally does not touch save data or generated clone ownership.
    /// </summary>
    public static class EquipmentDefSnapshotManager
    {
        private static readonly Dictionary<ThingDef, EquipmentDefSnapshot> Snapshots =
            new Dictionary<ThingDef, EquipmentDefSnapshot>();

        public static void Capture(ThingDef def)
        {
            if (def == null || Snapshots.ContainsKey(def))
                return;
            Snapshots.Add(def, new EquipmentDefSnapshot(def));
        }

        public static bool Restore(ThingDef def)
        {
            if (def == null || !Snapshots.TryGetValue(def, out EquipmentDefSnapshot snapshot))
                return false;
            snapshot.Restore(def);
            return true;
        }

        public static void Forget(ThingDef def)
        {
            if (def != null)
                Snapshots.Remove(def);
        }

        public static void Clear()
        {
            Snapshots.Clear();
        }
    }

    internal sealed class EquipmentDefSnapshot
    {
        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ThingDefVerbsField =
            typeof(ThingDef).GetField("verbs", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly string label;
        private readonly string description;
        private readonly int stackLimit;
        private readonly List<CompProperties> comps;
        private readonly List<Tool> tools;
        private readonly List<VerbProperties> verbs;
        private readonly List<StatModifier> statBases;
        private readonly List<StatModifier> equippedStatOffsets;
        private readonly List<string> tradeTags;
        private readonly List<ThingCategoryDef> thingCategories;
        private readonly List<ThingDefCountClass> costList;
        private readonly CostListForDifficulty costListForDifficulty;
        private readonly int costStuffCount;
        private readonly List<StuffCategoryDef> stuffCategories;
        private readonly string stuffCategorySummary;
        private readonly RecipeMakerProperties recipeMaker;
        private readonly ApparelProperties apparel;
        private readonly List<DefModExtension> modExtensions;

        public EquipmentDefSnapshot(ThingDef def)
        {
            label = def.label;
            description = def.description;
            stackLimit = def.stackLimit;
            comps = def.comps == null ? null : new List<CompProperties>(def.comps);
            tools = CloneTools(def.tools);
            verbs = CloneVerbs(def.Verbs);
            statBases = CloneStats(def.statBases);
            equippedStatOffsets = CloneStats(def.equippedStatOffsets);
            tradeTags = def.tradeTags == null ? null : new List<string>(def.tradeTags);
            thingCategories = def.thingCategories == null ? null : new List<ThingCategoryDef>(def.thingCategories);
            costList = CloneCosts(def.costList);
            costListForDifficulty = CloneDifficultyCosts(def.costListForDifficulty);
            costStuffCount = def.costStuffCount;
            stuffCategories = def.stuffCategories == null ? null : new List<StuffCategoryDef>(def.stuffCategories);
            stuffCategorySummary = def.stuffCategorySummary;
            recipeMaker = CloneRecipeMaker(def.recipeMaker);
            apparel = CloneApparel(def.apparel);
            modExtensions = CloneExtensions(def.modExtensions);
        }

        public void Restore(ThingDef def)
        {
            def.label = label;
            def.description = description;
            def.stackLimit = stackLimit;
            def.comps = comps == null ? null : new List<CompProperties>(comps);
            def.tools = CloneTools(tools);
            ThingDefVerbsField?.SetValue(def, CloneVerbs(verbs));
            def.statBases = CloneStats(statBases);
            def.equippedStatOffsets = CloneStats(equippedStatOffsets);
            def.tradeTags = tradeTags == null ? null : new List<string>(tradeTags);
            def.thingCategories = thingCategories == null ? null : new List<ThingCategoryDef>(thingCategories);
            def.costList = CloneCosts(costList);
            def.costListForDifficulty = CloneDifficultyCosts(costListForDifficulty);
            def.costStuffCount = costStuffCount;
            def.stuffCategories = stuffCategories == null ? null : new List<StuffCategoryDef>(stuffCategories);
            def.stuffCategorySummary = stuffCategorySummary;
            def.recipeMaker = CloneRecipeMaker(recipeMaker);
            def.apparel = CloneApparel(apparel);
            def.modExtensions = CloneExtensions(modExtensions);
            def.ClearCachedData();
            if (def.apparel != null)
                def.apparel.PostLoadSpecial(def);
        }

        private static List<Tool> CloneTools(IEnumerable<Tool> source)
        {
            return source == null ? null : source.Where(item => item != null)
                .Select(item => (Tool)MemberwiseCloneMethod.Invoke(item, null)).ToList();
        }

        private static List<VerbProperties> CloneVerbs(IEnumerable<VerbProperties> source)
        {
            return source == null ? null : source.Where(item => item != null)
                .Select(item => (VerbProperties)MemberwiseCloneMethod.Invoke(item, null)).ToList();
        }

        private static List<StatModifier> CloneStats(IEnumerable<StatModifier> source)
        {
            return source == null ? null : source.Where(item => item != null)
                .Select(item => new StatModifier { stat = item.stat, value = item.value }).ToList();
        }

        private static List<ThingDefCountClass> CloneCosts(IEnumerable<ThingDefCountClass> source)
        {
            return source == null ? null : source.Where(item => item != null)
                .Select(item => new ThingDefCountClass(item.thingDef, item.count)).ToList();
        }

        private static CostListForDifficulty CloneDifficultyCosts(CostListForDifficulty source)
        {
            if (source == null)
                return null;
            var clone = (CostListForDifficulty)MemberwiseCloneMethod.Invoke(source, null);
            clone.costList = CloneCosts(source.costList);
            return clone;
        }

        private static RecipeMakerProperties CloneRecipeMaker(RecipeMakerProperties source)
        {
            if (source == null)
                return null;
            var clone = (RecipeMakerProperties)MemberwiseCloneMethod.Invoke(source, null);
            clone.recipeUsers = source.recipeUsers == null
                ? null : new List<ThingDef>(source.recipeUsers);
            return clone;
        }

        private static ApparelProperties CloneApparel(ApparelProperties source)
        {
            if (source == null)
                return null;
            var clone = (ApparelProperties)MemberwiseCloneMethod.Invoke(source, null);
            clone.tags = source.tags == null ? null : new List<string>(source.tags);
            clone.bodyPartGroups = source.bodyPartGroups == null
                ? null : new List<BodyPartGroupDef>(source.bodyPartGroups);
            clone.layers = source.layers == null ? null : new List<ApparelLayerDef>(source.layers);
            clone.forceEyesVisibleForRotations = source.forceEyesVisibleForRotations == null
                ? null : new List<int>(source.forceEyesVisibleForRotations);
            return clone;
        }

        private static List<DefModExtension> CloneExtensions(IEnumerable<DefModExtension> source)
        {
            if (source == null)
                return null;
            var result = new List<DefModExtension>();
            foreach (DefModExtension extension in source)
            {
                if (extension is EquipmentStatFactorsExtension factors)
                {
                    result.Add(new EquipmentStatFactorsExtension
                    {
                        StatFactors = factors.StatFactors?.Where(item => item != null)
                            .Select(item => new StatModifier { stat = item.stat, value = item.value }).ToList()
                            ?? new List<StatModifier>()
                    });
                }
                else if (extension is EquipmentApparelLayerDrawOrderExtension layerOrder)
                {
                    result.Add(new EquipmentApparelLayerDrawOrderExtension
                    {
                        Overrides = layerOrder.Overrides?.Where(item => item != null)
                            .Select(item => new EquipmentApparelLayerDrawOrderOverride
                            {
                                ApparelLayerDefName = item.ApparelLayerDefName,
                                DrawOrder = item.DrawOrder
                            }).ToList() ?? new List<EquipmentApparelLayerDrawOrderOverride>()
                    });
                }
                else
                {
                    result.Add(extension);
                }
            }
            return result;
        }
    }
}