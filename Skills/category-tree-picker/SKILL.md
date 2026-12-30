---
name: lilly-framework-category-tree-picker
description: Use the reusable Lilly Framework mod/category/item tree picker in independent RimWorld 1.7 windows, tabs, and settings editors.
---

# Reusable category tree picker

## Purpose and selection boundary

Use `Lilly.Framework.UI.ModCategoryTreeDrawer` when a window must browse and select Defs or other items through a parent/child category hierarchy. It is not limited to EquipmentSettingsWindow. The same implementation can be used by Mod Options windows, in-game windows, preset editors, recipe selectors, stat selectors, and other independent pickers.

This API provides navigation and presentation only. The calling mod owns the source item/category data, selected-key set or custom selection callbacks, ModSettings/save persistence, and the behavior of selected items.

Do not use this picker to simulate a real ThingFilter. When the edited model is a `ThingFilter`, use vanilla `Verse.ThingFilterUI.DoThingFilterConfigWindow` instead. That UI has ThingFilter-specific rules, parent multi-checkbox state, SpecialThingFilterDef handling and allow/disallow semantics.

## Public types

Namespace: `Lilly.Framework.UI`

- `ModCategoryTreeNode(key, label, parentKey = null)`: one category node. Keys must be stable and unique within the picker.
- `ModCategoryTreeItem<TValue>`: one selectable item with a stable key, label, mod key/name, value, category memberships, optional search values, and optional missing-state marker.
- `ModCategoryTreeState`: one independent window/picker state. Keep it as an instance field; do not use a static shared state.
- `ModCategoryTreeFactory.FromThingCategories(...)`: builds nodes from ThingCategoryDef and its ancestors, excluding vanilla Root from visible navigation.
- `ModCategoryTreeFactory.GetThingCategoryKeys(...)`: returns direct ThingCategoryDef membership keys.
- `ModCategoryTreeDrawer.DrawSearchAndFilter(...)`: draws the fixed-width search and All / Enabled / Disabled view filter.
- `ModCategoryTreeDrawer.Draw(...)`: draws mod / category / item navigation and delegates item-row drawing and selection when requested.

## Hierarchy, foldout and search behavior

`ModCategoryTreeNode.ParentKey` defines the tree. It is not a visual indentation hint: the drawer uses it to build parent/child rows and include descendant items when a parent is selected.

- Categories are expanded by default to preserve the existing picker layout.
- `ModCategoryTreeState.CollapsedCategoryKeys` stores stable keys explicitly collapsed in this picker.
- `SetCategoryExpanded(key, expanded)` changes one node. `IsCategoryExpanded(key)` checks its state.
- `SetAllCategoriesExpanded(categoryNodes, expanded)` expands or collapses all supplied nodes.
- Only nodes with children display the vanilla Reveal / Collapse disclosure arrow. Clicking the label selects that category; clicking the arrow changes only expansion state.
- Collapsing a parent does not change the selected item set. If a hidden descendant was the active category filter, the picker moves the active filter to the collapsed parent so the item list remains consistent.
- While search is active, matching category paths and their ancestors are temporarily shown even when a branch is collapsed. Clearing search restores the prior foldout state; search does not rewrite `CollapsedCategoryKeys`.
- Category collapse is a view state only. Selecting a parent continues to include items from all descendants, whether the branch is expanded or collapsed.

Example foldout controls from a Window event or host menu:

~~~csharp
pickerState.SetCategoryExpanded(categoryKey, expanded: false);
pickerState.SetAllCategoriesExpanded(categoryNodes, expanded: true);
~~~

Do not rebuild the tree with buttons for each level. The drawer uses text rows and selection highlights for navigation and the small disclosure-arrow pattern used by vanilla tree UI.

## Building data for a ThingDef picker

Keep the state and prepared lists on the Window or host instance. Create/cache source data once after Def loading, not during every GUI draw.

~~~csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Core;
using Lilly.Framework.UI;
using RimWorld;
using Verse;

private readonly ModCategoryTreeState categoryPickerState = new ModCategoryTreeState();
private readonly HashSet<string> selectedDefKeys =
    new HashSet<string>(StringComparer.Ordinal);

private List<ModCategoryTreeNode> categoryNodes;
private List<ModCategoryTreeItem<ThingDef>> pickerItems;

private void DrawCategoryPicker(Rect rect, IEnumerable<ThingDef> sourceDefs)
{
    if (categoryNodes == null)
    {
        categoryNodes = ModCategoryTreeFactory.FromThingCategories(
            DefDatabase<ThingCategoryDef>.AllDefsListForReading);
    }

    if (pickerItems == null)
    {
        pickerItems = sourceDefs.Where(def => def != null).Select(def =>
            new ModCategoryTreeItem<ThingDef>(
                DefIdentity.GetKey(def),
                def.LabelCap.ToString(),
                DefSelectionUtility.GetModGroupKey(def),
                DefSelectionUtility.GetModGroupLabel(def),
                def,
                ModCategoryTreeFactory.GetThingCategoryKeys(def.thingCategories)))
            .ToList();
    }

    ModCategoryTreeDrawer.DrawSearchAndFilter(
        new Rect(rect.x, rect.y, ModCategoryTreeDrawer.SearchAndFilterPreferredWidth, 24f),
        categoryPickerState);

    Rect treeRect = new Rect(rect.x, rect.y + 28f, rect.width, rect.height - 28f);
    ModCategoryTreeDrawer.Draw(
        treeRect, pickerItems, categoryNodes, selectedDefKeys, categoryPickerState);
}
~~~

## Layout options

`Draw` accepts the standard mod / category / item layout. Use `showModColumn: false` for a two-column category / item picker when mod navigation is not useful. The category column is omitted automatically when source items have no category memberships.

Other useful parameters include:
- `itemGridMinCellWidth`: when greater than zero, lays item cells out as a responsive tile grid. The drawer calculates the number of columns from the available item-column width and this minimum width. `itemRowHeight` becomes the tile height in this mode; use `drawItem` to render an icon tile and its own selection controls. A value of zero (the default) keeps the existing one-item-per-row layout.
- `showBulkActions`: show or hide select-visible / clear-visible actions.
- `showMissingItems`: keep saved items that no longer resolve in a separate Missing group.
- `drawItem`: provide a custom row/tile renderer, including checkbox layout, icon tiles or domain-specific fields.
- `isItemSelected` and `setItemSelected`: bind selection to a host-owned model instead of the default key set.
- `itemRowHeight` and `drawItemHeader`: control custom item-column layout.

Bulk selection is scoped to the final visible item list. It does not silently select items hidden by search, mode or category filters. Make global selection a separate command if the host needs it.

## Cache and state lifetime

- Reuse the same `List<ModCategoryTreeNode>` and `List<ModCategoryTreeItem<TValue>>` instances between draws to enable ordering and hierarchy caches.
- After mutating a reused list in place, call `categoryPickerState.InvalidateDataCache()`. Passing a new List instance automatically causes the drawer to rebuild its caches.
- Keep one `ModCategoryTreeState` per independent picker. Search, selected mode/category, scroll positions and collapsed categories are not static.
- The drawer does not serialize selected keys or picker state. Persist selections in the calling mod's ModSettings or save data. Persist collapsed categories only when the host explicitly wants that behavior; otherwise the per-window state is transient.
- Do not reset selected keys when search, mod, category, selection-state filter or foldout visibility changes.

## Verification

Check nested ThingCategoryDef paths and user-defined ParentKey hierarchies, multiple category memberships, parent navigation including descendants, expansion/collapse without selection loss, selected-descendant fallback after collapsing a parent, search's temporary ancestor expansion and restoration, independent state between two windows, two-column mode, long labels, empty results, uncategorized/missing items, large lists and independent column scrolling.

A successful compile is not proof of in-game UI behavior. Record Release build, game load, UI interaction and save/load verification separately.


## Large-list rendering performance

- `Draw(..., showNavigationCounts: false)` disables per-frame selection totals in the mod and category navigation columns. Use this option for large datasets when live per-group counts are not required. This avoids rescanning every item for each visible navigation row during every GUI pass.
- The item column already uses scroll-window virtualization and draws only rows intersecting the visible item viewport. Keep the input lists as stable Window fields and call `InvalidateDataCache()` only when those lists are actually rebuilt or mutated.
- Avoid creating a copy of the full visible item list every GUI pass. Enumerate the cached visible list directly when a bulk operation is clicked.
