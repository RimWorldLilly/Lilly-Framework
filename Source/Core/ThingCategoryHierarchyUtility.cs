using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Shared, cycle-safe traversal and matching helpers for ThingCategoryDef hierarchies.
    /// </summary>
    public static class ThingCategoryHierarchyUtility
    {
        /// <summary>
        /// Returns a category followed by its ancestors, stopping before stopBefore when supplied.
        /// Parent cycles are detected and terminate traversal without duplicating a category.
        /// </summary>
        public static IReadOnlyList<ThingCategoryDef> GetAncestors(
            ThingCategoryDef category,
            bool includeSelf = true,
            ThingCategoryDef stopBefore = null)
        {
            if (category == null)
                return new List<ThingCategoryDef>().AsReadOnly();

            List<ThingCategoryDef> result = new List<ThingCategoryDef>();
            HashSet<ThingCategoryDef> visited = new HashSet<ThingCategoryDef>();

            ThingCategoryDef current = includeSelf ? category : category.parent;
            while (current != null
                && !ReferenceEquals(current, stopBefore)
                && visited.Add(current))
            {
                result.Add(current);
                current = current.parent;
            }

            return result.AsReadOnly();
        }

        /// <summary>
        /// Expands direct categories to include all ancestors, removes duplicate nodes,
        /// and returns them in stable hierarchy-path order.
        /// </summary>
        public static IReadOnlyList<ThingCategoryDef> ExpandHierarchy(
            IEnumerable<ThingCategoryDef> categories,
            bool includeSelf = true,
            ThingCategoryDef stopBefore = null)
        {
            HashSet<ThingCategoryDef> expanded = new HashSet<ThingCategoryDef>();
            foreach (ThingCategoryDef category in categories ?? Enumerable.Empty<ThingCategoryDef>())
            {
                foreach (ThingCategoryDef ancestor in GetAncestors(category, includeSelf, stopBefore))
                    expanded.Add(ancestor);
            }

            return expanded
                .OrderBy(category => GetPath(category), StringComparer.OrdinalIgnoreCase)
                .ThenBy(DefIdentity.GetKey, StringComparer.Ordinal)
                .ToList()
                .AsReadOnly();
        }

        /// <summary>
        /// Builds a localized path from the highest ancestor to the supplied category.
        /// The vanilla Root node is omitted unless includeRoot is true.
        /// </summary>
        public static string GetPath(
            ThingCategoryDef category,
            string separator = " > ",
            bool includeRoot = false)
        {
            if (category == null)
                return string.Empty;

            string safeSeparator = separator ?? " > ";
            IEnumerable<ThingCategoryDef> path = GetAncestors(category)
                .Where(item => includeRoot || item != ThingCategoryDefOf.Root)
                .Reverse();

            return string.Join(safeSeparator,
                path.Select(item => item.LabelCap.ToString())
                    .Where(label => !string.IsNullOrWhiteSpace(label)));
        }

        /// <summary>
        /// Returns true when candidate is the selected category or a descendant of it.
        /// </summary>
        public static bool IsInOrUnderCategory(
            ThingCategoryDef candidate,
            ThingCategoryDef selectedAncestor)
        {
            if (candidate == null || selectedAncestor == null)
                return false;

            return GetAncestors(candidate).Any(category =>
                ReferenceEquals(category, selectedAncestor));
        }

        /// <summary>
        /// Returns true when a ThingDef belongs to the selected category or any descendant.
        /// </summary>
        public static bool ThingDefHasCategory(
            ThingDef thingDef,
            ThingCategoryDef selectedAncestor)
        {
            return thingDef?.thingCategories != null
                && thingDef.thingCategories.Any(category =>
                    IsInOrUnderCategory(category, selectedAncestor));
        }
    }
}
