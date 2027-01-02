[AI Work Guide](AI_WORK_GUIDE.md) | [Shared development rules](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[한국어](README.ko.md) | [API skill guides](Skills/README.md) | [Consumer integration guide](Skills/INTEGRATION_GUIDE.md) | [Consumer API usage registry](Consumers/README.md)

# Lilly Framework

Lilly Framework provides reusable equipment and apparel settings UI and application code for RimWorld 1.7 mods.

It also provides a shared editor for consumer-owned category, group, and tag labels. `FrameworkLabelEditorWindow` and `FrameworkColorPickerWindow` use RimWorld's native circular HSV color wheel, brightness control, preset palette, and RGB hex input. The consumer callback owns duplicate-name validation and persistence. `FrameworkLabelWidgets.DrawLabel` automatically selects a black or white foreground from background luminance. See the [label editing API skill](Skills/label-editing/SKILL.md).

## Features

- Shared Stat Base / Factor / Offset editor with Keep Original, Set Value, and Remove Original modes per StatDef.
- Selectors for ThingCategoryDef, Trade Tags, Apparel Tags, BodyPartGroupDef, and ApparelLayerDef.
- Fixed crafting materials and counts, StuffCategory, Stuff count, product count, and work amount.
- Recipe worktable modes: Keep Original, Add, Replace, and None.
- Melee and ranged weapon setting controls.
- Optional custom ApparelLayerDef registration and per-Def draw-order overrides. Before worn-apparel sorting, unresolved layer references left by mod changes are removed and malformed apparel Defs use a null-safe comparer.
- Custom head-attached render-node routing and configurable patterns are owned by Lilly Apparel Layer Manager. Framework provides the EquipmentApparelLayerManager runtime layer-registration API and retains EquipmentApparelLayerUtility as a legacy compatibility classifier.
- Per-list All / Enabled / Disabled filters and mod-grouped search. Stats and RecipeWorktables show All / Checked / Unchecked buttons beside the item heading. Apply modes and search/filter controls use compact fixed-width tool groups rather than expanding to fill the row. ModCategoryTreeDrawer renders mod / category / item columns with independent vertical scroll areas and no enclosing common-tab scroll view. Selecting a parent includes all descendant categories. Lists without category metadata automatically omit the category column; unavailable saved entries remain visible in the unfiltered view.
- The shared target picker saves selection state per game save. Its top-level Select All and Clear All actions always affect every host target regardless of search, mod, or category filters; group and tile controls remain scoped. Reopening the window restores cleared and selected Defs; newly added Defs inherit the initial select-all behavior.
- Copy current tab, paste current tab, save current tab, load current tab, preset assignment, and apply actions share a common footer toolbar. They use one horizontal row when enough width is available and fall back to two rows in narrower windows. Modify hosts that support cancellation expose a Cancel Apply action that restores original runtime Def snapshots while preserving profile and preset values; it only covers targets whose snapshots are still held in the current runtime session. Right-click any tab to open a checkbox list for selecting which common tabs participate in batch application; no per-tab Include/Exclude button is shown. Current-tab snapshots are the single UI path for saving and restoring common-tab settings. No per-list Save/Load controls are shown inside ThingCategory, Trade Tags, Apparel Tags, Body Parts, Stuff Categories, Apparel Layers, Stats, or Crafting Materials. Legacy list-template data and APIs remain available for compatibility but are not duplicated in the common-tab UI. Tab templates and target selection use per-save storage. The current-tab load menu lists this mod's templates directly alongside one entry per other mod that has saved the same tab. Hovering a source mod opens its submenu of that mod's saved templates; the source mod name and PackageId are shown, and loading copies only the current tab.
- Independent apply inclusion per common settings tab. The right-click tab checklist writes changes to the existing DisabledTabIds profile data. Host-owned custom tabs can register an optional apply callback and use the same footer's Apply Current Tab action. Buttons, toggles, filters, labels, and input fields use fixed widths; long labels and explanations are clipped or shortened with full information in tooltips. Search uses a compact fixed-width Search label / input / filter group instead of filling an entire row. Mode buttons and value inputs share a row whenever they fit. Applying the current tab preserves changes previously applied by other tabs; applying enabled tabs rebuilds the result from only included tabs and restores excluded settings to their originals. Existing profiles default to all tabs checked.
- Preset categories, multiple presets, default preset, and per-Def assignments.
- PackageId-scoped XML backup and restore.
- Comparison Def values for Base / Factor / Offset.
- Hierarchical ThingCategory filtering for crafting materials.
- Bulk worktable registration for implied recipes and existing explicit RecipeDefs.
- Label suffix and optional ApparelAppearance settings. Apparel appearance checkbox changes are written to the host ModSettings immediately.
- In-place Modify applier with runtime original-state snapshots.
- Optional ThingDef Clone create/update service.
- Shared StatFactor, apparel layer sorting, and base-body visibility Harmony patches.
- Shared Def identity keys and migration of legacy defName-only selections.
- Expandable, scrollable title-screen and in-game menu buttons with public registration APIs for consumer mods. The in-game menu includes a built-in Mod Settings button immediately after vanilla Options; it opens the Mods category in the game options dialog.
- A shared favorites-shortcut panel to the left of the in-game menu options. Consumer mods register stable IDs, translated labels, click actions, visibility/enabled predicates, and a default favorite choice. Users select displayed shortcuts in manage mode; choices are saved by the Framework and retained while a consumer mod is not loaded.


## Main-menu button extension API

`Lilly.Framework.UI.MainMenuButtonRegistry` is the single shared API for the title-menu button column. Consumer mods register actions; the Framework owns merging the primary option list, insertion order, button dimensions, column width, official-links column position, and scrolling. Consumers should not create competing `MainMenuDrawer` or `OptionListingUtility` patches just to draw another title-menu button.

- The primary column defaults to 230 px and contains both vanilla options and Framework-registered buttons.
- The title-menu control area keeps its original top position and initially expands downward by up to 110 px. If the full option list needs more room, the viewport grows into the remaining screen space; if the content still exceeds the screen height, it uses vertical scrolling. The official-links column moves with the primary column.
- Vanilla buttons use the same 0.85x scale as Framework-registered buttons. Registered buttons follow vanilla `ListableOption`'s 45 px minimum height and measured wrapped-label height, so a one-line button renders at about 38.25 px. Option spacing is also restored to the vanilla 7 px.
- The vanilla title-menu list is also placed in the Framework vertical scroll view when it exceeds the available screen height, even when no consumer mod has registered an extra button.
- `Register` appends after vanilla options. `RegisterBefore` and `RegisterAfter` insert immediately before or after the first option matching their target. Pass a translation key such as `"Mods"` (preferred); the Framework resolves it against the active language when the menu list is built. Use `RegisterAfter("Mods", ...)` to place a button directly below Mods.
- Pass translation keys directly for button labels and tooltips; do not call `.Translate()` during registration. The Framework resolves them at draw time so a key cannot be cached before language data is ready.
- Multiple buttons targeting the same option keep ascending `order`, followed by registration sequence.

Example:

```csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        MainMenuButtonRegistry.RegisterAfter(
            "Mods",
            id: "MyMod.OpenDashboard",
            label: "My Mod",
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            order: 100);
    }
}
```

- `Register(MainMenuButton)` and `Register(id, label, action, ...)` append after the vanilla primary options.
- `RegisterBefore(targetButtonLabel, MainMenuButton)` and its convenience overload insert before the first matching option. `RegisterAfter` has matching overloads that insert after the first matching option. A translation key is translated at insertion time, so registrations created before menu translations are ready still match the active language. Already-localized labels are also accepted. If the resolved target is genuinely absent, the button is appended and a diagnostic warning is logged once instead of silently dropping it.
- `order` only sorts Framework registrations; it does not reorder vanilla options.
- `isVisible` and `isEnabled` callbacks may run repeatedly during GUI drawing, so keep them fast and side-effect-free.
- `Unregister(id)` removes a registration. Registering the same ID replaces the previous entry.
- Shared layout can be configured with `ColumnWidth`, `VanillaButtonHeightScale`, `RegisteredButtonHeight`, `OptionSpacing`, and `BottomExpansion`. `TopExpansion` remains as a legacy compatibility alias and now controls downward expansion.
- Mods that append options to the existing primary list are automatically included in the same scroll view. A mod that replaces the list and draws a custom renderer should call `MainMenuButtonRegistry.InsertRegisteredButtons(options)` immediately before drawing. The Framework cannot preserve entries for a renderer that discards the shared list and does not call this integration API.

In-game verification should cover vanilla button order, options added by other mods, multiple registrations targeting one option, button actions, scrolling, and combinations with other title-menu renderers. A successful CI build is not proof of in-game UI compatibility.

## In-game menu button extension API

`Lilly.Framework.UI.InGameMenuButtonRegistry` adds consumer-mod buttons to the menu opened from the in-game Main Menu button while a game is running (Save, Options, return-to-menu actions, and related entries). It is independent from the title-screen `MainMenuButtonRegistry`. The Framework merges consumer registrations into the vanilla option list, expands the menu column and visible list height, and provides scrolling when the available space is exceeded. Consumers decide which actions to register; the vanilla Options action is not replaced.

- The default menu column width is 280 px and acts as a minimum. It automatically widens to fit the widest visible registered label (up to 640 px or the current screen width minus margins), expanding left while preserving its right edge.
- Vanilla and Framework-registered buttons use the same 45 px minimum base height and 0.85x scale (about 38.25 px for a one-line row). Registered button height does not vary with label length, and the 7 px option spacing matches vanilla.
- The Framework resizes the actual `MainTabWindow_Menu` parent window, not only the inner option list. The window remains anchored to the bottom-right, so added width extends left and added height extends upward. It receives 120 px of base extra height; `ExpandUpwardForRegisteredButtons` (true by default) reserves additional parent-window height equal to visible registered rows. Vanilla `MainTabWindow.InitialSize` clamps the result to the screen.
- The expanded window content becomes the option-list viewport. Entries beyond `MaximumVisibleHeight` (720 px by default) remain accessible through vertical scrolling. The same parent-window and scrolling behavior applies when no consumer button is registered.
- `Register` appends after vanilla options; `RegisterBefore` and `RegisterAfter` insert immediately before or after the first option whose displayed label matches the target. Pass the target translation key directly, for example `RegisterAfter("Options", ...)`; the Framework resolves it when the option list is assembled.
- Pass translation keys directly for button labels and tooltips; do not call `.Translate()` during registration. The Framework resolves them at draw time, after language data is ready.
- Registering the same ID replaces the previous entry; `Unregister(id)` removes it. A missing target is appended and logged once.
- Visibility and enabled predicates can be called repeatedly during GUI drawing, so keep them fast and side-effect-free.

Example:

```csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        InGameMenuButtonRegistry.RegisterAfter(
            "Options".Translate().ToString(),
            id: "MyMod.OpenDashboard",
            label: "My Mod",
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            tooltip: "Open the My Mod dashboard.",
            order: 100);
    }
}
```

A mod that replaces the vanilla in-game menu renderer must call `InGameMenuButtonRegistry.InsertRegisteredButtons(options)` after building its final option list and immediately before drawing it. Call this only for the actual in-game primary menu list, not title-screen, settings, or language-selector lists. Custom renderers own their column width and scrolling layout.

RimWorld 1.7 runtime verification should cover preservation of vanilla Save / Options / exit actions, merging of options from other mods, insertion order, menu expansion, scrolling, button actions, and interactions with other `MainMenuDrawer` patches. CI compilation alone is not in-game UI verification.

## Reusable mod and hierarchical category picker

`Lilly.Framework.UI.ModCategoryTreeDrawer` is reusable outside EquipmentSettingsWindow, including Mod Options, in-game Windows, preset editors, recipe selectors and stat selectors. Its standard layout contains mod / hierarchical category / item columns. Category branches use vanilla-style Reveal / Collapse disclosure arrows. Selecting a parent category includes all descendant items regardless of whether its branch is expanded.

- `ModCategoryTreeState` stores search text, All/Enabled/Disabled filter, selected mod/category, per-column scroll positions, and collapsed category keys. Keep one state instance per independent picker/window. The default state keeps all branches expanded; only keys in `CollapsedCategoryKeys` are collapsed. Reusing the same `List` instances for source items and categories enables cached ordering, category lookup, and default navigation data; call `InvalidateDataCache()` after mutating a reused list in place.
- `ModCategoryTreeNode` defines a category by `Key`, `Label`, and `ParentKey`.
- `ModCategoryTreeItem<T>` supplies the stable item key, label, mod key/name, value, and category memberships.
- `ModCategoryTreeFactory.FromThingCategories` builds nodes from ThingCategoryDef and its ancestors.
- `ModCategoryTreeFactory.GetThingCategoryKeys` returns direct ThingCategoryDef membership keys for a ThingDef.
- `ModCategoryTreeDrawer.DrawSearchAndFilter` draws the search field and All/Enabled/Disabled filter in a fixed-width group. Its preferred width is `SearchAndFilterPreferredWidth = 368f`; search-only rows use `SearchOnlyPreferredWidth = 300f`.
- `ModCategoryTreeDrawer.Draw` draws the three columns, group selection counts, bulk actions scoped to visible items, and default or custom item rows. Pass `showModColumn: false` for a category / item two-column picker.\n- `ModCategoryTreeState.SetCategoryExpanded` / `IsCategoryExpanded` read or change one node. `SetAllCategoriesExpanded(categoryNodes, expanded)` expands or collapses the supplied tree.

Example:

~~~csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Core;
using Lilly.Framework.UI;
using RimWorld;
using Verse;

// Keep these as Window fields; cache Def data rather than rebuilding it every frame.
private readonly ModCategoryTreeState pickerState = new ModCategoryTreeState();
private readonly HashSet<string> selectedKeys =
    new HashSet<string>(StringComparer.Ordinal);
private List<ModCategoryTreeNode> cachedNodes;
private List<ModCategoryTreeItem<ThingDef>> cachedItems;

private void DrawPicker(Rect searchRect, Rect itemRect)
{
    cachedNodes ??= ModCategoryTreeFactory.FromThingCategories(
        DefDatabase<ThingCategoryDef>.AllDefsListForReading);

    cachedItems ??= defs.Select(def =>
    new ModCategoryTreeItem<ThingDef>(
        DefIdentity.GetKey(def), def.LabelCap.ToString(),
        DefSelectionUtility.GetModGroupKey(def),
        DefSelectionUtility.GetModGroupLabel(def),
        def,
        ModCategoryTreeFactory.GetThingCategoryKeys(def.thingCategories)))
        .ToList();

    ModCategoryTreeDrawer.DrawSearchAndFilter(searchRect, pickerState);
    ModCategoryTreeDrawer.Draw(itemRect, cachedItems, cachedNodes, selectedKeys, pickerState);
}
~~~

The calling mod owns the item source, selected-key set, and persistence. Other category systems can supply their own `ModCategoryTreeNode` hierarchy. During search, matching category paths and ancestors are temporarily revealed; clearing search restores the previous collapsed state. Collapsing is visual only and does not change descendant membership. The category column is omitted automatically when items have no category memberships. Use vanilla `ThingFilterUI.DoThingFilterConfigWindow` for actual ThingFilter editing rather than simulating a ThingFilter with this picker.

## Shared Def identity

`Lilly.Framework.Core.DefIdentity` provides stable identities for Def references that may have the same DefName in different mods.

- `GetKey(def)` returns a key in the form `packageid|DefName`, with a lowercase PackageId and `core` as the fallback when no PackageId is available.
- `Matches(savedKeys, def)` accepts both canonical keys and legacy DefName-only values.
- `Resolve(loadedDefs, savedKey)` returns a Def only when the key identifies exactly one loaded Def. An ambiguous legacy DefName returns `null` rather than selecting an arbitrary mod.
- `ResolveAll(loadedDefs, savedKey)` resolves a PackageId key to its exact Def and returns every match for a legacy DefName.
- `MigrateLegacyKeys(selectedKeys, loadedDefs)` expands a selected legacy DefName to the canonical keys of every currently loaded Def with that name. Unmatched legacy values are retained.

Example:

```csharp
using Lilly.Framework.Core;

string key = DefIdentity.GetKey(recipe);
bool selected = DefIdentity.Matches(savedKeys, recipe);
RecipeDef resolved = DefIdentity.Resolve(
    DefDatabase<RecipeDef>.AllDefsListForReading, savedKey);
IReadOnlyList<RecipeDef> ambiguousMatches = DefIdentity.ResolveAll(
    DefDatabase<RecipeDef>.AllDefsListForReading, legacyDefName);
int migrated = DefIdentity.MigrateLegacyKeys(
    selectedKeys,
    DefDatabase<RecipeDef>.AllDefsListForReading);
```

When multiple loaded mods define the same DefName, migration adds one PackageId-qualified key per matching Def. A legacy value with no currently loaded match is preserved so it is not silently discarded.

## Shared Def list filtering

`Lilly.Framework.Core.DefSelectionUtility` provides reusable search, ordering, selection-state filtering, and mod grouping for Def pickers.

- `FilterAndSort<TDef>` searches localized labels, DefName, mod name, and PackageId; applies All / Selected / Unselected filters; and sorts by mod and display label.
- `GroupByMod<TDef>` returns read-only groups keyed by PackageId.
- `GetModGroupKey` / `GetModGroupLabel` provide stable group identities and display labels.
- `MatchesSearch<TDef>` combines the standard search fields with optional host-provided values.
- `GetSelectionSummary<TDef>` reports a Def group as fully selected, partially selected, or unselected, with counts. This is separate from whether the mod/category row is the active UI filter.
- `GetWorkTables` / `IsWorkTable` identify actual worktables through `ThingDef.IsWorkTable`. An optional flag also requires at least one entry in `AllRecipes`.
- `SetSelectionForVisible<TDef>` applies a bulk select/deselect operation only to the final visible list. It first migrates legacy keys against the complete source set, so same-named Defs hidden by current filters are not accidentally affected.

Selection filters use `DefIdentity`, so canonical PackageId keys and legacy DefName-only values are both recognized.

```csharp
List<ThingDef> workTables = DefSelectionUtility.GetWorkTables(
    DefDatabase<ThingDef>.AllDefsListForReading,
    requireAtLeastOneRecipe: true);

List<ThingDef> visible = DefSelectionUtility.FilterAndSort(
    workTables, searchText, selectedDefKeys, DefSelectionFilter.Unselected);

int changed = DefSelectionUtility.SetSelectionForVisible(
    workTables, visible, selectedDefKeys, selected: true); // select visible entries only

DefSelectionSummary modState =
    DefSelectionUtility.GetSelectionSummary(modGroup.Definitions, selectedDefKeys);
DefSelectionSummary categoryState =
    DefSelectionUtility.GetSelectionSummary(categoryRecipes, selectedDefKeys);
// State: None / Partial / All — use these for checked / mixed-selection indicators
```

Mod-level select-all and visible-list select-all are separate operations. In a mod/category picker, render this selection state separately from the active-filter highlight so the two meanings are visually distinct. Pass the final list after applying search, mod, category, and selection-state filters to `SetSelectionForVisible`. Do not pass the full unfiltered list as visibleDefinitions.

## Omitting common tabs

Hosts choose common tabs through the EquipmentSettingsFeatures flags. A feature not enabled is removed from the tab bar and its saved values are not applied to Defs. Re-enabling the feature makes the saved values available again.

When enabled, TargetPicker adds a dedicated **Targets** tab to the shared settings window. The host-provided target list remains fully visible to the editor when the feature is disabled.

The shared `EquipmentSettingsWindow` target picker uses four columns: **mods / ThingCategoryDef categories / target item grid / covered parts**. Each column has an independent scroll area. Covered parts are read from each Def's `ApparelProperties.bodyPartGroups`; weapons and non-apparel candidates without coverage groups appear under a separate group. Group checkboxes show None / Partial / All selection state. The target-item column has the same Framework **All / Checked / Unchecked** status filters used by other selection lists. Each item tile shows a left-side checkbox beside its label. Candidates that the host marks as required remain checked and cannot be cleared.

## Shared list navigation and selection-state filters

In addition to the TargetPicker, common settings tabs use per-list selection-state filters. The button beside each list's search field cycles through **All → Enabled → Disabled**. Changing this view filter does not modify the profile; the item controls remain responsible for changing saved values. Stat item names display only the localized label on one line; the DefName remains available in the item's tooltip.

Crafting materials, Stats, ThingCategoryDefs, recipe worktables, Trade Tags, and Apparel Tags use mod / category / item columns when category metadata is available. Trade Tag and Apparel Tag category groups are formed from the union of ThingCategory hierarchies belonging to ThingDefs that carry the tag.

Lists without a corresponding ThingCategory hierarchy, such as StuffCategoryDefs, BodyPartGroups, and ApparelLayers, use mod / item columns. A StatDef is considered Enabled when at least one of its Base / Factor / Offset entries uses a mode other than KeepOriginal. Other selectable lists are considered Enabled when their key is present in the profile.

Mod and category rows narrow the item list and show the selected count for that group. Host-owned custom tabs are not rewritten automatically; their UI and filters remain the host's responsibility.

## Inserting host-owned tabs

A host may return multiple EquipmentSettingsTab objects.

- First: before all common tabs.
- Before: before a selected common tab.
- After: after a selected common tab.
- Last: after all common tabs.

Use a host-specific package identifier in custom tab IDs to avoid collisions. Each custom tab can provide a drawing callback and a visibility predicate. A separate constructor overload accepts an optional apply callback while preserving the original constructor signature for already-compiled consumers. When the user selects Apply Current Tab, the Framework invokes the custom tab's apply callback and then calls the host's WriteSettings. The batch Apply Enabled Tabs action and its right-click checklist continue to operate on common settings tabs only. Anchors are resolved against the full common-tab order even when the anchor tab is hidden.

## Integrating a host mod

Reference Lilly.Framework.dll and declare a required Lilly.Framework dependency in About.xml. Store EquipmentSettingsProfile inside the host's own ModSettings or preset model.

Example Modify host:

~~~csharp
public sealed class ClothesSettingsHost : EquipmentSettingsHostBase
{
    private readonly LillyClothesMod mod;

    public ClothesSettingsHost(LillyClothesMod mod) => this.mod = mod;

    public override string WindowTitle => "Lilly Clothes";
    public override ModContentPack Content => mod.Content;
    public override EquipmentSettingsProfile Profile => mod.Settings.EquipmentProfile;

    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.Stats
        | EquipmentSettingsFeatures.CraftingMaterials
        | EquipmentSettingsFeatures.CraftingOptions
        | EquipmentSettingsFeatures.RecipeWorktables
        | EquipmentSettingsFeatures.ApparelTags
        | EquipmentSettingsFeatures.BodyParts
        | EquipmentSettingsFeatures.ApparelLayers
        | EquipmentSettingsFeatures.TargetPicker;

    public override IEnumerable<ThingDef> GetTargets() =>
        DefDatabase<ThingDef>.AllDefsListForReading.Where(
            def => def != null && def.apparel != null && def.modContentPack == Content);

    public override IEnumerable<EquipmentSettingsTab> GetCustomTabs()
    {
        yield return new EquipmentSettingsTab(
            "Lilly.Clothes.Visuals",
            "Apparel Visuals",
            DrawVisualSettings,
            EquipmentSettingsTabPlacement.Before,
            EquipmentSettingsTabIds.Stats);
    }

    public override void WriteSettings() => mod.WriteSettings();
}
~~~

Open the window:

~~~csharp
Find.WindowStack.Add(new EquipmentSettingsWindow(host));
~~~

EquipmentSettingsHostBase.ApplyTargets captures each ThingDef's original state on first apply. On later applies it restores that snapshot before applying the shared profile, avoiding cumulative changes. Snapshots are runtime-only and are not persistent backups across game restarts.

## Clone-mode integration

A clone-oriented host such as EDP should override IEquipmentSettingsHost.ApplyTargets rather than using the default EquipmentSettingsHostBase implementation. The host clones the original ThingDef and registers it, then applies shared settings by calling EquipmentSettingsApplier.Apply(clone, Profile, Content, false, EnabledFeatures).

Clone ownership, shortHash assignment, graphic data/cache cloning, generated-Def collision checks, explicit RecipeDef generation/update, and stale generated-Def policy remain host-specific responsibilities. The current framework applier synchronizes existing implied recipes but does not provide a general explicit RecipeDef cloning/deletion engine equivalent to EDP.

## Saved data

EquipmentSettingsProfile implements IExposable. Definition references are stored as defName strings, so saved choices are not erased when a supplying mod is temporarily unavailable. The UI displays unresolved entries as missing values. Disabling a tab or feature does not remove the profile data.

The host owns serialization:

~~~csharp
Scribe_Deep.Look(ref equipmentProfile, "equipmentProfile");
if (Scribe.mode == LoadSaveMode.PostLoadInit)
{
    equipmentProfile ??= new EquipmentSettingsProfile();
    equipmentProfile.EnsureDefaults();
}
~~~


## Individual preset file storage API

`Lilly.Framework.Application.PresetStorageUtility` stores any host-owned `IExposable` model as a named XML preset. It does not accept or require a target `ThingDef`, so it can persist tab settings and global preset-editor selections even when no target Def is selected or the setting has no target Def at all.

- `GetPresetNames(packageId, collectionName)`: list saved names in a collection.
- `Exists(packageId, collectionName, presetName)`: check whether a preset file exists.
- `Save<T>(packageId, collectionName, name, preset, overwrite)`: save an `IExposable` model. Existing files are protected by default; replacement must be explicit. Serialization is written to a temporary file before moving into place.
- `Load<T>(packageId, collectionName, name)`: load into a new instance. The model's `ExposeData` / `PostLoadInit` remains responsible for defaults and schema migrations.
- `Rename` / `Delete`: rename or remove a preset inside the same collection.

Files are stored at `Config/LillyFramework/<PackageId>/Presets/<CollectionName>/<PresetName>.xml`. PackageId and collection paths isolate different host mods and allow tabs and global presets to use separate collections. The host retains ownership of UI, preset-list state, target selection, and when the loaded data is applied. Call the API from RimWorld's main-thread Scribe flow.

Example — save tab selection data without a target Def:

```csharp
string packageId = mod.Content.PackageId;
string collection = "Tab_" + tabId;

// Capture only this tab into an independent snapshot.
EquipmentSettingsProfile snapshot = profile.CreateTabSnapshot(tabId);
PresetStorageUtility.Save(packageId, collection, presetName, snapshot);

// Load from a preset editor with no target Def selected.
EquipmentSettingsProfile loaded =
    PresetStorageUtility.Load<EquipmentSettingsProfile>(
        packageId, collection, presetName);
profile.CopyTabFrom(loaded, tabId);
mod.WriteSettings();
```

`EquipmentSettingsBackupManager` backs up the complete ModSettings / preset library, while `PresetStorageUtility` stores individual named presets. They serve different storage scopes.

## Preset libraries and shared templates

Existing hosts that use a single EquipmentSettingsProfile can keep the original API. Hosts that need different settings per target can opt into EquipmentSettingsPresetHostBase and EquipmentPresetLibrary.

- User-defined categories and multiple presets with create, duplicate, and delete operations.
- Store and search preset names and descriptions together.
- Default preset and active editing preset.
- Per-target preset assignment using PackageId|DefName keys, avoiding collisions between mods that contain the same DefName.
- Assigning the selected targets to the active preset in one action.
- Shared tab templates plus legacy tag/Def list, crafting-cost, and common-stat template storage models/APIs. The common settings UI exposes current-tab Save/Load only; legacy list-template data remains for compatibility and is not shown as duplicate per-list controls. The load menu also discovers same-tab templates saved by other mods in the current save. Each source mod is a hover-opened submenu, and loading changes only the currently selected tab.
- XML backup and restore for the full preset library and shared templates under Config/LillyFramework/<PackageId>/.

Example preset host:

~~~csharp
public sealed class MyEquipmentHost : EquipmentSettingsPresetHostBase
{
    private readonly MyMod mod;

    public override string WindowTitle => "My Equipment";
    public override ModContentPack Content => mod.Content;
    public override EquipmentPresetLibrary PresetLibrary => mod.Settings.PresetLibrary;

    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.Stats
        | EquipmentSettingsFeatures.CraftingMaterials
        | EquipmentSettingsFeatures.CraftingOptions
        | EquipmentSettingsFeatures.RecipeWorktables
        | EquipmentSettingsFeatures.TargetPicker;

    public override IEnumerable<ThingDef> GetTargets() =>
        DefDatabase<ThingDef>.AllDefsListForReading.Where(
            def => def != null && def.modContentPack == Content && (def.IsApparel || def.IsWeapon));

    public override void WriteSettings() => mod.WriteSettings();
}
~~~

Store PresetLibrary in the host's own ModSettings using Scribe_Deep.Look. Existing single-profile hosts do not need to migrate to this API. The preset host resolves each target's assigned profile when applying changes and uses the default preset for unassigned targets.

## Clone and recipe utilities

EquipmentDefCloneService.CreateAndApply copies the source ThingDef's graphic/icon references, major mutable lists, ApparelProperties, RecipeMakerProperties, and framework extensions, registers a new ThingDef, then applies the selected common settings. With updateExisting: true, it updates only a generated ThingDef owned by the same ContentPack. It never overwrites an unrelated Def with a colliding DefName.

~~~csharp
EquipmentDefCloneResult result = EquipmentDefCloneService.CreateAndApply(
    source,
    "MyMod_Custom_" + source.defName,
    source.label + " Custom",
    Content,
    profile,
    features,
    synchronizeImpliedRecipes: true,
    explicitRecipeHandler: SyncExplicitRecipes,
    updateExisting: true);
~~~

Creation, cloning, and deletion policy for standalone RecipeDef objects, as well as preservation behavior when source Defs disappear, remains host-specific. The framework provides worktable registration and cache synchronization for existing implied and explicit recipes.

- EquipmentRecipeUtilities.RegisterImpliedRecipes(...) adds or replaces worktable users on recipes generated from ThingDef.recipeMaker.
- EquipmentRecipeUtilities.RegisterExplicitRecipes(...) adds or replaces recipeUsers on a supplied set of existing RecipeDefs.
- WorkGiverDef.fixedBillGiverDefs controls pawn work scheduling separately from recipe visibility. Hosts must patch or define the appropriate WorkGiverDef when the worktable should be used by automatic pawn work.

## New Bill repeat-default API

The framework provides the implemented **Lilly.Framework.Bills** API for repeat defaults on newly created production Bills: RepeatCount, TargetCount, and Forever. Hosts register an IBillDefaultsProvider that supplies recipe-specific rules and workbench fallback rules. Recipe rules from all providers are evaluated before any workbench rule.

Only Bills created through the standard BillUtility.MakeNewBill path are marked and processed once when added to BillStack. Existing Bills and Clipboard clones are not changed automatically. Preset UI, rule persistence and ordering, and Def selection remain host responsibilities. See the [Bill defaults skill guide](Skills/bill-defaults/SKILL.md) for integration examples and limitations.

This is separate from EquipmentRecipeUtilities worktable recipeUsers registration and WorkGiverDef.fixedBillGiverDefs pawn work scheduling.

## Apparel appearance

Hosts that enable EquipmentSettingsFeatures.ApparelAppearance show the optional Apparel Appearance tab.

- Remove only CompColorable from the existing ThingDef.comps list. Modify snapshots preserve and restore the original list.
- Add a Def extension that hides the base body while the apparel is worn, except for Overhead / EyeCover-only apparel.
- Override recipeMaker.useIngredientsForColor to control whether ingredient colors pass to the finished product. This setting is separate from Stuff counts and StuffCategory rules.

## Limitations and cautions

- The Clone service copies a ThingDef and major graphic/settings data, but it does not replace every mod-specific field or EDP's complete explicit RecipeDef lifecycle policy.
- Modify snapshots are runtime-memory only. Hosts requiring restoration across game or process restarts need their own persisted snapshot strategy.
- Hosts must strictly scope target lists, especially when modifying other mods' Defs.
- Creation / cloning / deletion of standalone RecipeDefs must be supplied by the host's explicitRecipeHandler callback.
- Framework Harmony patches register when the framework assembly loads. They do nothing for Defs without the corresponding extension.
- Calculation order with other Harmony patches on StatWorker requires in-game compatibility testing.
- EDP/Clothes migration, existing ModSettings data migration, save compatibility, actual game loading, UI interaction, and bulk-application testing remain separate validation tasks.

## Build

Run Build.bat from the repository root. A RimWorld 1.7 installation requires .NET SDK 10 or newer, Assembly-CSharp.dll, UnityStubs.dll, and the RimWorld 1.7 Harmony 3.0 assembly. GitHub Actions builds Release using the RimWorldModBase reference DLLs and commits a changed Assemblies/Lilly.Framework.dll with an About version and CHANGELOG patch matching the cumulative commit count.

## Development status

The framework now includes common profiles and preset libraries, shared templates and backups, Modify and Clone utilities, recipe worktable utilities, and optional ApparelAppearance settings. Actual RimWorld loading, UI interaction, bulk target application, and consuming-mod migration still require validation.

[Copyright and License]
Copyright holder: Copyright (C) 2026 Lilly
License: GNU General Public License v3.0 only (GPL-3.0-only)
Full license text: https://github.com/RimWorldLilly/Lilly-Framework/blob/main/LICENSE

## Recipe type and product category grouping

`Lilly.Framework.Core.RecipeProductCategoryUtility.BuildGroupsByType` first classifies recipes by function and then nests product `ThingCategoryDef` groups under Production.

- Production: recipes with at least one valid `products` entry or any `specialProducts`. This includes butchery (`Butchery`), smelting (`Smelted`), stone blocks (`StoneBlocks`), and modded special-product values.
- Surgery: uses RimWorld's `RecipeDef.IsSurgery`. The game determines this by checking whether any entry in `AllRecipeUsers` is a Pawn-category ThingDef.
- Other: recipes that are neither surgery nor defined with normal or special outputs.
- Product categories: direct product `ThingCategoryDef` values and all ancestors are nested beneath the Production root. Special-output recipes or products without a category remain in a dedicated no-product-category child group.
- `IsTypeGroup` identifies the Production / Surgery / Other roots. `IsUncategorized` identifies the no-product-category child. Use `Kind`, `Depth`, and `Recipes` to render the hierarchy.
- Hosts with custom RecipeWorkers that generate products outside `products` / `specialProducts` can override classification with `classifyRecipe`.

```csharp
IReadOnlyList<RecipeTypeCategoryGroup> groups =
    RecipeProductCategoryUtility.BuildGroupsByType(
        DefDatabase<RecipeDef>.AllDefsListForReading,
        includeRecipe: IsEligibleRecipe,
        productionLabel: "Production",
        surgeryLabel: "Surgery",
        otherLabel: "Other",
        uncategorizedProductLabel: "No product category");

// Depth 0 + IsTypeGroup=true: Production / Surgery / Other
// Depth 1+: product ThingCategoryDef hierarchy
```

The existing `BuildGroups` API remains unchanged for callers that only need product categories. Use `BuildGroupsByType` in recipe selectors that must distinguish surgery and non-producing operations from production recipes.

## Failure-isolated execution

`Lilly.Framework.Core.SafeExecutionUtility` isolates exceptions from optional compatibility code, extension callbacks, and independent work sections.

- `TryRun(operation, action, subject, logSource, logOnce)` executes an Action and returns whether it completed successfully.
- `TryRun<T>(operation, action, out result, fallback, subject, logSource, logOnce)` returns a caller-provided fallback when a value-producing operation fails.
- By default, duplicate logs are suppressed by operation, subject, and exception type. Set `logOnce: false` to report every failure.
- Callers should inspect the returned bool and decide whether subsequent work is valid. Because exceptions are not rethrown, required operations must not be treated as successful unconditionally.

Example:

```csharp
bool completed = SafeExecutionUtility.TryRun(
    "Optional compatibility callback",
    () => compatibilityCallback(),
    subject: targetDef);

bool queried = SafeExecutionUtility.TryRun(
    "Read optional integration data",
    () => ReadIntegrationData(),
    out var data,
    fallback: new List<Def>(),
    subject: integrationMod);
```


## Transport transferable selection

`Lilly.Framework.Transport.TransferableSelectionUtility` provides reusable selection algorithms for cargo lists such as `Dialog_LoadTransporters`. The host retains ownership of UI, Harmony patches, sorting policy, and the actual mass-usage calculation.

- `SelectMaximum` selects all, pawn, or non-pawn transferables to their maximum counts.
- `SelectPawnCount` selects a requested number of pawns in the supplied order and sets remaining pawn rows to zero. Sort the list first when priority matters.
- `FillItemsToMassCapacity` increases non-pawn item counts in the supplied order using a mass callback and binary search, while preserving a reserved mass margin. It never reduces existing selections.

Example:

```csharp
TransferableSelectionUtility.SelectMaximum(
    transferables,
    TransferableSelectionKind.Pawns);

TransferableSelectionUtility.SelectPawnCount(
    sortedTransferables,
    requestedPawnCount);

TransferableSelectionUtility.FillItemsToMassCapacity(
    sortedTransferables,
    maxMass,
    reserveMass,
    () => CalculateCurrentMassUsage());
```

The mass callback must return total cargo mass after each count adjustment and should be monotonic as counts increase. Exceptions propagate to the caller; use `SafeExecutionUtility` around a recoverable operation when an exception boundary is required.


## Shared GraphicData cloning

`Lilly.Framework.Core.GraphicDataCloneUtility.Clone` creates an independent RimWorld 1.7 GraphicData configuration graph.

- Shader parameters and attach points are memberwise-cloned as separate entries.
- Attached GraphicData nodes are recursively cloned while shared references and cycles are preserved.
- ShadowData, DamageGraphicData, AsymmetricLinkData, scratch strings, and Material lists are separated.
- Render resources such as Graphic and Material objects are shared rather than recreated.

By default, the clone retains the source's current cached Graphic reference through MemberwiseClone. Set `resolveAndShareGraphicCache: true` to resolve `source.Graphic` and assign that same render resource to the clone and its attached GraphicData nodes.

```csharp
GraphicData copy = GraphicDataCloneUtility.Clone(source.graphicData);

GraphicData copyWithResolvedCache = GraphicDataCloneUtility.Clone(
    source.graphicData,
    resolveAndShareGraphicCache: true);
```

This utility does not clone a complete ThingDef, register Defs, change ContentFinderRequester, initialize icons, or refresh ThingDef caches. The host remains responsible for that lifecycle.


## New Bill repeat defaults API

`Lilly.Framework.Bills` provides a shared API for applying repeat defaults to newly created production Bills. The host mod retains ownership of UI, preset persistence, Def selection, and rule-priority data.

- `IBillDefaultsProvider` supplies ordered recipe-specific rules and workbench fallback rules.
- `BillDefaultRule` represents RepeatCount, TargetCount, or Forever and its count.
- Register a host provider once during mod initialization with `BillDefaultsService.RegisterProvider`; use `UnregisterProvider` at the appropriate teardown or reload boundary.
- Recipe-specific rules from all providers are evaluated before any workbench fallback rule.
- TargetCount is applied only when `WorkerCounter.CanCountProducts` is supported. Otherwise evaluation continues to the next rule.
- Rules are evaluated in provider and enumeration order. If one provider throws while enumerating, only that provider's current rules are skipped and other providers continue.

Example:

```csharp
public sealed class MyBillDefaults : IBillDefaultsProvider
{
    public IEnumerable<BillDefaultRule> GetRecipeRules(RecipeDef recipe)
    {
        if (DefIdentity.Matches(recipeKeys, recipe))
            yield return new BillDefaultRule(BillDefaultMode.TargetCount, 20);
    }

    public IEnumerable<BillDefaultRule> GetWorkbenchRules(ThingDef workbench)
    {
        if (DefIdentity.Matches(workbenchKeys, workbench))
            yield return new BillDefaultRule(BillDefaultMode.RepeatCount, 5);
    }
}

// Register during mod initialization.
BillDefaultsService.RegisterProvider(provider);
```

Framework Harmony patches mark only Bills returned by `BillUtility.MakeNewBill` and apply defaults once when that exact instance is added to a `BillStack`. Clipboard-cloned and existing Bills are therefore left unchanged. Manually constructed Bills are not marked automatically; a host may call `BillDefaultsService.ApplyToNewBill(workbenchDef, bill)` directly.

The API changes only repeat mode and count. Bill UI, persistence, recipe/workbench selection, ordering, and all other Bill options remain host responsibilities.


## ThingFilter / RecipeMakerProperties cloning

`Lilly.Framework.Core.ThingFilterCloneUtility.Clone` creates a new ThingFilter and copies allowance configuration through RimWorld's native `CopyAllowancesFrom` method. The source settings-changed callback is not shared.

`Lilly.Framework.Core.RecipeMakerPropertiesCloneUtility.Clone` copies the RecipeMakerProperties fields, then separates mutable lists and the ingredient filter.

- `defaultIngredientFilter` is independently cloned through ThingFilterCloneUtility.
- Each `skillRequirements` entry is cloned as a new SkillRequirement object.
- `recipeUsers`, `memePrerequisitesAny`, `researchPrerequisites`, and `factionPrerequisiteTags` receive separate list instances.
- Def references inside lists remain references to the original Defs. Scalar fields and Def references retain their MemberwiseClone values.

Example:

```csharp
ThingFilter ingredientFilter =
    ThingFilterCloneUtility.Clone(sourceFilter);

RecipeMakerProperties recipeMaker =
    RecipeMakerPropertiesCloneUtility.Clone(source.recipeMaker);
```


## ThingCategoryDef hierarchy utilities

`Lilly.Framework.Core.ThingCategoryHierarchyUtility` provides common ancestor traversal, category paths, and descendant matching for category pickers, storage filters, apparel, and material lists.

- `GetAncestors(category, includeSelf, stopBefore)` returns the category and its parent chain.
- `ExpandHierarchy(categories, includeSelf, stopBefore)` expands multiple direct categories to their ancestors, removes duplicates, and sorts by hierarchy path.
- `GetPath(category, separator, includeRoot)` returns a localized path from the highest ancestor to the category. Vanilla Root is omitted by default.
- `IsInOrUnderCategory(candidate, selectedAncestor)` tests whether a category is the selected node or one of its descendants.
- `ThingDefHasCategory(thingDef, selectedAncestor)` tests whether a ThingDef belongs to the selected category or any descendant.

All parent traversals detect cycles and terminate safely.

```csharp
IReadOnlyList<ThingCategoryDef> categories =
    ThingCategoryHierarchyUtility.ExpandHierarchy(
        apparelDefs.SelectMany(def => def.thingCategories ?? Enumerable.Empty<ThingCategoryDef>()),
        stopBefore: ThingCategoryDefOf.Root);

string path = ThingCategoryHierarchyUtility.GetPath(selectedCategory);
bool matches = ThingCategoryHierarchyUtility.ThingDefHasCategory(
    apparelDef, selectedCategory);
```

The API computes category data only; UI, filter state, selection counts, and persistence remain with the host.


## Shared storyteller configuration APIs

`Lilly.Framework.Storytellers` provides shared APIs for StorytellerDef cloning and registration, StorytellerCompProperties discovery, component-layout profiles, and scalar field overrides. The framework does not own editor UI or host profile persistence.

- `StorytellerDefCloneUtility.Clone` clones the StorytellerDef and its mutable configuration graph. Nested Defs, Unity objects, Types, delegates, and ModContentPack references remain shared. Optional warnings report fields that could not be independently assigned.
- `StorytellerComponentUtility` discovers available StorytellerCompProperties types, validates component classes, creates properties instances, and resolves saved type names.
- `StorytellerComponentLayoutUtility` creates and applies layouts based on original component indices and added type names. Add/remove/move operations also rebase `comp:index:field` override paths.
- `StorytellerFieldOverrideUtility` discovers fields, formats and parses values, and applies single or multiple overrides using `def:Field` / `comp:Index:Field` paths.
- `StorytellerDefRegistrationUtility` registers and unregisters a completed clone in DefDatabase and applies storyteller-selection metadata.

Example:

```csharp
using Lilly.Framework.Storytellers;

StorytellerDef clone = StorytellerDefCloneUtility.Clone(source);
List<StorytellerComponentLayoutEntry> layout =
    StorytellerComponentLayoutUtility.CreateDefaultLayout(clone);

StorytellerComponentLayoutUtility.TryAddComponent(
    clone, layout, selectedPropertiesType, out string addError);

StorytellerFieldOverrideUtility.SaveOverride(
    fieldOverrides, "comp:0:minDaysPassed", "12");

foreach (string warning in StorytellerFieldOverrideUtility.ApplyOverrides(
    clone, fieldOverrides))
    Log.Warning(warning);

bool registered = StorytellerDefRegistrationUtility.TryRegisterClone(
    clone, customDefName, label, description, visible, listOrder, out string error);
```

When component editing first begins, the host must save the result of `CreateDefaultLayout` and mark its `hasCustomComponentLayout` flag true. Apply the saved layout immediately after cloning the source StorytellerDef, then apply field overrides.

These APIs do not provide incident schedules, extra StorytellerTick execution, difficulty/world runtime switching, profile UI, or mod-specific naming policies. List, SimpleCurve, FloatRange, and nested-object editors are also outside the scalar override API.


## Separate TargetPicker candidate sets

When the definitions assigned to presets differ from those edited by common settings tabs, implement `IEquipmentSettingsTargetPickerProvider.GetTargetPickerTargets()`. The TargetPicker displays and assigns that candidate set to the active preset, while common tabs and Apply buttons continue to use `IEquipmentSettingsHost.GetTargets()`. Existing hosts keep their previous behavior without the optional interface.


Hosts that provide a separate TargetPicker candidate set can specify `IEquipmentSettingsTargetPickerProvider.SelectAllTargetsByDefault`. Broad cross-mod pickers should use false to avoid unintended assignments of every candidate on first open. Hosts without the optional provider retain the legacy select-all default.


## Third-party code and license notices

The hover submenu behavior and FloatMenu distance handling used by the current-tab template loader are adapted from kathanon's [RimWorld-FloatSubMenu](https://github.com/kathanon/RimWorld-FloatSubMenu). That component is subject to the BSD 3-Clause License. Its original copyright notice, conditions, and disclaimer are preserved in the repository-root [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt). This notice does not replace the GPL-3.0-only license for independently written Lilly Framework code.


In-game menu buttons use a 280 px minimum column that automatically expands to fit the widest visible registered label (up to 640 px or the current screen width minus margins). The column expands left while preserving its right edge. All registered buttons use the same 45 px minimum base height at 0.85x scale and 7 px spacing; longer text widens the shared menu rather than changing individual button height. Upward expansion is enabled by default for registered buttons and preserves the original bottom edge.


## Shared tag management API

`Lilly.Framework.Tags` provides reusable tag definitions and target assignments owned by consumer mods. Store `FrameworkTagLibrary` and `FrameworkTagAssignments` in the consumer's own ModSettings or GameComponent; the Framework does not choose a storage scope or target lifecycle.

- Tags use stable IDs independent of their editable names.
- One target can have multiple tags, and one tag can be assigned to many targets in a batch.
- Tag names are checked for case-insensitive duplicates. Colors are stored as six-digit RGB hex values.
- The multi-target tag selector includes a create row below the tag list and focuses its name field when opened. Enter and the Add button perform the same operation: a case-insensitive duplicate name assigns the existing tag to selected targets; otherwise a new tag is appended to the library and assigned. Each tag's E button opens the shared label editor for name and background-color changes. Changes immediately invoke the consumer save callback. The standalone FrameworkTagManagerWindow remains available as a compatibility API for consumers that need delete and ordering controls.
- A shared color picker with RimWorld's native circular HSV wheel, brightness control, preset palette and RGB hex input, plus compact one-line tag chips, is available.
- Each tag can own ordered folders. The API supports folder creation, rename, reorder, safe deletion and target-to-folder assignments. Deleting a folder moves its targets into the default folder.
- Shared operations support bulk tag assign/unassign, create-or-get by case-insensitive name, replacing or clearing tag sets, and coordinated tag/folder cleanup.
- Organizer-style grouping, multi-tag membership across groups, an untagged group, tag-name search, and per-tag active/mutable/enabled count summaries are available.
- Filtering supports Any, All and Unassigned. A read-only virtual Untagged system tag can be shown in the UI without persisting a fake ID on target assignments. Unknown tag IDs are not silently pruned during normalization.

See [Tag management skill](Skills/tag-management/SKILL.md) for API signatures and examples. Consumers continue to own tag storage, target identity, search and grouping policy.


## Registering entries below the vanilla Mod Options button

`Lilly.Framework.UI.ModOptionsMenuEntryRegistry` registers consumer actions directly below the vanilla **Mod Options** button in the game's Options dialog. The vanilla button and its original action remain unchanged. The Framework manages entry order, visibility/enabled callbacks, tooltips, duplicate IDs and isolated click-action failures.

See [Mod Options menu entries Skill](Skills/mod-options-menu-entries/SKILL.md) for API usage and verification criteria.


## Custom head-attached apparel layers

Head render-node routing and configurable classification patterns for custom `ApparelLayerDef`s are owned by `Lilly.ApparelLayerManager.ApparelLayerRenderUtility`. Consumer mods using this feature must declare Lilly Apparel Layer Manager as a dependency and call `ApparelLayerRenderUtility.IsHeadAttachedLayer(layer)`. Installing Framework alone does not redirect custom head-layer apparel to the head node. Framework retains `EquipmentApparelLayerUtility.IsHeadAttachedLayer(layer)` as a legacy source-compatibility wrapper; when the Manager is loaded, it delegates to the Manager API. Framework separately owns base-body hiding and the reusable runtime custom-layer registration API. See the [head-attached apparel layer API skill](Skills/head-attached-apparel-layers/SKILL.md).


## In-game menu favorites-shortcut API

`Lilly.Framework.UI.FavoriteShortcutRegistry` registers independent consumer-mod actions in a panel to the left of the in-game menu option column. It is separate from vanilla menu buttons and does not replace Save, Options, or exit actions.

- Register with `Register(id, label, action, tooltip, order, isVisible, isEnabled, isFavoriteByDefault)`. Use a mod-specific stable ID such as `MyMod.OpenDashboard`.
- Pass translation keys directly for labels and tooltips. The Framework resolves them using the active language when the panel is drawn.
- `isFavoriteByDefault: false` creates an opt-in shortcut. The Edit control remains visible even when no shortcut is selected, so users can enable the first favorite.
- User choices are saved in Framework ModSettings as `favoriteShortcutIds` / `hiddenFavoriteShortcutIds`. IDs are preserved while their consumer mod is not loaded.
- Re-registering an ID replaces its action, label, and order and refreshes its default. Explicit saved user choices remain authoritative. `Unregister` removes only the active registration and does not erase the saved choice.
- Use `IsFavorite` / `SetFavorite` when a consumer-owned settings UI should share selection state with the Framework panel.
- Configure the title, manage control, and width with `ShowPanelHeader`, `ShowManageMode`, and `PanelWidth`. Hiding the title does not hide the manage control.

See [Favorite shortcuts Skill](Skills/favorite-shortcuts/SKILL.md) for signatures, an integration example, and RimWorld 1.7 verification steps. Consumer mods own their actions and visibility conditions; the Framework owns panel UI and favorite persistence.
