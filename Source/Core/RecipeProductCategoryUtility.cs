using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// High-level recipe function used before product ThingCategory grouping.
    /// </summary>
    public enum RecipeCategoryKind
    {
        Production,
        Surgery,
        Other
    }

    /// <summary>
    /// A recipe classification row or a product-category child row beneath Production.
    /// Root rows have IsTypeGroup=true and aggregate every recipe of that kind.
    /// </summary>
    public sealed class RecipeTypeCategoryGroup
    {
        public string Key { get; }
        public string Label { get; }
        public RecipeCategoryKind Kind { get; }
        public int Depth { get; }
        public ThingCategoryDef ProductCategory { get; }
        public bool IsTypeGroup { get; }
        public bool IsUncategorized { get; }
        public IReadOnlyList<RecipeDef> Recipes { get; }

        internal RecipeTypeCategoryGroup(
            string key,
            string label,
            RecipeCategoryKind kind,
            int depth,
            ThingCategoryDef productCategory,
            bool isTypeGroup,
            bool isUncategorized,
            List<RecipeDef> recipes)
        {
            Key = key ?? string.Empty;
            Label = label ?? string.Empty;
            Kind = kind;
            Depth = depth;
            ProductCategory = productCategory;
            IsTypeGroup = isTypeGroup;
            IsUncategorized = isUncategorized;
            Recipes = (recipes ?? new List<RecipeDef>()).AsReadOnly();
        }
    }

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
        /// Classifies recipes using RimWorld's own surgery flag and the recipe output fields.
        /// Surgery takes precedence. Normal products and special products (butchery, smelting,
        /// stone blocks, and modded special-product values) are production. Remaining recipes
        /// are classified as Other.
        /// </summary>
        public static RecipeCategoryKind Classify(RecipeDef recipe)
        {
            if (recipe == null)
                throw new ArgumentNullException(nameof(recipe));

            if (recipe.IsSurgery)
                return RecipeCategoryKind.Surgery;

            bool hasNormalProducts = recipe.products != null
                && recipe.products.Any(product => product?.thingDef != null);
            bool hasSpecialProducts = recipe.specialProducts != null
                && recipe.specialProducts.Count > 0;

            return hasNormalProducts || hasSpecialProducts
                ? RecipeCategoryKind.Production
                : RecipeCategoryKind.Other;
        }

        /// <summary>
        /// Builds a two-level recipe browser: Production / Surgery / Other roots, with the
        /// ThingCategoryDef product hierarchy nested under Production. Surgery is determined
        /// by RecipeDef.IsSurgery; production includes both products and specialProducts.
        /// Custom workers that generate outputs outside these fields can be classified by
        /// supplying classifyRecipe.
        /// </summary>
        public static IReadOnlyList<RecipeTypeCategoryGroup> BuildGroupsByType(
            IEnumerable<RecipeDef> recipes,
            Func<RecipeDef, bool> includeRecipe = null,
            Func<RecipeDef, RecipeCategoryKind> classifyRecipe = null,
            string productionLabel = "Production",
            string surgeryLabel = "Surgery",
            string otherLabel = "Other",
            string uncategorizedProductLabel = "No product category")
        {
            List<RecipeDef> sourceRecipes = (recipes ?? Enumerable.Empty<RecipeDef>())
                .Where(recipe => recipe != null && (includeRecipe == null || includeRecipe(recipe)))
                .Distinct()
                .ToList();

            List<RecipeDef> productionRecipes = new List<RecipeDef>();
            List<RecipeDef> surgeryRecipes = new List<RecipeDef>();
            List<RecipeDef> otherRecipes = new List<RecipeDef>();

            foreach (RecipeDef recipe in sourceRecipes)
            {
                RecipeCategoryKind kind = classifyRecipe != null
                    ? classifyRecipe(recipe)
                    : Classify(recipe);

                switch (kind)
                {
                    case RecipeCategoryKind.Production:
                        productionRecipes.Add(recipe);
                        break;
                    case RecipeCategoryKind.Surgery:
                        surgeryRecipes.Add(recipe);
                        break;
                    case RecipeCategoryKind.Other:
                        otherRecipes.Add(recipe);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(classifyRecipe), kind,
                            "Unknown recipe category kind.");
                }
            }

            List<RecipeTypeCategoryGroup> result = new List<RecipeTypeCategoryGroup>();

            if (productionRecipes.Count > 0)
            {
                result.Add(new RecipeTypeCategoryGroup(
                    "__lilly_framework_recipe_type_production__",
                    productionLabel,
                    RecipeCategoryKind.Production,
                    0,
                    null,
                    true,
                    false,
                    SortRecipes(productionRecipes)));

                IReadOnlyList<RecipeProductCategoryGroup> productGroups = BuildGroups(
                    productionRecipes,
                    uncategorizedLabel: uncategorizedProductLabel,
                    uncategorizedKey: DefaultUncategorizedKey);

                foreach (RecipeProductCategoryGroup group in productGroups)
                {
                    result.Add(new RecipeTypeCategoryGroup(
                        group.Key,
                        group.Label,
                        RecipeCategoryKind.Production,
                        group.Depth + 1,
                        group.Category,
                        false,
                        group.IsUncategorized,
                        group.Recipes.ToList()));
                }
            }

            if (surgeryRecipes.Count > 0)
            {
                result.Add(new RecipeTypeCategoryGroup(
                    "__lilly_framework_recipe_type_surgery__",
                    surgeryLabel,
                    RecipeCategoryKind.Surgery,
                    0,
                    null,
                    true,
                    false,
                    SortRecipes(surgeryRecipes)));
            }

            if (otherRecipes.Count > 0)
            {
                result.Add(new RecipeTypeCategoryGroup(
                    "__lilly_framework_recipe_type_other__",
                    otherLabel,
                    RecipeCategoryKind.Other,
                    0,
                    null,
                    true,
                    false,
                    SortRecipes(otherRecipes)));
            }

            return result.AsReadOnly();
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
                            foreach (ThingCategoryDef category in
                                ThingCategoryHierarchyUtility.GetAncestors(
                                    directCategory,
                                    includeSelf: true,
                                    stopBefore: ThingCategoryDefOf.Root))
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
