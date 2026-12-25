using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Core
{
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
                    bool isSelected = selected.Contains(DefIdentity.GetKey(def))
                        || selected.Contains(def.defName);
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
