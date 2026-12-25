using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Clones RecipeMakerProperties and separates its mutable collection state.
    /// Def references and scalar values remain shared/copied as appropriate.
    /// </summary>
    public static class RecipeMakerPropertiesCloneUtility
    {
        private static readonly MethodInfo MemberwiseCloneMethod =
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Copies all RecipeMakerProperties fields, then duplicates its lists and ingredient filter.
        /// Def objects inside lists remain shared references; SkillRequirement objects are copied.
        /// </summary>
        public static RecipeMakerProperties Clone(RecipeMakerProperties source)
        {
            if (source == null)
                return null;

            if (MemberwiseCloneMethod == null)
                throw new InvalidOperationException("Could not access Object.MemberwiseClone.");

            RecipeMakerProperties clone =
                (RecipeMakerProperties)MemberwiseCloneMethod.Invoke(source, null);

            clone.defaultIngredientFilter =
                ThingFilterCloneUtility.Clone(source.defaultIngredientFilter);

            clone.skillRequirements = source.skillRequirements == null
                ? null
                : CloneSkillRequirements(source.skillRequirements);

            clone.recipeUsers = source.recipeUsers == null
                ? null : new List<ThingDef>(source.recipeUsers);

            clone.memePrerequisitesAny = source.memePrerequisitesAny == null
                ? null : new List<MemeDef>(source.memePrerequisitesAny);

            clone.researchPrerequisites = source.researchPrerequisites == null
                ? null : new List<ResearchProjectDef>(source.researchPrerequisites);

            clone.factionPrerequisiteTags = source.factionPrerequisiteTags == null
                ? null : new List<string>(source.factionPrerequisiteTags);

            return clone;
        }

        private static List<SkillRequirement> CloneSkillRequirements(
            IEnumerable<SkillRequirement> source)
        {
            List<SkillRequirement> result = new List<SkillRequirement>();
            foreach (SkillRequirement requirement in source)
            {
                result.Add(requirement == null
                    ? null
                    : new SkillRequirement
                    {
                        skill = requirement.skill,
                        minLevel = requirement.minLevel
                    });
            }

            return result;
        }
    }
}
