---
name: lilly-framework-main-menu-buttons
description: Register consumer-mod buttons in the vanilla RimWorld 1.7 main menu and configure the shared compact, scrollable button column.
---

# Main-menu button extension

## Purpose

Use `Lilly.Framework.UI.MainMenuButtonRegistry` to add a consumer-owned action to the vanilla main-menu button column. The Framework owns the Harmony integration and drawing layout. Consumer mods own their button label, action, visibility/enabled policy, and any window or workflow opened by the action.

Do not patch `RimWorld.MainMenuDrawer` or `Verse.OptionListingUtility` independently just to add a button. Register through this API so the Framework can keep the primary column, secondary official-links column, compact button sizing, and overflow scrolling in sync.

## Public API

Namespace: `Lilly.Framework.UI`

### MainMenuButton

`MainMenuButton(id, label, action, tooltip = null, order = 0, isVisible = null, isEnabled = null)`

- `Id`: stable, non-empty registration key. Comparison is ordinal and case-sensitive.
- `Label`: non-empty button label. Pass a localized string such as `"MyMod_MenuButton".Translate().ToString()` when appropriate.
- `Action`: required callback invoked when the button is clicked.
- `Tooltip`: optional tooltip displayed over the button.
- `Order`: order among buttons registered through this API. Lower values appear first.
- `IsVisible`: optional predicate that controls whether the button is included in the menu.
- `IsEnabled`: optional predicate that controls whether the button can be clicked.

### MainMenuButtonRegistry

- `Register(MainMenuButton button)`: appends a registered button after the vanilla primary options.
- `Register(string id, string label, Action action, string tooltip = null, int order = 0, Func<bool> isVisible = null, Func<bool> isEnabled = null)`: convenience append overload.
- `RegisterBefore(string targetButtonLabel, MainMenuButton button)`: inserts a button immediately before the first primary-list option whose displayed label exactly matches `targetButtonLabel`.
- `RegisterBefore(string targetButtonLabel, string id, string label, Action action, string tooltip = null, int order = 0, Func<bool> isVisible = null, Func<bool> isEnabled = null)`: convenience insertion overload.
- `Unregister(string id)`: removes the registration and returns whether an entry was removed.
- `ColumnWidth`: primary button column width in pixels. Default: 220; vanilla baseline: 170.
- `VanillaButtonHeightScale`: multiplier applied to vanilla buttons in the primary list. Default: 0.67.
- `RegisteredButtonHeight`: height in pixels for registered buttons. Default: 22.

Registering a previously used ID replaces that entry without creating a duplicate, including its insertion target. Registrations are sorted by `Order`, then by registration order. `Register` appends; `RegisterBefore` matches the first non-Framework option using an ordinal, exact comparison against its displayed label. If the target label is not found, the button is appended so it remains accessible. Multiple registered buttons targeting the same option retain their `Order` / registration sequence immediately before that option. `Order` does not reorder vanilla options.

## Basic integration

Register from the consumer mod's initialization path. The callback is invoked only after a player clicks the menu button.

~~~csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        MainMenuButtonRegistry.Register(
            id: "MyMod.OpenDashboard",
            label: "My Mod",
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            tooltip: "Open the My Mod dashboard.",
            order: 100);
    }
}
~~~

To insert a button directly before the vanilla **Mods** button, use its localized displayed label as the target:

~~~csharp
MainMenuButtonRegistry.RegisterBefore(
    "Mods".Translate().ToString(),
    id: "MyMod.OpenManager",
    label: "My Mod",
    action: OpenManager,
    order: 100);
~~~

The Framework first identifies the actual vanilla primary menu list by its `NewColony` option, then matches the target against that list's current displayed label. Pass the localized label for the active game language, not an internal translation key. Other option lists drawn before it are left untouched.

Use the full model when the menu entry is conditional:

~~~csharp
MainMenuButtonRegistry.Register(new MainMenuButton(
    id: "MyMod.OpenDiagnostics",
    label: "Diagnostics",
    action: OpenDiagnostics,
    tooltip: "Open diagnostic tools.",
    order: 200,
    isVisible: () => Prefs.DevMode,
    isEnabled: () => DiagnosticsService.IsAvailable));
~~~

Remove a dynamic registration with:

~~~csharp
MainMenuButtonRegistry.Unregister("MyMod.OpenDiagnostics");
~~~

## Layout and scrolling

The Framework adjusts the vanilla main-menu control group as one centered area:

- The primary button column defaults to 220 px wide instead of 170 px.
- The secondary official-links column is shifted by the same width delta.
- Vanilla primary-list button rectangles are reduced by `VanillaButtonHeightScale` (0.67 by default).
- Registered buttons use `RegisteredButtonHeight` (22 px by default).
- A scroll view wraps the primary option list. When the list exceeds the available vertical region, the player can scroll through both vanilla and registered options.

Set the public layout properties during initialization if a particular UI integration needs a different width or height. Values are clamped to safe ranges by the Framework.

## Callback and compatibility guidance

- Keep `isVisible` and `isEnabled` predicates fast, deterministic, and free of side effects. They may run repeatedly while the menu is drawn. Exceptions are logged; a failing visibility predicate hides the entry and a failing enabled predicate disables it.
- Keep the click action short. Open a Window, navigate to a page, or enqueue longer work rather than performing expensive scans or file operations during GUI drawing.
- Choose a unique ID prefixed by the consumer's PackageId or mod identifier.
- Do not use duplicate registrations as a way to create multiple entries; a repeated ID deliberately replaces the prior entry.
- The Framework currently adds registered buttons after vanilla primary-list options. It does not provide insertion points between individual vanilla buttons.

## Verification

Check all of the following in RimWorld 1.7:

1. The main-menu control group remains centered and the wider primary column does not overlap the official-links column.
2. Vanilla button heights are visibly reduced while labels and click targets remain usable.
3. A registered button opens the intended Window/action; tooltip, enabled state, visibility condition, order, duplicate-ID replacement, and unregister behavior work as expected.
4. Add enough registered entries to exceed the viewport. Confirm the scrollbar appears and the last vanilla and registered options remain reachable.
5. Register a button before a known vanilla option (for example, `"Mods".Translate().ToString()`) and confirm it appears directly above that option.
6. Register multiple buttons for the same target and confirm their `Order` and registration sequence are preserved.
7. Change the target to an unavailable label and confirm the button safely falls back to the end of the primary list.
8. Test a normal title menu, an in-game return-to-menu flow, and the consumer's supported combination of other main-menu/Harmony mods.

A successful Release build does not prove in-game GUI compatibility. Record compile, game-load, and interactive UI results separately.
