using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Aggregate state of the definitions represented by a mod or category row.
    /// This is independent from whether that row is the currently active UI filter.
    /// </summary>
    public enum DefSelectionState
    {
        None,
        Partial,
        All
    }

    /// <summary>
    /// Selection counts and tri-state status for a definition group.
    /// </summary>
    public readonly struct DefSelectionSummary
    {
        public int SelectedCount { get; }
        public int TotalCount { get; }
        public DefSelectionState State { get; }
        public bool AnySelected => SelectedCount > 0;
        public bool AllSelected => TotalCount > 0 && SelectedCount == TotalCount;

        internal DefSelectionSummary(int selectedCount, int totalCount)
        {
            SelectedCount = selectedCount;
            TotalCount = totalCount;
            State = totalCount == 0 || selectedCount == 0
                ? DefSelectionState.None
                : selectedCount == totalCount
                    ? DefSelectionState.All
                    : DefSelectionState.Partial;
        }
    }

    /// <summary>
    /// Filter modes for lists of RimWorld Defs with saved selections.
    /// </summary>
    public enum DefSelectionFilter
    {
        All,
        Selected,
        Unselected
    }

    /// <summary>
    /// A group of definitions supplied by one content pack.
    /// </summary>
    public sealed class DefSelectionGroup<TDef> where TDef : Def
    {
        public string Key { get; }
        public string Label { get; }
        public IReadOnlyList<TDef> Definitions { get; }

        internal DefSelectionGroup(string key, string label, List<TDef> definitions)
        {
            Key = key ?? string.Empty;
            Label = label ?? string.Empty;
            Definitions = (definitions ?? new List<TDef>()).AsReadOnly();
        }
    }

    /// <summary>
    /// Shared search, ordering, grouping, and saved-selection filtering for Def pickers.
    /// This class does not own UI state or mutate the supplied definitions.
    /// </summary>
    public static class DefSelectionUtility
    {
        /// <summary>
        /// Filters and sorts Defs by localized label, DefName, mod name, and PackageId.
        /// Additional search values can expose domain-specific text such as categories or tags.
        /// Selection filters recognize both canonical DefIdentity keys and legacy DefName-only values.
        /// </summary>
        public static List<TDef> FilterAndSort<TDef>(
            IEnumerable<TDef> definitions,
            string searchText = null,
            IEnumerable<string> selectedKeys = null,
            DefSelectionFilter selectionFilter = DefSelectionFilter.All,
            Func<TDef, IEnumerable<string>> additionalSearchValues = null)
            where TDef : Def
        {
            if (selectionFilter != DefSelectionFilter.All
                && selectionFilter != DefSelectionFilter.Selected
                && selectionFilter != DefSelectionFilter.Unselected)
            {
                throw new ArgumentOutOfRangeException(nameof(selectionFilter), selectionFilter,
                    "Unknown Def selection filter.");
            }

            HashSet<string> selected = new HashSet<string>(
                (selectedKeys ?? Enumerable.Empty<string>())
                    .Where(key => !string.IsNullOrWhiteSpace(key)),
                StringComparer.Ordinal);

            IEnumerable<TDef> query = (definitions ?? Enumerable.Empty<TDef>())
                .Where(def => def != null)
                .Distinct();

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string search = searchText.Trim();
                query = query.Where(def => MatchesSearch(def, search, additionalSearchValues));
            }

            if (selectionFilter != DefSelectionFilter.All)
            {
                query = query.Where(def =>
                {
                    bool isSelected = DefIdentity.Matches(selected, def);
                    return selectionFilter == DefSelectionFilter.Selected
                        ? isSelected
                        : !isSelected;
                });
            }

            return query
                .OrderBy(GetModGroupLabel, StringComparer.OrdinalIgnoreCase)
                .ThenBy(GetModGroupKey, StringComparer.Ordinal)
                .ThenBy(GetDisplayLabel, StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName ?? string.Empty, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Groups definitions by PackageId and sorts both groups and their contents.
        /// </summary>
        public static List<DefSelectionGroup<TDef>> GroupByMod<TDef>(IEnumerable<TDef> definitions)
            where TDef : Def
        {
            return FilterAndSort(definitions)
                .GroupBy(GetModGroupKey, StringComparer.Ordinal)
                .Select(group => new DefSelectionGroup<TDef>(
                    group.Key,
                    GetModGroupLabel(group.First()),
                    group.ToList()))
                .OrderBy(group => group.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Returns a stable group key based on normalized PackageId.
        /// Definitions without a content pack use "core".
        /// </summary>
        public static string GetModGroupKey(Def def)
        {
            if (def == null)
                return string.Empty;

            string packageId = def.modContentPack?.PackageId;
            return string.IsNullOrWhiteSpace(packageId)
                ? "core"
                : packageId.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Returns the display name of the owning content pack.
        /// </summary>
        public static string GetModGroupLabel(Def def)
        {
            string label = def?.modContentPack?.Name;
            return string.IsNullOrWhiteSpace(label) ? "Core" : label;
        }

        /// <summary>
        /// Tests the standard Def search fields and optional host-supplied fields.
        /// </summary>
        public static bool MatchesSearch<TDef>(
            TDef def,
            string searchText,
            Func<TDef, IEnumerable<string>> additionalSearchValues = null)
            where TDef : Def
        {
            if (def == null)
                return false;
            if (string.IsNullOrWhiteSpace(searchText))
                return true;

            string search = searchText.Trim();
            if (Contains(def.label, search)
                || Contains(def.LabelCap.ToString(), search)
                || Contains(def.defName, search)
                || Contains(def.modContentPack?.Name, search)
                || Contains(def.modContentPack?.PackageId, search))
            {
                return true;
            }

            if (additionalSearchValues == null)
                return false;

            IEnumerable<string> additional = additionalSearchValues(def);
            return additional != null && additional.Any(value => Contains(value, search));
        }

        /// <summary>
        /// Summarizes whether the definitions represented by a mod or category row are
        /// unselected, partially selected, or fully selected. It does not mutate either input.
        /// </summary>
        public static DefSelectionSummary GetSelectionSummary<TDef>(
            IEnumerable<TDef> definitions,
            IEnumerable<string> selectedKeys)
            where TDef : Def
        {
            List<TDef> distinctDefinitions = (definitions ?? Enumerable.Empty<TDef>())
                .Where(def => def != null)
                .Distinct()
                .ToList();
            HashSet<string> selected = new HashSet<string>(
                (selectedKeys ?? Enumerable.Empty<string>())
                    .Where(key => !string.IsNullOrWhiteSpace(key)),
                StringComparer.Ordinal);

            int selectedCount = distinctDefinitions.Count(def =>
                selected.Contains(DefIdentity.GetKey(def))
                || selected.Contains(def.defName));

            return new DefSelectionSummary(selectedCount, distinctDefinitions.Count);
        }

        /// <summary>
        /// Returns ThingDefs that RimWorld identifies as worktables. When requested, excludes
        /// worktables that currently expose no recipes. The source list is not modified.
        /// </summary>
        public static List<ThingDef> GetWorkTables(
            IEnumerable<ThingDef> definitions = null,
            bool requireAtLeastOneRecipe = false)
        {
            IEnumerable<ThingDef> source = definitions
                ?? DefDatabase<ThingDef>.AllDefsListForReading;
            return FilterAndSort(source.Where(def => IsWorkTable(def, requireAtLeastOneRecipe)));
        }

        /// <summary>
        /// Tests the actual ThingDef worktable flag. A non-worktable is rejected even when it
        /// happens to expose an AllRecipes collection.
        /// </summary>
        public static bool IsWorkTable(
            ThingDef definition,
            bool requireAtLeastOneRecipe = false)
        {
            if (definition == null || !definition.IsWorkTable)
                return false;

            return !requireAtLeastOneRecipe
                || (definition.AllRecipes != null && definition.AllRecipes.Count > 0);
        }

        /// <summary>
        /// Adds or removes only the definitions in the final visible list from a saved selection.
        /// Pass the complete, unfiltered source set as allDefinitions so legacy DefName-only keys
        /// can be migrated without losing same-named Defs hidden by the current UI filters.
        /// </summary>
        /// <returns>The number of canonical keys added or removed.</returns>
        public static int SetSelectionForVisible<TDef>(
            IEnumerable<TDef> allDefinitions,
            IEnumerable<TDef> visibleDefinitions,
            ISet<string> selectedKeys,
            bool selected)
            where TDef : Def
        {
            if (allDefinitions == null)
                throw new ArgumentNullException(nameof(allDefinitions));
            if (selectedKeys == null)
                throw new ArgumentNullException(nameof(selectedKeys));

            List<TDef> all = allDefinitions
                .Where(def => def != null)
                .Distinct()
                .ToList();
            List<TDef> visible = (visibleDefinitions ?? Enumerable.Empty<TDef>())
                .Where(def => def != null)
                .Distinct()
                .ToList();

            DefIdentity.MigrateLegacyKeys(selectedKeys, all.Cast<Def>());

            int changed = 0;
            HashSet<string> processed = new HashSet<string>(StringComparer.Ordinal);
            foreach (TDef definition in visible)
            {
                string key = DefIdentity.GetKey(definition);
                if (string.IsNullOrEmpty(key) || !processed.Add(key))
                    continue;

                bool didChange = selected
                    ? selectedKeys.Add(key)
                    : selectedKeys.Remove(key);
                if (didChange)
                    changed++;
            }

            return changed;
        }

        private static string GetDisplayLabel(Def def)
        {
            return def?.LabelCap.ToString() ?? def?.defName ?? string.Empty;
        }

        private static bool Contains(string value, string search)
        {
            return !string.IsNullOrEmpty(value)
                && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
