using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lilly.Framework.Defs;
using Lilly.Framework.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.Application
{
    public sealed class EquipmentDefCloneResult
    {
        public ThingDef Clone;
        public EquipmentSettingsApplyResult ApplyResult;
        public bool Created;
    }

    /// <summary>
    /// Opt-in ThingDef cloning support for Clone-style hosts.
    /// It creates a new generated ThingDef and applies shared equipment settings.
    /// Explicit standalone RecipeDef cloning remains a host policy via the callback.
    /// </summary>
    public static class EquipmentDefCloneService
    {
        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ThingDefVerbsField =
            typeof(ThingDef).GetField("verbs", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo GraphicDataCachedGraphic =
            typeof(GraphicData).GetField("cachedGraphic", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ThingDefAllRecipesCache =
            typeof(ThingDef).GetField("allRecipesCached", BindingFlags.Instance | BindingFlags.NonPublic);
        private const BindingFlags PublicInstanceDeclaredOnly =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        private static readonly HashSet<string> PreservedDefIdentityFields =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "defName", "shortHash", "index", "modContentPack",
                "fileName", "defNameHash", "debugRandomId"
            };

        public static EquipmentDefCloneResult CreateAndApply(
            ThingDef source,
            string cloneDefName,
            string cloneLabel,
            ModContentPack owner,
            EquipmentSettingsProfile profile,
            EquipmentSettingsFeatures enabledFeatures,
            bool synchronizeImpliedRecipes = true,
            Action<ThingDef, ThingDef> explicitRecipeHandler = null,
            bool updateExisting = false)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));
            if (source.modContentPack == owner)
                throw new InvalidOperationException("A host cannot use the clone service to clone its own generated Def.");
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            if (!IsValidDefName(cloneDefName))
                throw new ArgumentException("Clone DefName must start with an ASCII letter and contain only ASCII letters, digits, or underscores.", nameof(cloneDefName));

            ThingDef existing = DefDatabase<ThingDef>.GetNamedSilentFail(cloneDefName);
            if (existing != null && (!updateExisting || !existing.generated
                || existing.modContentPack != owner))
                throw new InvalidOperationException(
                    "A ThingDef with the requested clone DefName already exists and is not an updateable clone owned by this host: "
                    + cloneDefName);

            ThingDef clone = CloneThingDef(source);
            clone.defName = cloneDefName;
            clone.label = string.IsNullOrWhiteSpace(cloneLabel)
                ? (source.label.NullOrEmpty() ? source.defName : source.label)
                : cloneLabel;
            clone.modContentPack = owner;
            clone.generated = true;
            clone.shortHash = existing?.shortHash ?? CreateUniqueShortHash(cloneDefName);
            clone.index = existing?.index ?? ushort.MaxValue;
            clone.ClearCachedData();
            clone.ResolveDefNameHash();

            if (existing == null)
            {
                DefDatabase<ThingDef>.Add(clone);
                clone.ResolveReferences();
                clone.PostSetIndices();
                DefDatabase<ThingDef>.InitializeShortHashDictionary();
            }

            if ((enabledFeatures & EquipmentSettingsFeatures.ApparelLayers) != 0)
                EquipmentApparelLayerManager.RegisterAll(profile.CustomApparelLayers, owner);

            EquipmentSettingsApplyResult applyResult = EquipmentSettingsApplier.Apply(
                clone, profile, owner, synchronizeImpliedRecipes && existing == null, enabledFeatures);

            bool created = existing == null;
            if (existing != null)
            {
                CopyPublicDefFields(clone, existing);
                ThingDefVerbsField?.SetValue(existing, CloneVerbs(clone.Verbs));
                existing.ClearCachedData();
                existing.ResolveReferences();
                existing.PostSetIndices();
                ThingDefAllRecipesCache?.SetValue(existing, null);
                clone = existing;
                if (synchronizeImpliedRecipes)
                    applyResult.UpdatedRecipes += EquipmentSettingsApplier.SynchronizeImpliedRecipes(existing);
            }

            try
            {
                explicitRecipeHandler?.Invoke(source, clone);
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] Explicit recipe clone callback failed for "
                    + source.defName + " -> " + clone.defName + ": " + exception);
            }

            EquipmentSettingsApplier.RefreshSharedCaches(new[] { clone });
            ApparelProperties.ResetStaticData();
            PawnApparelGenerator.Reset();

            return new EquipmentDefCloneResult
            {
                Clone = clone,
                ApplyResult = applyResult,
                Created = created
            };
        }

        private static ThingDef CloneThingDef(ThingDef source)
        {
            ThingDef clone = (ThingDef)MemberwiseCloneMethod.Invoke(source, null);
            clone.graphicData = CloneGraphicData(source.graphicData);
            clone.graphic = source.graphic;
            clone.uiIcon = source.uiIcon;
            clone.uiIconMaterial = source.uiIconMaterial;
            clone.statBases = CloneStats(source.statBases);
            clone.equippedStatOffsets = CloneStats(source.equippedStatOffsets);
            clone.tradeTags = CloneStrings(source.tradeTags);
            clone.thingCategories = source.thingCategories == null
                ? null : new List<ThingCategoryDef>(source.thingCategories);
            clone.costList = CloneCosts(source.costList);
            clone.costListForDifficulty = CloneDifficultyCosts(source.costListForDifficulty);
            clone.stuffCategories = source.stuffCategories == null
                ? null : new List<StuffCategoryDef>(source.stuffCategories);
            clone.modExtensions = CloneExtensions(source.modExtensions);
            clone.comps = source.comps == null
                ? null : new List<CompProperties>(source.comps);
            clone.recipeMaker = CloneRecipeMaker(source.recipeMaker);
            clone.tools = CloneTools(source.tools);

            ThingDefVerbsField?.SetValue(clone, CloneVerbs(source.Verbs));

            if (source.apparel != null)
            {
                ApparelProperties apparel = (ApparelProperties)MemberwiseCloneMethod.Invoke(source.apparel, null);
                apparel.tags = CloneStrings(source.apparel.tags);
                apparel.bodyPartGroups = source.apparel.bodyPartGroups == null
                    ? null : new List<BodyPartGroupDef>(source.apparel.bodyPartGroups);
                apparel.layers = source.apparel.layers == null
                    ? null : new List<ApparelLayerDef>(source.apparel.layers);
                apparel.forceEyesVisibleForRotations = source.apparel.forceEyesVisibleForRotations == null
                    ? null : new List<int>(source.apparel.forceEyesVisibleForRotations);
                clone.apparel = apparel;
            }

            return clone;
        }

        private static GraphicData CloneGraphicData(GraphicData source, Dictionary<GraphicData, GraphicData> cache = null)
        {
            if (source == null)
                return null;
            cache ??= new Dictionary<GraphicData, GraphicData>();
            if (cache.TryGetValue(source, out GraphicData existing))
                return existing;

            GraphicData clone = (GraphicData)MemberwiseCloneMethod.Invoke(source, null);
            cache[source] = clone;
            clone.shaderParameters = CloneMemberwiseList(source.shaderParameters);
            clone.attachPoints = CloneMemberwiseList(source.attachPoints);
            clone.attachments = source.attachments == null
                ? null
                : source.attachments.Select(item => CloneGraphicData(item, cache)).ToList();
            clone.shadowData = source.shadowData == null
                ? null
                : (ShadowData)MemberwiseCloneMethod.Invoke(source.shadowData, null);

            if (source.damageData != null)
            {
                clone.damageData = (DamageGraphicData)MemberwiseCloneMethod.Invoke(source.damageData, null);
                clone.damageData.scratches = CloneStrings(source.damageData.scratches);
                clone.damageData.scratchMats = source.damageData.scratchMats == null
                    ? null : new List<Material>(source.damageData.scratchMats);
            }

            clone.asymmetricLink = source.asymmetricLink == null
                ? null
                : (AsymmetricLinkData)MemberwiseCloneMethod.Invoke(source.asymmetricLink, null);

            GraphicDataCachedGraphic?.SetValue(clone, source.Graphic);
            return clone;
        }

        private static List<T> CloneMemberwiseList<T>(IEnumerable<T> source) where T : class
        {
            if (source == null)
                return null;
            return source.Select(item => item == null
                ? null : (T)MemberwiseCloneMethod.Invoke(item, null)).ToList();
        }

        private static RecipeMakerProperties CloneRecipeMaker(RecipeMakerProperties source)
        {
            if (source == null)
                return null;
            RecipeMakerProperties clone =
                (RecipeMakerProperties)MemberwiseCloneMethod.Invoke(source, null);
            clone.recipeUsers = source.recipeUsers == null
                ? null : new List<ThingDef>(source.recipeUsers);
            if (source.defaultIngredientFilter != null)
            {
                clone.defaultIngredientFilter = new ThingFilter();
                clone.defaultIngredientFilter.CopyAllowancesFrom(source.defaultIngredientFilter);
            }
            return clone;
        }

        private static CostListForDifficulty CloneDifficultyCosts(CostListForDifficulty source)
        {
            if (source == null)
                return null;
            CostListForDifficulty clone =
                (CostListForDifficulty)MemberwiseCloneMethod.Invoke(source, null);
            clone.costList = CloneCosts(source.costList);
            return clone;
        }

        private static List<Tool> CloneTools(IEnumerable<Tool> source)
        {
            return CloneMemberwiseList(source);
        }

        private static List<VerbProperties> CloneVerbs(IEnumerable<VerbProperties> source)
        {
            return CloneMemberwiseList(source);
        }

        private static List<StatModifier> CloneStats(IEnumerable<StatModifier> source)
        {
            return source == null ? null : source.Where(item => item != null)
                .Select(item => new StatModifier { stat = item.stat, value = item.value }).ToList();
        }

        private static List<ThingDefCountClass> CloneCosts(IEnumerable<ThingDefCountClass> source)
        {
            return source == null ? null : source.Where(item => item != null)
                .Select(item => new ThingDefCountClass(item.thingDef, item.count))
                .ToList();
        }

        private static List<string> CloneStrings(IEnumerable<string> source)
        {
            return source == null ? null : new List<string>(source);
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
                        StatFactors = CloneStats(factors.StatFactors)
                    });
                }
                else if (extension is EquipmentApparelLayerDrawOrderExtension layerOrders)
                {
                    result.Add(new EquipmentApparelLayerDrawOrderExtension
                    {
                        Overrides = (layerOrders.Overrides ?? new List<EquipmentApparelLayerDrawOrderOverride>())
                            .Where(item => item != null)
                            .Select(item => new EquipmentApparelLayerDrawOrderOverride
                            {
                                ApparelLayerDefName = item.ApparelLayerDefName,
                                DrawOrder = item.DrawOrder
                            }).ToList()
                    });
                }
                else if (extension is EquipmentApparelAppearanceExtension appearance)
                {
                    result.Add(new EquipmentApparelAppearanceExtension
                    {
                        HideBaseBodyWhenWorn = appearance.HideBaseBodyWhenWorn
                    });
                }
                else
                {
                    result.Add(extension);
                }
            }
            return result;
        }

        private static bool IsValidDefName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            if (!IsAsciiLetter(value[0]))
                return false;
            return value.All(character => IsAsciiLetter(character)
                || (character >= '0' && character <= '9') || character == '_');
        }

        private static bool IsAsciiLetter(char value)
        {
            return (value >= 'A' && value <= 'Z') || (value >= 'a' && value <= 'z');
        }

        private static void CopyPublicDefFields(Def source, Def target)
        {
            if (source == null || target == null || source.GetType() != target.GetType())
                throw new ArgumentException("A cloned Def update requires matching source and target types.");

            for (Type current = source.GetType();
                current != null && typeof(Def).IsAssignableFrom(current);
                current = current.BaseType)
            {
                foreach (FieldInfo field in current.GetFields(PublicInstanceDeclaredOnly))
                {
                    if (field.IsInitOnly || PreservedDefIdentityFields.Contains(field.Name))
                        continue;
                    field.SetValue(target, field.GetValue(source));
                }
            }
        }

        private static ushort CreateUniqueShortHash(string defName)
        {
            var used = new HashSet<ushort>(DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.shortHash != 0)
                .Select(def => def.shortHash));
            ushort candidate = (ushort)(unchecked((uint)GenText.StableStringHash(defName)) % 65535u);
            for (int attempt = 0; attempt < 65535; attempt++)
            {
                if (candidate != 0 && !used.Contains(candidate))
                    return candidate;
                candidate++;
                if (candidate == 0)
                    candidate = 1;
            }
            throw new InvalidOperationException("No unused ThingDef shortHash is available.");
        }
    }
}
