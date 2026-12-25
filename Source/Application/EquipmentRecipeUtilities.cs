using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.Framework.Application
{
    public enum EquipmentBulkWorktableMode
    {
        Add,
        Replace
    }

    public sealed class EquipmentBulkRecipeRegistrationResult
    {
        public int UpdatedThingDefs;
        public int UpdatedImpliedRecipes;
        public int UpdatedExplicitRecipes;
        public int SkippedWithoutRecipeMaker;
        public int AlreadyRegistered;
        public readonly List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// Registers an existing worktable for implied recipes generated from ThingDef.recipeMaker.
    /// WorkGiverDef.fixedBillGiverDefs remains a separate XML/host integration concern.
    /// </summary>
    public static class EquipmentRecipeUtilities
    {
        /// <summary>
        /// Registers an existing worktable for explicit RecipeDefs. Recipe generation and
        /// recipe ingredients remain the host's responsibility.
        /// </summary>
        public static EquipmentBulkRecipeRegistrationResult RegisterExplicitRecipes(
            IEnumerable<RecipeDef> recipes,
            ThingDef worktable,
            EquipmentBulkWorktableMode mode = EquipmentBulkWorktableMode.Add)
        {
            if (worktable == null || !worktable.IsWorkTable)
                throw new ArgumentException("The selected ThingDef is not a worktable.", nameof(worktable));

            var result = new EquipmentBulkRecipeRegistrationResult();
            List<RecipeDef> requested = (recipes ?? Enumerable.Empty<RecipeDef>())
                .Where(recipe => recipe != null)
                .Distinct()
                .ToList();
            var affectedProducts = new HashSet<ThingDef>();

            foreach (RecipeDef recipe in requested)
            {
                recipe.recipeUsers ??= new List<ThingDef>();
                bool alreadyRegistered = recipe.recipeUsers.Contains(worktable);
                if (alreadyRegistered)
                {
                    result.AlreadyRegistered++;
                    if (mode == EquipmentBulkWorktableMode.Add)
                    {
                        CollectProducts(recipe, affectedProducts);
                        continue;
                    }
                }

                if (mode == EquipmentBulkWorktableMode.Replace)
                    recipe.recipeUsers = new List<ThingDef> { worktable };
                else if (!alreadyRegistered)
                    recipe.recipeUsers.Add(worktable);

                recipe.ClearCachedData();
                CollectProducts(recipe, affectedProducts);
                result.UpdatedExplicitRecipes++;
            }

            EquipmentSettingsApplier.RefreshSharedCaches(affectedProducts);
            return result;
        }

        private static void CollectProducts(RecipeDef recipe, HashSet<ThingDef> products)
        {
            foreach (ThingDefCountClass product in recipe?.products ?? new List<ThingDefCountClass>())
            {
                if (product?.thingDef != null)
                    products.Add(product.thingDef);
            }
        }

        public static EquipmentBulkRecipeRegistrationResult RegisterImpliedRecipes(
            IEnumerable<ThingDef> targets,
            ThingDef worktable,
            EquipmentBulkWorktableMode mode = EquipmentBulkWorktableMode.Add)
        {
            if (worktable == null || !worktable.IsWorkTable)
                throw new ArgumentException("The selected ThingDef is not a worktable.", nameof(worktable));

            var result = new EquipmentBulkRecipeRegistrationResult();
            List<ThingDef> requested = (targets ?? Enumerable.Empty<ThingDef>())
                .Where(def => def != null)
                .Distinct()
                .ToList();
            List<ThingDef> definitions = requested
                .Where(def => def.recipeMaker != null)
                .ToList();
            result.SkippedWithoutRecipeMaker = requested.Count - definitions.Count;

            foreach (ThingDef def in definitions)
            {
                def.recipeMaker.recipeUsers ??= new List<ThingDef>();
                bool alreadyRegistered = def.recipeMaker.recipeUsers.Contains(worktable);
                if (alreadyRegistered)
                {
                    result.AlreadyRegistered++;
                    if (mode == EquipmentBulkWorktableMode.Add)
                        continue;
                }

                if (mode == EquipmentBulkWorktableMode.Replace)
                    def.recipeMaker.recipeUsers = new List<ThingDef> { worktable };
                else if (!alreadyRegistered)
                    def.recipeMaker.recipeUsers.Add(worktable);

                int updatedRecipes = EquipmentSettingsApplier.SynchronizeImpliedRecipes(def);
                result.UpdatedThingDefs++;
                result.UpdatedImpliedRecipes += updatedRecipes;
            }

            EquipmentSettingsApplier.RefreshSharedCaches(definitions);
            return result;
        }
    }
}
