using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// A recipe group connected to a ThingCategoryDef node in the product-category tree.
    /// Category is null for the uncategorized group.
    /// </summary>
    public sealed class RecipeProductCategoryGroup
    {
        public string Key { get; }
        public string Label { get; }
        public int Depth { get; }
        public ThingCategoryDef Category { get; }
        public bool IsUncategorized { get; }
        public IReadOnlyList<RecipeDef> Recipes { get; }

        internal RecipeProductCategoryGroup(
            string key,
            string label,
            int depth,
            ThingCategoryDef category,
            bool isUncategorized,
            List<RecipeDef> recipes)
        {
            Key = key ?? string.Empty;
            Label = label ?? string.Empty;
            Depth = depth;
            Category = category;
            IsUncategorized = isUncategorized;
            Recipes = (recipes ?? new List<RecipeDef>()).AsReadOnly();
        }
    }

    /// <summary>
    /// Builds a hierarchical category view from RecipeDef products and their ThingCategoryDef ancestors.
    /// The returned model is independent of any particular selection-window UI.
    /// </summary>
    public static class RecipeProductCategoryUtility
    {
        public const string DefaultUncategorizedKey = "__lilly_framework_uncategorized__";

        private sealed class CategoryEntry
        {
            public string Key;
            public string Label;
            public ThingCategoryDef Category;
            public readonly HashSet<RecipeDef> Recipes = new HashSet<RecipeDef>();
        }

        /// <summary>
        /// Builds category groups from recipes. Every recipe is assigned to each product category
        /// and every ancestor up to, but excluding, ThingCategoryDefOf.Root. Recipes with no
        /// categorized product are placed in the caller-defined uncategorized group.
        /// </summary>
        public static IReadOnlyList<RecipeProductCategoryGroup> BuildGroups(
            IEnumerable<RecipeDef> recipes,
            Func<RecipeDef, bool> includeRecipe = null,
            string uncategorizedLabel = "Uncategorized",
            string uncategorizedKey = DefaultUncategorizedKey)
        {
            List<RecipeDef> sourceRecipes = (recipes ?? Enumerable.Empty<RecipeDef>())
                .Where(recipe => recipe != null && (includeRecipe == null || includeRecipe(recipe)))
                .Distinct()
                .ToList();

            Dictionary<string, CategoryEntry> byCategory =
                new Dictionary<string, CategoryEntry>(StringComparer.Ordinal);
            HashSet<RecipeDef> uncategorizedRecipes = new HashSet<RecipeDef>();

            foreach (RecipeDef recipe in sourceRecipes)
            {
                HashSet<string> recipeCategoryKeys = new HashSet<string>(StringComparer.Ordinal);

                if (recipe.products != null)
                {
                    foreach (ThingDefCountClass product in recipe.products)
                    {
                        List<ThingCategoryDef> directCategories = product?.thingDef?.thingCategories;
                        if (directCategories == null)
                            continue;

                        foreach (ThingCategoryDef directCategory in directCategories)
                        {
                            HashSet<ThingCategoryDef> visitedOnPath = new HashSet<ThingCategoryDef>();
                            for (ThingCategoryDef category = directCategory;
                                category != null
                                && category != ThingCategoryDefOf.Root
                                && visitedOnPath.Add(category);
                                category = category.parent)
                            {
                                string key = DefIdentity.GetKey(category);
                                if (string.IsNullOrWhiteSpace(key))
                                    continue;

                                if (!byCategory.TryGetValue(key, out CategoryEntry entry))
                                {
                                    entry = new CategoryEntry
                                    {
                                        Key = key,
                                        Label = category.LabelCap.ToString(),
                                        Category = category
                                    };
                                    byCategory.Add(key, entry);
                                }

                                entry.Recipes.Add(recipe);
                                recipeCategoryKeys.Add(key);
                            }
                        }
                    }
                }

                if (recipeCategoryKeys.Count == 0)
                    uncategorizedRecipes.Add(recipe);
            }

            List<RecipeProductCategoryGroup> result = new List<RecipeProductCategoryGroup>();
            HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);

            void AddCategory(CategoryEntry entry, int depth)
            {
                if (entry == null || !added.Add(entry.Key))
                    return;

                result.Add(new RecipeProductCategoryGroup(
                    entry.Key,
                    entry.Label,
                    depth,
                    entry.Category,
                    false,
                    SortRecipes(entry.Recipes)));

                foreach (CategoryEntry child in byCategory.Values
                    .Where(candidate => ReferenceEquals(candidate.Category.parent, entry.Category))
                    .OrderBy(candidate => candidate.Label, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(candidate => candidate.Key, StringComparer.Ordinal))
                {
                    AddCategory(child, depth + 1);
                }
            }

            foreach (CategoryEntry rootChild in byCategory.Values
                .Where(entry => entry.Category.parent == ThingCategoryDefOf.Root
                    || entry.Category.parent == null)
                .OrderBy(entry => entry.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.Key, StringComparer.Ordinal))
            {
                AddCategory(rootChild, 0);
            }

            // Keep modded category chains visible even when their parent chain is not rooted
            // under the vanilla root or when malformed parent links form a cycle.
            foreach (CategoryEntry remaining in byCategory.Values
                .Where(entry => !added.Contains(entry.Key))
                .OrderBy(entry => entry.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.Key, StringComparer.Ordinal))
            {
                AddCategory(remaining, 0);
            }

            if (uncategorizedRecipes.Count > 0)
            {
                string label = string.IsNullOrWhiteSpace(uncategorizedLabel)
                    ? "Uncategorized"
                    : uncategorizedLabel;
                string key = string.IsNullOrWhiteSpace(uncategorizedKey)
                    ? DefaultUncategorizedKey
                    : uncategorizedKey;

                result.Add(new RecipeProductCategoryGroup(
                    key,
                    label,
                    0,
                    null,
                    true,
                    SortRecipes(uncategorizedRecipes)));
            }

            return result.AsReadOnly();
        }

        private static List<RecipeDef> SortRecipes(IEnumerable<RecipeDef> recipes)
        {
            return (recipes ?? Enumerable.Empty<RecipeDef>())
                .Where(recipe => recipe != null)
                .OrderBy(recipe => recipe.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(recipe => recipe.defName, StringComparer.Ordinal)
                .ToList();
        }
    }
}
