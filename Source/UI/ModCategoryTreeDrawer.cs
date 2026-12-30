using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Core;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// One node in a reusable, single-parent category hierarchy.
    /// Keys must be stable and unique within the picker.
    /// </summary>
    public sealed class ModCategoryTreeNode
    {
        public string Key { get; }
        public string Label { get; }
        public string ParentKey { get; }

        public ModCategoryTreeNode(string key, string label, string parentKey = null)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("A category key is required.", nameof(key));

            Key = key;
            Label = string.IsNullOrWhiteSpace(label) ? key : label;
            ParentKey = parentKey ?? string.Empty;
        }
    }

    /// <summary>
    /// A selectable item with its owning mod and one or more category memberships.
    /// CategoryKeys may contain direct memberships or a full ancestor path.
    /// </summary>
    public sealed class ModCategoryTreeItem<TValue>
    {
        public string Key { get; }
        public string Label { get; }
        public string ModKey { get; }
        public string ModLabel { get; }
        public IReadOnlyList<string> CategoryKeys { get; }
        public IReadOnlyList<string> SearchValues { get; }
        public TValue Value { get; }
        public bool IsMissing { get; }

        public ModCategoryTreeItem(
            string key,
            string label,
            string modKey,
            string modLabel,
            TValue value,
            IEnumerable<string> categoryKeys = null,
            IEnumerable<string> searchValues = null,
            bool isMissing = false)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("A selection key is required.", nameof(key));

            Key = key;
            Label = string.IsNullOrWhiteSpace(label) ? key : label;
            ModKey = string.IsNullOrWhiteSpace(modKey) ? "core" : modKey;
            ModLabel = string.IsNullOrWhiteSpace(modLabel) ? "Core" : modLabel;
            CategoryKeys = (categoryKeys ?? Enumerable.Empty<string>())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.Ordinal)
                .ToList().AsReadOnly();
            SearchValues = (searchValues ?? Enumerable.Empty<string>())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList().AsReadOnly();
            Value = value;
            IsMissing = isMissing;
        }
    }

    /// <summary>
    /// Per-window navigation state for ModCategoryTreeDrawer.
    /// Keep one instance per independent picker/window.
    /// </summary>
    public sealed class ModCategoryTreeState
    {
        public const string AllModsKey = "__ALL_MODS__";
        public const string AllCategoriesKey = "__ALL_CATEGORIES__";
        public const string UncategorizedKey = "__UNCATEGORIZED__";
        public const string MissingKey = "__MISSING_ITEMS__";

        public string SelectedModKey { get; set; } = AllModsKey;
        public string SelectedCategoryKey { get; set; } = AllCategoriesKey;
        public DefSelectionFilter StatusFilter { get; set; } = DefSelectionFilter.All;
        public string SearchText { get; set; } = string.Empty;

        /// <summary>
        /// Category nodes explicitly collapsed by the user. An empty set keeps the
        /// existing expanded-by-default presentation. This state belongs to one picker.
        /// </summary>
        public HashSet<string> CollapsedCategoryKeys { get; } =
            new HashSet<string>(StringComparer.Ordinal);

        public bool IsCategoryExpanded(string categoryKey)
        {
            return !string.IsNullOrWhiteSpace(categoryKey)
                && !CollapsedCategoryKeys.Contains(categoryKey);
        }

        public void SetCategoryExpanded(string categoryKey, bool expanded)
        {
            if (string.IsNullOrWhiteSpace(categoryKey))
                return;

            if (expanded) CollapsedCategoryKeys.Remove(categoryKey);
            else CollapsedCategoryKeys.Add(categoryKey);
        }

        /// <summary>
        /// Expands all supplied category nodes, or collapses all of them.
        /// Existing item selections and navigation are not changed.
        /// </summary>
        public void SetAllCategoriesExpanded(
            IEnumerable<ModCategoryTreeNode> categories, bool expanded)
        {
            if (expanded)
            {
                CollapsedCategoryKeys.Clear();
                return;
            }

            foreach (ModCategoryTreeNode node in categories ?? Enumerable.Empty<ModCategoryTreeNode>())
            {
                if (node != null)
                    CollapsedCategoryKeys.Add(node.Key);
            }
        }

        internal Vector2 ModScroll;
        internal Vector2 CategoryScroll;
        internal Vector2 ItemScroll;
        internal object CachedItemSource;
        internal object CachedSortedItems;
        internal object CachedCategorySource;
        internal object CachedCategoryLookup;
        internal object CachedNavigationItemSource;
        internal object CachedNavigationCategorySource;
        internal string CachedNavigationModKey;
        internal string CachedNavigationSearch;
        internal object CachedNavigationData;

        /// <summary>
        /// Invalidates prepared item ordering and category lookup data after the caller
        /// changes the contents of a reused source collection.
        /// </summary>
        public void InvalidateDataCache()
        {
            CachedItemSource = null;
            CachedSortedItems = null;
            CachedCategorySource = null;
            CachedCategoryLookup = null;
            CachedNavigationItemSource = null;
            CachedNavigationCategorySource = null;
            CachedNavigationModKey = null;
            CachedNavigationSearch = null;
            CachedNavigationData = null;
        }

        /// <summary>
        /// Clears the active mod/category navigation without changing saved selections.
        /// </summary>
        public void ResetNavigation()
        {
            SelectedModKey = AllModsKey;
            SelectedCategoryKey = AllCategoriesKey;
            ModScroll = Vector2.zero;
            CategoryScroll = Vector2.zero;
            ItemScroll = Vector2.zero;
        }
    }

    /// <summary>
    /// Convenience adapters for the game's ThingCategoryDef hierarchy.
    /// </summary>
    public static class ModCategoryTreeFactory
    {
        /// <summary>
        /// Creates category nodes for the supplied ThingCategoryDefs and all their ancestors.
        /// The vanilla Root category is omitted from the visible tree.
        /// </summary>
        public static List<ModCategoryTreeNode> FromThingCategories(IEnumerable<ThingCategoryDef> categories)
        {
            List<ThingCategoryDef> expanded = ThingCategoryHierarchyUtility
                .ExpandHierarchy(categories, stopBefore: ThingCategoryDefOf.Root).ToList();
            HashSet<string> included = new HashSet<string>(
                expanded.Select(DefIdentity.GetKey), StringComparer.Ordinal);

            return expanded.Where(category => category != null)
                .Select(category => new ModCategoryTreeNode(
                    DefIdentity.GetKey(category),
                    category.LabelCap.ToString(),
                    category.parent == null || category.parent == ThingCategoryDefOf.Root
                        ? null : DefIdentity.GetKey(category.parent)))
                .Where(node => included.Contains(node.Key))
                .GroupBy(node => node.Key, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(node => node.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(node => node.Key, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Returns direct category membership keys for an item. The drawer follows node
        /// parent links when building category counts and selecting parent categories.
        /// </summary>
        public static List<string> GetThingCategoryKeys(IEnumerable<ThingCategoryDef> categories)
        {
            return (categories ?? Enumerable.Empty<ThingCategoryDef>())
                .Where(category => category != null && category != ThingCategoryDefOf.Root)
                .Select(DefIdentity.GetKey)
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }
    }

    /// <summary>
    /// Reusable three-column mod / hierarchical-category / item picker.
    /// The drawer owns presentation and transient navigation only; the caller owns
    /// item definitions, saved selection data, and persistence.
    /// </summary>
    public static class ModCategoryTreeDrawer
    {
        public const float SearchAndFilterPreferredWidth = 368f;
        public const float SearchOnlyPreferredWidth = 300f;

        /// <summary>
        /// Draws the standard search field and All / Enabled / Disabled cycle for a picker.
        /// The query and filter are stored in the supplied per-window state.
        /// </summary>
        public static void DrawSearchAndFilter(Rect rect, ModCategoryTreeState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            const float labelWidth = 55f;
            const float inputWidth = 195f;
            const float filterWidth = 110f;
            const float gap = 5f;
            Widgets.Label(new Rect(rect.x, rect.y, labelWidth, rect.height),
                "LillyFramework_Search".Translate());
            state.SearchText = Widgets.TextField(
                new Rect(rect.x + labelWidth + 3f, rect.y, inputWidth, rect.height),
                state.SearchText ?? string.Empty);

            Rect filterRect = new Rect(rect.x + labelWidth + 3f + inputWidth + gap,
                rect.y, filterWidth, rect.height);
            string filterLabel = state.StatusFilter == DefSelectionFilter.Selected
                ? "LillyFramework_FilterActive".Translate()
                : state.StatusFilter == DefSelectionFilter.Unselected
                    ? "LillyFramework_FilterInactive".Translate()
                    : "LillyFramework_FilterAll".Translate();
            if (Widgets.ButtonText(filterRect, filterLabel))
            {
                state.StatusFilter = state.StatusFilter == DefSelectionFilter.All
                    ? DefSelectionFilter.Selected
                    : state.StatusFilter == DefSelectionFilter.Selected
                        ? DefSelectionFilter.Unselected : DefSelectionFilter.All;
                state.ResetNavigation();
            }
        }

        /// <summary>Draws only the search field.</summary>
        public static void DrawSearchOnly(Rect rect, ModCategoryTreeState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            const float labelWidth = 55f;
            const float inputWidth = SearchOnlyPreferredWidth - labelWidth - 3f;
            Widgets.Label(new Rect(rect.x, rect.y, labelWidth, rect.height),
                "LillyFramework_Search".Translate());
            state.SearchText = Widgets.TextField(new Rect(rect.x + labelWidth + 3f, rect.y,
                inputWidth, rect.height), state.SearchText ?? string.Empty);
        }

        private static void DrawSelectionStatusFilters(Rect rect, ModCategoryTreeState state)
        {
            DrawSelectionStatusFilters(rect, state.StatusFilter, filter =>
            {
                state.StatusFilter = filter;
                state.ResetNavigation();
            });
        }

        /// <summary>
        /// Draws the shared All / Checked / Unchecked status filter controls.
        /// Consumers can reuse the exact Framework button visuals in standalone columns.
        /// </summary>
        public static void DrawSelectionStatusFilters(
            Rect rect,
            DefSelectionFilter currentFilter,
            Action<DefSelectionFilter> onFilterChanged)
        {
            const float gap = 2f;
            const float allWidth = 42f;
            const float checkedWidth = 64f;
            const float uncheckedWidth = 80f;
            float x = rect.x;
            DrawSelectionStatusFilterButton(new Rect(x, rect.y, allWidth, rect.height),
                currentFilter, DefSelectionFilter.All,
                "LillyFramework_SelectionFilterAll".Translate(), onFilterChanged);
            x += allWidth + gap;
            DrawSelectionStatusFilterButton(new Rect(x, rect.y, checkedWidth, rect.height),
                currentFilter, DefSelectionFilter.Selected,
                "LillyFramework_SelectionFilterChecked".Translate(), onFilterChanged);
            x += checkedWidth + gap;
            DrawSelectionStatusFilterButton(new Rect(x, rect.y, uncheckedWidth, rect.height),
                currentFilter, DefSelectionFilter.Unselected,
                "LillyFramework_SelectionFilterUnchecked".Translate(), onFilterChanged);
        }

        private static void DrawSelectionStatusFilterButton(
            Rect rect,
            DefSelectionFilter currentFilter,
            DefSelectionFilter filter,
            string label,
            Action<DefSelectionFilter> onFilterChanged)
        {
            bool active = currentFilter == filter;
            if (active) Widgets.DrawHighlightSelected(rect);
            else if (Mouse.IsOver(rect)) Widgets.DrawHighlight(rect);
            Widgets.Label(rect, label);
            if (Widgets.ButtonInvisible(rect) && !active)
                onFilterChanged?.Invoke(filter);
            TooltipHandler.TipRegion(rect, label);
        }

        private sealed class CategoryRow
        {
            public string Key;
            public string Label;
            public int Depth;
            public bool HasChildren;
            public List<string> ItemKeys;
        }

        private sealed class PreparedNavigation<TValue>
        {
            public List<ModCategoryTreeItem<TValue>> MissingItems;
            public List<KeyValuePair<string, List<ModCategoryTreeItem<TValue>>>> ModGroups;
            public List<ModCategoryTreeItem<TValue>> ModScopedItems;
            public HashSet<string> IncludedCategoryKeys;
            public List<CategoryRow> CategoryRows;
        }

        /// <summary>
        /// Draws mod filtering, an indented category tree, and the items under the selected
        /// category. Selecting a parent category includes all descendant categories.
        /// </summary>
        public static void Draw<TValue>(
            Rect rect,
            IEnumerable<ModCategoryTreeItem<TValue>> sourceItems,
            IEnumerable<ModCategoryTreeNode> sourceCategories,
            ISet<string> selectedKeys,
            ModCategoryTreeState state,
            string searchText = null,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected = null,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected = null,
            Action<Rect, ModCategoryTreeItem<TValue>, bool, Action<bool>> drawItem = null,
            float itemRowHeight = 25f,
            Action<Rect> drawItemHeader = null,
            bool showModColumn = true,
            bool showBulkActions = true,
            bool showMissingItems = true,
            string modColumnTitle = null,
            string categoryColumnTitle = null,
            bool showStatusFilterButtons = false)
        {
            Draw(
                rect, sourceItems, sourceCategories, selectedKeys, state,
                searchText, isItemSelected, setItemSelected, drawItem,
                itemRowHeight, drawItemHeader, showModColumn, showBulkActions,
                showMissingItems, modColumnTitle, categoryColumnTitle,
                0f, showStatusFilterButtons);
        }

        public static void Draw<TValue>(
            Rect rect,
            IEnumerable<ModCategoryTreeItem<TValue>> sourceItems,
            IEnumerable<ModCategoryTreeNode> sourceCategories,
            ISet<string> selectedKeys,
            ModCategoryTreeState state,
            string searchText = null,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected = null,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected = null,
            Action<Rect, ModCategoryTreeItem<TValue>, bool, Action<bool>> drawItem = null,
            float itemRowHeight = 25f,
            Action<Rect> drawItemHeader = null,
            bool showModColumn = true,
            bool showBulkActions = true,
            bool showMissingItems = true,
            string modColumnTitle = null,
            string categoryColumnTitle = null,
            bool showStatusFilterButtons = false)
        {
            Draw(
                rect, sourceItems, sourceCategories, selectedKeys, state, 0f,
                searchText, isItemSelected, setItemSelected, drawItem,
                itemRowHeight, drawItemHeader, showModColumn, showBulkActions,
                showMissingItems, modColumnTitle, categoryColumnTitle,
                showStatusFilterButtons);
        }

        public static void Draw<TValue>(
            Rect rect,
            IEnumerable<ModCategoryTreeItem<TValue>> sourceItems,
            IEnumerable<ModCategoryTreeNode> sourceCategories,
            ISet<string> selectedKeys,
            ModCategoryTreeState state,
            float itemGridMinCellWidth,
            string searchText = null,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected = null,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected = null,
            Action<Rect, ModCategoryTreeItem<TValue>, bool, Action<bool>> drawItem = null,
            float itemRowHeight = 25f,
            Action<Rect> drawItemHeader = null,
            bool showModColumn = true,
            bool showBulkActions = true,
            bool showMissingItems = true,
            string modColumnTitle = null,
            string categoryColumnTitle = null,
            bool showStatusFilterButtons = false)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (selectedKeys == null)
                throw new ArgumentNullException(nameof(selectedKeys));

            List<ModCategoryTreeItem<TValue>> allItems = sourceItems as List<ModCategoryTreeItem<TValue>>
                ?? (sourceItems ?? Enumerable.Empty<ModCategoryTreeItem<TValue>>())
                    .Where(item => item != null).ToList();

            Dictionary<string, ModCategoryTreeNode> nodes;
            if (sourceCategories is List<ModCategoryTreeNode> stableCategories
                && ReferenceEquals(state.CachedCategorySource, stableCategories)
                && state.CachedCategoryLookup is Dictionary<string, ModCategoryTreeNode> cachedNodes)
            {
                nodes = cachedNodes;
            }
            else
            {
                nodes = (sourceCategories ?? Enumerable.Empty<ModCategoryTreeNode>())
                    .Where(node => node != null)
                    .GroupBy(node => node.Key, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
                if (sourceCategories is List<ModCategoryTreeNode> cacheableCategories)
                {
                    state.CachedCategorySource = cacheableCategories;
                    state.CachedCategoryLookup = nodes;
                }
            }

            List<ModCategoryTreeItem<TValue>> orderedItems;
            if (sourceItems is List<ModCategoryTreeItem<TValue>> stableItems
                && ReferenceEquals(state.CachedItemSource, stableItems)
                && state.CachedSortedItems is List<ModCategoryTreeItem<TValue>> cachedItems)
            {
                orderedItems = cachedItems;
            }
            else
            {
                orderedItems = allItems
                    .Where(item => item != null)
                    .OrderBy(item => item.IsMissing ? 1 : 0)
                    .ThenBy(item => item.IsMissing ? string.Empty : item.ModLabel, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(item => item.IsMissing ? string.Empty : item.ModKey, StringComparer.Ordinal)
                    .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(item => item.Key, StringComparer.Ordinal)
                    .ToList();
                if (sourceItems is List<ModCategoryTreeItem<TValue>> cacheableItems)
                {
                    state.CachedItemSource = cacheableItems;
                    state.CachedSortedItems = orderedItems;
                }
            }

            string search = (searchText ?? state.SearchText ?? string.Empty).Trim();
            bool canCacheNavigation = state.StatusFilter == DefSelectionFilter.All
                && sourceItems is List<ModCategoryTreeItem<TValue>>
                && sourceCategories is List<ModCategoryTreeNode>;

            PreparedNavigation<TValue> navigation = null;
            if (canCacheNavigation
                && ReferenceEquals(state.CachedNavigationItemSource, sourceItems)
                && ReferenceEquals(state.CachedNavigationCategorySource, sourceCategories)
                && string.Equals(state.CachedNavigationModKey, state.SelectedModKey, StringComparison.Ordinal)
                && string.Equals(state.CachedNavigationSearch, search, StringComparison.Ordinal))
            {
                navigation = state.CachedNavigationData as PreparedNavigation<TValue>;
            }

            if (navigation == null)
            {
                List<ModCategoryTreeItem<TValue>> filtered = orderedItems
                    .Where(item => MatchesItem(item, search, nodes))
                    .Where(item => MatchesStatus(item, selectedKeys, state.StatusFilter, isItemSelected))
                    .ToList();

                List<ModCategoryTreeItem<TValue>> normalItems = filtered
                    .Where(item => !item.IsMissing).ToList();
                List<ModCategoryTreeItem<TValue>> preparedMissingItems = filtered
                    .Where(item => item.IsMissing).ToList();

                List<KeyValuePair<string, List<ModCategoryTreeItem<TValue>>>> preparedModGroups = normalItems
                    .GroupBy(item => item.ModKey, StringComparer.Ordinal)
                    .Select(group => new KeyValuePair<string, List<ModCategoryTreeItem<TValue>>>(
                        group.Key, group.GroupBy(item => item.Key, StringComparer.Ordinal)
                            .Select(items => items.First()).ToList()))
                    .OrderBy(group => group.Value.First().ModLabel, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(group => group.Key, StringComparer.Ordinal)
                    .ToList();

                if (state.SelectedModKey != ModCategoryTreeState.AllModsKey
                    && !preparedModGroups.Any(group => group.Key == state.SelectedModKey))
                    state.SelectedModKey = ModCategoryTreeState.AllModsKey;

                List<ModCategoryTreeItem<TValue>> preparedModScoped = state.SelectedModKey == ModCategoryTreeState.AllModsKey
                    ? normalItems
                    : normalItems.Where(item => item.ModKey == state.SelectedModKey).ToList();

                HashSet<string> preparedCategoryKeys = CollectVisibleCategoryKeys(preparedModScoped, nodes);
                List<CategoryRow> preparedCategoryRows = BuildCategoryRows(
                    preparedCategoryKeys, nodes, preparedModScoped);
                bool hasUncategorized = preparedModScoped.Any(item => item.CategoryKeys.Count == 0);
                if (hasUncategorized && preparedCategoryKeys.Count > 0)
                    preparedCategoryRows.Add(new CategoryRow
                    {
                        Key = ModCategoryTreeState.UncategorizedKey,
                        Label = "LillyFramework_Uncategorized".Translate(),
                        Depth = 0,
                        ItemKeys = preparedModScoped.Where(item => item.CategoryKeys.Count == 0)
                            .Select(item => item.Key).Distinct(StringComparer.Ordinal).ToList()
                    });

                navigation = new PreparedNavigation<TValue>
                {
                    MissingItems = preparedMissingItems,
                    ModGroups = preparedModGroups,
                    ModScopedItems = preparedModScoped,
                    IncludedCategoryKeys = preparedCategoryKeys,
                    CategoryRows = preparedCategoryRows
                };

                if (canCacheNavigation)
                {
                    state.CachedNavigationItemSource = sourceItems;
                    state.CachedNavigationCategorySource = sourceCategories;
                    state.CachedNavigationModKey = state.SelectedModKey;
                    state.CachedNavigationSearch = search;
                    state.CachedNavigationData = navigation;
                }
            }

            List<ModCategoryTreeItem<TValue>> missingItems = showMissingItems
                && state.StatusFilter != DefSelectionFilter.Unselected
                ? navigation.MissingItems
                : new List<ModCategoryTreeItem<TValue>>();
            List<KeyValuePair<string, List<ModCategoryTreeItem<TValue>>>> modGroups = navigation.ModGroups;
            List<ModCategoryTreeItem<TValue>> modScoped = navigation.ModScopedItems;
            HashSet<string> includedCategoryKeys = navigation.IncludedCategoryKeys;
            bool hasCategoryHierarchy = includedCategoryKeys.Count > 0;
            List<CategoryRow> categoryRows = navigation.CategoryRows;

            if (missingItems.Count > 0
                && state.SelectedModKey == ModCategoryTreeState.AllModsKey
                && hasCategoryHierarchy)
            {
                categoryRows = new List<CategoryRow>(categoryRows)
                {
                    new CategoryRow
                    {
                        Key = ModCategoryTreeState.MissingKey,
                        Label = "LillyFramework_MissingDef".Translate(),
                        Depth = 0,
                        ItemKeys = missingItems.Select(item => item.Key)
                            .Distinct(StringComparer.Ordinal).ToList()
                    }
                };
            }

            if (state.SelectedCategoryKey != ModCategoryTreeState.AllCategoriesKey
                && !categoryRows.Any(row => row.Key == state.SelectedCategoryKey))
                state.SelectedCategoryKey = ModCategoryTreeState.AllCategoriesKey;

            List<ModCategoryTreeItem<TValue>> navigationItems = modScoped;
            if (state.SelectedModKey == ModCategoryTreeState.AllModsKey && missingItems.Count > 0)
            {
                navigationItems = new List<ModCategoryTreeItem<TValue>>(modScoped);
                navigationItems.AddRange(missingItems);
            }

            List<ModCategoryTreeItem<TValue>> visibleItems;
            if (state.SelectedCategoryKey == ModCategoryTreeState.AllCategoriesKey)
            {
                visibleItems = navigationItems;
            }
            else
            {
                CategoryRow selectedRow = categoryRows.FirstOrDefault(row => row.Key == state.SelectedCategoryKey);
                HashSet<string> visibleKeys = new HashSet<string>(
                    selectedRow?.ItemKeys ?? new List<string>(), StringComparer.Ordinal);
                visibleItems = navigationItems
                    .Where(item => visibleKeys.Contains(item.Key)).ToList();
            }

            DrawColumns(
                rect, modGroups, categoryRows,
                navigationItems,
                visibleItems, selectedKeys, state, isItemSelected, setItemSelected,
                drawItem, itemRowHeight, drawItemHeader, showModColumn,
                showBulkActions, modColumnTitle, categoryColumnTitle, showStatusFilterButtons,
                itemGridMinCellWidth, !string.IsNullOrWhiteSpace(search));
        }

        private static bool MatchesStatus<TValue>(
            ModCategoryTreeItem<TValue> item,
            ISet<string> selectedKeys,
            DefSelectionFilter filter,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected)
        {
            if (item.IsMissing && filter == DefSelectionFilter.Unselected)
                return false;

            bool selected = isItemSelected != null
                ? isItemSelected(item)
                : selectedKeys.Contains(item.Key);
            return filter == DefSelectionFilter.All
                || (filter == DefSelectionFilter.Selected && selected)
                || (filter == DefSelectionFilter.Unselected && !selected);
        }

        private static bool MatchesItem<TValue>(
            ModCategoryTreeItem<TValue> item,
            string search,
            IDictionary<string, ModCategoryTreeNode> nodes)
        {
            if (string.IsNullOrEmpty(search))
                return true;

            if (Contains(item.Key, search) || Contains(item.Label, search)
                || Contains(item.ModKey, search) || Contains(item.ModLabel, search)
                || item.SearchValues.Any(value => Contains(value, search)))
                return true;

            foreach (string categoryKey in item.CategoryKeys)
            {
                HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
                string current = categoryKey;
                while (!string.IsNullOrEmpty(current) && visited.Add(current)
                    && nodes.TryGetValue(current, out ModCategoryTreeNode node))
                {
                    if (Contains(node.Label, search) || Contains(node.Key, search))
                        return true;
                    current = node.ParentKey;
                }
            }

            return false;
        }

        private static HashSet<string> CollectVisibleCategoryKeys<TValue>(
            IEnumerable<ModCategoryTreeItem<TValue>> items,
            IDictionary<string, ModCategoryTreeNode> nodes)
        {
            HashSet<string> included = new HashSet<string>(StringComparer.Ordinal);
            foreach (ModCategoryTreeItem<TValue> item in items ?? Enumerable.Empty<ModCategoryTreeItem<TValue>>())
            {
                foreach (string categoryKey in item.CategoryKeys)
                {
                    HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
                    string current = categoryKey;
                    while (!string.IsNullOrEmpty(current) && visited.Add(current)
                        && nodes.TryGetValue(current, out ModCategoryTreeNode node))
                    {
                        included.Add(current);
                        current = node.ParentKey;
                    }
                }
            }
            return included;
        }

        private static List<CategoryRow> BuildCategoryRows<TValue>(
            ISet<string> includedKeys,
            IDictionary<string, ModCategoryTreeNode> nodes,
            List<ModCategoryTreeItem<TValue>> items)
        {
            // Build item membership once by walking each item's category ancestry.
            // The previous implementation scanned every item for every category node,
            // then rebuilt the same descendant sets repeatedly during each draw.
            var itemKeysByCategory = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (ModCategoryTreeItem<TValue> item in items)
            {
                if (item == null)
                    continue;

                foreach (string categoryKey in item.CategoryKeys)
                {
                    var visitedAncestors = new HashSet<string>(StringComparer.Ordinal);
                    string current = categoryKey;
                    while (!string.IsNullOrEmpty(current)
                        && visitedAncestors.Add(current)
                        && nodes.TryGetValue(current, out ModCategoryTreeNode category))
                    {
                        if (includedKeys.Contains(current))
                        {
                            if (!itemKeysByCategory.TryGetValue(current, out HashSet<string> itemKeys))
                                itemKeysByCategory[current] = itemKeys = new HashSet<string>(StringComparer.Ordinal);
                            itemKeys.Add(item.Key);
                        }
                        current = category.ParentKey;
                    }
                }
            }

            var children = new Dictionary<string, List<ModCategoryTreeNode>>(StringComparer.Ordinal);
            foreach (ModCategoryTreeNode node in nodes.Values)
            {
                if (!includedKeys.Contains(node.Key))
                    continue;

                string parent = node.ParentKey;
                if (!string.IsNullOrEmpty(parent) && !includedKeys.Contains(parent))
                    parent = string.Empty;
                if (!children.TryGetValue(parent, out List<ModCategoryTreeNode> list))
                    children[parent] = list = new List<ModCategoryTreeNode>();
                list.Add(node);
            }

            foreach (List<ModCategoryTreeNode> list in children.Values)
                list.Sort((left, right) =>
                {
                    int label = StringComparer.OrdinalIgnoreCase.Compare(left.Label, right.Label);
                    return label != 0 ? label : StringComparer.Ordinal.Compare(left.Key, right.Key);
                });

            var rows = new List<CategoryRow>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            AddChildren(string.Empty, 0);

            // Include disconnected/cyclic roots deterministically without looping forever.
            foreach (ModCategoryTreeNode node in nodes.Values
                .Where(node => includedKeys.Contains(node.Key) && !visited.Contains(node.Key))
                .OrderBy(node => node.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(node => node.Key, StringComparer.Ordinal))
                AddNode(node, 0);

            // The flattened rows retain native parent/child ordering. A deeper next row
            // means this row has children and should display a native disclosure arrow.
            for (int i = 0; i < rows.Count; i++)
                rows[i].HasChildren = i + 1 < rows.Count && rows[i + 1].Depth > rows[i].Depth;

            return rows;

            void AddChildren(string parentKey, int depth)
            {
                if (!children.TryGetValue(parentKey, out List<ModCategoryTreeNode> list))
                    return;
                foreach (ModCategoryTreeNode node in list)
                    AddNode(node, depth);
            }

            void AddNode(ModCategoryTreeNode node, int depth)
            {
                if (node == null || !visited.Add(node.Key))
                    return;

                rows.Add(new CategoryRow
                {
                    Key = node.Key,
                    Label = node.Label,
                    Depth = depth,
                    ItemKeys = itemKeysByCategory.TryGetValue(node.Key, out HashSet<string> itemKeys)
                        ? itemKeys.ToList()
                        : new List<string>()
                });
                AddChildren(node.Key, depth + 1);
            }
        }

        private static void DrawColumns<TValue>(
            Rect rect,
            List<KeyValuePair<string, List<ModCategoryTreeItem<TValue>>>> modGroups,
            List<CategoryRow> categoryRows,
            List<ModCategoryTreeItem<TValue>> navigationItems,
            List<ModCategoryTreeItem<TValue>> visibleItems,
            ISet<string> selectedKeys,
            ModCategoryTreeState state,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected,
            Action<Rect, ModCategoryTreeItem<TValue>, bool, Action<bool>> drawItem,
            float itemRowHeight,
            Action<Rect> drawItemHeader,
            bool showModColumn,
            bool showBulkActions,
            string modColumnTitle,
            string categoryColumnTitle,
            bool showStatusFilterButtons,
            float itemGridMinCellWidth,
            bool expandCategoriesForSearch)
        {
            const float gap = 5f;
            bool showCategoryColumn = categoryRows.Any(row =>
                row.Key != ModCategoryTreeState.UncategorizedKey
                && row.Key != ModCategoryTreeState.MissingKey);
            float modWidth = showModColumn ? Mathf.Clamp(rect.width * 0.22f, 112f, 220f) : 0f;
            float categoryWidth = showCategoryColumn ? Mathf.Clamp(rect.width * 0.30f, 145f, 290f) : 0f;
            int navColumns = (showModColumn ? 1 : 0) + (showCategoryColumn ? 1 : 0);
            float totalGaps = Mathf.Max(0, navColumns) * gap;
            float minimumItemWidth = Mathf.Min(190f, rect.width);
            float navWidth = modWidth + categoryWidth;
            float maxNavWidth = Mathf.Max(0f, rect.width - minimumItemWidth - totalGaps);
            if (navWidth > maxNavWidth && navWidth > 0f)
            {
                float scale = maxNavWidth / navWidth;
                modWidth *= scale;
                categoryWidth *= scale;
            }

            float x = rect.x;
            Rect modRect = new Rect(x, rect.y, modWidth, rect.height);
            if (showModColumn)
            {
                DrawModColumn(modRect, modGroups, state, selectedKeys, isItemSelected, modColumnTitle);
                x = modRect.xMax + gap;
            }

            Rect categoryRect = new Rect(x, rect.y, categoryWidth, rect.height);
            if (showCategoryColumn)
            {
                DrawCategoryColumn(categoryRect, categoryRows, navigationItems, state, isItemSelected,
                    selectedKeys, categoryColumnTitle, expandCategoriesForSearch);
                x = categoryRect.xMax + gap;
            }

            Rect itemRect = new Rect(x, rect.y, Mathf.Max(0f, rect.xMax - x), rect.height);
            DrawItemColumn(itemRect, visibleItems, selectedKeys, state,
                isItemSelected, setItemSelected, drawItem, itemRowHeight,
                drawItemHeader, showBulkActions, showStatusFilterButtons, itemGridMinCellWidth);
        }

        private static void DrawModColumn<TValue>(
            Rect rect,
            List<KeyValuePair<string, List<ModCategoryTreeItem<TValue>>>> groups,
            ModCategoryTreeState state,
            ISet<string> selectedKeys,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected,
            string title)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                string.IsNullOrWhiteSpace(title) ? "LillyFramework_SelectionMods".Translate().ToString() : title);
            Rect listRect = new Rect(inner.x, inner.y + 24f, inner.width, Mathf.Max(0f, inner.height - 24f));
            const float rowHeight = 26f;
            int rowCount = groups.Count + 1;
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 16f),
                Mathf.Max(listRect.height, rowCount * rowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref state.ModScroll, viewRect);
            DrawNavigationRow(new Rect(0f, 0f, viewRect.width, rowHeight),
                "LillyFramework_FilterAll".Translate(), state.SelectedModKey == ModCategoryTreeState.AllModsKey,
                () => { state.SelectedModKey = ModCategoryTreeState.AllModsKey; state.SelectedCategoryKey = ModCategoryTreeState.AllCategoriesKey; state.ItemScroll = Vector2.zero; },
                groups.SelectMany(group => group.Value).ToList(), selectedKeys, isItemSelected);
            int first = Mathf.Max(0, Mathf.FloorToInt(state.ModScroll.y / rowHeight) - 1);
            int last = Mathf.Min(rowCount, Mathf.CeilToInt((state.ModScroll.y + listRect.height) / rowHeight) + 1);
            for (int i = Math.Max(1, first); i < last; i++)
            {
                KeyValuePair<string, List<ModCategoryTreeItem<TValue>>> group = groups[i - 1];
                string label = group.Value.FirstOrDefault()?.ModLabel ?? group.Key;
                DrawNavigationRow(new Rect(0f, i * rowHeight, viewRect.width, rowHeight),
                    label, state.SelectedModKey == group.Key,
                    () => { state.SelectedModKey = group.Key; state.SelectedCategoryKey = ModCategoryTreeState.AllCategoriesKey; state.ItemScroll = Vector2.zero; },
                    group.Value, selectedKeys, isItemSelected);
            }
            if (groups.Count == 0)
                Widgets.Label(new Rect(4f, rowHeight + 2f, viewRect.width - 8f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

        private static void DrawCategoryColumn<TValue>(
            Rect rect,
            List<CategoryRow> rows,
            List<ModCategoryTreeItem<TValue>> navigationItems,
            ModCategoryTreeState state,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected,
            ISet<string> selectedKeys,
            string title,
            bool expandForSearch)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                string.IsNullOrWhiteSpace(title) ? "LillyFramework_SelectionCategories".Translate().ToString() : title);
            Rect listRect = new Rect(inner.x, inner.y + 24f, inner.width, Mathf.Max(0f, inner.height - 24f));
            const float rowHeight = 26f;

            // Search temporarily reveals matching descendants and their ancestor path,
            // but does not overwrite the user's saved per-window collapsed state.
            List<CategoryRow> visibleRows = new List<CategoryRow>();
            int hiddenByCollapsedDepth = -1;
            foreach (CategoryRow candidate in rows)
            {
                if (!expandForSearch && hiddenByCollapsedDepth >= 0)
                {
                    if (candidate.Depth > hiddenByCollapsedDepth)
                        continue;
                    hiddenByCollapsedDepth = -1;
                }

                visibleRows.Add(candidate);
                if (!expandForSearch && candidate.HasChildren
                    && state.CollapsedCategoryKeys.Contains(candidate.Key))
                    hiddenByCollapsedDepth = candidate.Depth;
            }

            int rowCount = visibleRows.Count + 1;
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 16f),
                Mathf.Max(listRect.height, rowCount * rowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref state.CategoryScroll, viewRect);
            Dictionary<string, ModCategoryTreeItem<TValue>> itemsByKey = navigationItems
                .GroupBy(item => item.Key, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            DrawNavigationRow(new Rect(0f, 0f, viewRect.width, rowHeight),
                "LillyFramework_FilterAll".Translate(), state.SelectedCategoryKey == ModCategoryTreeState.AllCategoriesKey,
                () => { state.SelectedCategoryKey = ModCategoryTreeState.AllCategoriesKey; state.ItemScroll = Vector2.zero; },
                navigationItems, selectedKeys, isItemSelected);
            int first = Mathf.Max(0, Mathf.FloorToInt(state.CategoryScroll.y / rowHeight) - 1);
            int last = Mathf.Min(visibleRows.Count, Mathf.CeilToInt((state.CategoryScroll.y + listRect.height) / rowHeight) + 1);
            for (int i = first; i < last; i++)
            {
                CategoryRow row = visibleRows[i];
                Rect itemRect = new Rect(0f, (i + 1) * rowHeight, viewRect.width, rowHeight);
                bool active = state.SelectedCategoryKey == row.Key;
                if (active) Widgets.DrawHighlightSelected(itemRect);
                else if (Mouse.IsOver(itemRect)) Widgets.DrawHighlight(itemRect);
                int total = row.ItemKeys.Count;
                int selected = 0;
                foreach (string itemKey in row.ItemKeys)
                {
                    if (itemsByKey.TryGetValue(itemKey, out ModCategoryTreeItem<TValue> rowItem)
                        && (isItemSelected != null
                            ? isItemSelected(rowItem) : selectedKeys.Contains(rowItem.Key)))
                        selected++;
                }
                string summary = row.Label + " (" + selected + "/" + total + ")";
                float indent = Mathf.Min(row.Depth * 11f, viewRect.width * 0.35f);
                Rect disclosureRect = new Rect(5f + indent, itemRect.y + 4f, 18f, 18f);
                bool expanded = expandForSearch || !state.CollapsedCategoryKeys.Contains(row.Key);

                if (row.HasChildren)
                {
                    Texture2D disclosureTexture = expanded ? TexButton.Collapse : TexButton.Reveal;
                    bool disclosureClicked =
                        Widgets.ButtonImage(disclosureRect, disclosureTexture, true, null);
                    if (!expandForSearch && disclosureClicked)
                    {
                        if (expanded)
                        {
                            state.SetCategoryExpanded(row.Key, false);
                            SoundDefOf.TabClose.PlayOneShotOnCamera(null);

                            // If a hidden descendant was active, select the collapsed
                            // parent so the item list remains consistent with the tree.
                            if (IsCategoryDescendant(rows, row.Key, state.SelectedCategoryKey))
                                state.SelectedCategoryKey = row.Key;
                        }
                        else
                        {
                            state.SetCategoryExpanded(row.Key, true);
                            SoundDefOf.TabOpen.PlayOneShotOnCamera(null);
                        }
                        state.CategoryScroll = Vector2.zero;
                        state.ItemScroll = Vector2.zero;
                    }
                }

                Rect labelRect = new Rect(disclosureRect.xMax, itemRect.y + 2f,
                    Mathf.Max(0f, itemRect.xMax - disclosureRect.xMax - 4f), 21f);
                Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, summary));
                if (Widgets.ButtonInvisible(labelRect))
                {
                    state.SelectedCategoryKey = row.Key;
                    state.ItemScroll = Vector2.zero;
                }
                TooltipHandler.TipRegion(itemRect, summary);
            }
            Widgets.EndScrollView();
        }

        private static bool IsCategoryDescendant(
            List<CategoryRow> rows, string ancestorKey, string candidateKey)
        {
            if (string.IsNullOrWhiteSpace(candidateKey)
                || string.Equals(ancestorKey, candidateKey, StringComparison.Ordinal))
                return false;

            int ancestorIndex = rows.FindIndex(row => row.Key == ancestorKey);
            if (ancestorIndex < 0)
                return false;

            int ancestorDepth = rows[ancestorIndex].Depth;
            for (int i = ancestorIndex + 1; i < rows.Count; i++)
            {
                // A flattened tree stores one subtree contiguously. Stop at the
                // next sibling/ancestor before considering deeper rows in another branch.
                if (rows[i].Depth <= ancestorDepth)
                    break;

                if (string.Equals(rows[i].Key, candidateKey, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private static void DrawNavigationRow<TValue>(
            Rect rect,
            string label,
            bool active,
            Action onClick,
            List<ModCategoryTreeItem<TValue>> items,
            ISet<string> selectedKeys,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected)
        {
            if (active) Widgets.DrawHighlightSelected(rect);
            else if (Mouse.IsOver(rect)) Widgets.DrawHighlight(rect);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int total = 0;
            int selected = 0;
            foreach (ModCategoryTreeItem<TValue> item in items)
            {
                if (item == null || !seen.Add(item.Key))
                    continue;
                total++;
                if (isItemSelected != null
                    ? isItemSelected(item) : selectedKeys.Contains(item.Key))
                    selected++;
            }
            string summary = label + " (" + selected + "/" + total + ")";
            Widgets.Label(new Rect(rect.x + 4f, rect.y + 2f, rect.width - 8f, rect.height - 4f),
                Text.ClampTextWithEllipsis(rect, summary));
            if (Widgets.ButtonInvisible(rect)) onClick?.Invoke();
            TooltipHandler.TipRegion(rect, summary);
        }

        private static void DrawItemColumn<TValue>(
            Rect rect,
            List<ModCategoryTreeItem<TValue>> items,
            ISet<string> selectedKeys,
            ModCategoryTreeState state,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected,
            Action<Rect, ModCategoryTreeItem<TValue>, bool, Action<bool>> drawItem,
            float itemRowHeight,
            Action<Rect> drawItemHeader,
            bool showBulkActions,
            bool showStatusFilterButtons,
            float itemGridMinCellWidth)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            string itemHeading = "LillyFramework_SelectionItems".Translate(items.Count);
            if (showStatusFilterButtons)
            {
                const float filterWidth = 190f;
                Widgets.Label(new Rect(inner.x, inner.y, Mathf.Max(0f, inner.width - filterWidth - 4f), 22f), itemHeading);
                DrawSelectionStatusFilters(new Rect(inner.xMax - filterWidth, inner.y, filterWidth, 22f), state);
            }
            else Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f), itemHeading);
            float y = inner.y + 24f;
            if (showBulkActions)
            {
                Rect actions = new Rect(inner.x, y, inner.width, 22f);
                const float actionWidth = 76f;
                List<ModCategoryTreeItem<TValue>> distinctItems = items
                    .GroupBy(item => item.Key, StringComparer.Ordinal).Select(group => group.First()).ToList();
                int selectedCount = distinctItems.Count(item => isItemSelected != null
                    ? isItemSelected(item) : selectedKeys.Contains(item.Key));
                Rect countRect = new Rect(actions.x, actions.y,
                    Mathf.Max(0f, actions.width - actionWidth * 2f - 6f), 22f);
                Widgets.Label(countRect, "LillyFramework_SelectionSummary".Translate(selectedCount, distinctItems.Count));
                Rect selectRect = new Rect(countRect.xMax + 3f, actions.y, actionWidth, 22f);
                if (Widgets.ButtonText(selectRect, "LillyFramework_SelectAll".Translate()))
                    SetAll(distinctItems, true, selectedKeys, isItemSelected, setItemSelected);
                Rect clearRect = new Rect(selectRect.xMax + 3f, actions.y, actionWidth, 22f);
                if (Widgets.ButtonText(clearRect, "LillyFramework_Clear".Translate()))
                    SetAll(distinctItems, false, selectedKeys, isItemSelected, setItemSelected);
                y += 25f;
            }

            float headerHeight = drawItemHeader == null ? 0f : 24f;
            if (drawItemHeader != null)
            {
                drawItemHeader(new Rect(inner.x, y, inner.width, 22f));
                y += headerHeight;
            }
            Rect listRect = new Rect(inner.x, y, inner.width,
                Mathf.Max(0f, inner.yMax - y));
            float safeRowHeight = Mathf.Max(1f, itemRowHeight);
            int count = items.Count;
            bool useGrid = itemGridMinCellWidth > 0f;
            const float tileGap = 5f;
            float viewWidth = Mathf.Max(0f, listRect.width - 16f);
            int columns = useGrid
                ? Mathf.Max(1, Mathf.FloorToInt(
                    (viewWidth + tileGap) / (Mathf.Max(1f, itemGridMinCellWidth) + tileGap)))
                : 1;
            float cellWidth = useGrid
                ? Mathf.Max(0f, (viewWidth - (columns - 1) * tileGap) / columns)
                : viewWidth;
            float rowStride = safeRowHeight + (useGrid ? tileGap : 0f);
            int rowCount = count == 0 ? 0 : Mathf.CeilToInt(count / (float)columns);
            float contentHeight = rowCount > 0
                ? rowCount * safeRowHeight + (rowCount - 1) * (useGrid ? tileGap : 0f)
                : 0f;
            Rect viewRect = new Rect(0f, 0f, viewWidth,
                Mathf.Max(listRect.height, contentHeight + 8f));
            Widgets.BeginScrollView(listRect, ref state.ItemScroll, viewRect);
            int firstRow = Mathf.Max(0, Mathf.FloorToInt(state.ItemScroll.y / rowStride));
            int lastRow = Mathf.Min(rowCount,
                Mathf.CeilToInt((state.ItemScroll.y + listRect.height) / rowStride) + 1);
            for (int rowIndex = firstRow; rowIndex < lastRow; rowIndex++)
            {
                int firstIndex = rowIndex * columns;
                int lastIndex = Mathf.Min(count, firstIndex + columns);
                for (int i = firstIndex; i < lastIndex; i++)
                {
                    ModCategoryTreeItem<TValue> item = items[i];
                    int column = i - firstIndex;
                    Rect row = new Rect(
                        column * (cellWidth + (useGrid ? tileGap : 0f)),
                        rowIndex * rowStride,
                        cellWidth,
                        safeRowHeight - 1f);
                    bool active = isItemSelected != null
                        ? isItemSelected(item) : selectedKeys.Contains(item.Key);
                    Action<bool> change = value =>
                        SetItem(item, value, selectedKeys, isItemSelected, setItemSelected);
                    if (drawItem != null)
                        drawItem(row, item, active, change);
                    else
                    {
                        bool next = active;
                        const float checkboxSize = 24f;
                        float checkboxY = row.y + Mathf.Max(0f, (row.height - checkboxSize) * 0.5f);
                        Widgets.Checkbox(new Vector2(row.x + 4f, checkboxY), ref next);
                        Rect labelRect = new Rect(
                            row.x + checkboxSize + 8f, row.y + 2f,
                            Mathf.Max(0f, row.width - checkboxSize - 16f), row.height - 4f);
                        string label = item.Label
                            + (item.IsMissing ? string.Empty : " [" + item.Key + "]");
                        Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, label));
                        if (next != active) change(next);
                    }

                    string tooltip = item.Label + "\n" + item.Key + "\n" + item.ModLabel;
                    if (item.CategoryKeys.Count > 0)
                        tooltip += "\n" + string.Join("\n", item.CategoryKeys);
                    TooltipHandler.TipRegion(row, tooltip);
                }
            }
            if (count == 0)
                Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

        private static void SetAll<TValue>(
            List<ModCategoryTreeItem<TValue>> items,
            bool selected,
            ISet<string> selectedKeys,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected)
        {
            foreach (ModCategoryTreeItem<TValue> item in items)
                SetItem(item, selected, selectedKeys, isItemSelected, setItemSelected);
        }

        private static void SetItem<TValue>(
            ModCategoryTreeItem<TValue> item,
            bool selected,
            ISet<string> selectedKeys,
            Func<ModCategoryTreeItem<TValue>, bool> isItemSelected,
            Action<ModCategoryTreeItem<TValue>, bool> setItemSelected)
        {
            if (selected) selectedKeys.Add(item.Key);
            else selectedKeys.Remove(item.Key);
            setItemSelected?.Invoke(item, selected);
        }

        private static bool Contains(string value, string search)
        {
            return !string.IsNullOrEmpty(value)
                && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
