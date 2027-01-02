---
name: lilly-framework-favorite-shortcuts
description: Register consumer-mod actions as favorites in the panel to the left of the RimWorld 1.7 in-game menu, with user-editable, persisted favorite selection.
---

# Favorite shortcuts (in-game menu left panel)

## Ownership

`Lilly.Framework.UI.FavoriteShortcutRegistry` is the shared registration API for the favorites panel shown to the left of the vanilla in-game menu option list. The Framework reserves panel width inside the expanded `MainTabWindow_Menu` (the same window `InGameMenuButtonRegistry` already enlarges) and shifts the whole option group right by that width, preserving the menu's right edge and the vanilla web-links column. The panel only appears while at least one registered shortcut is both visible and marked as a favorite, so mods that do not register favorites change nothing.

Consumer mods register their own actions, labels, and visibility policies. Clicking a favorite button invokes the consumer's action exactly like an in-game menu button. The Framework owns the panel layout, scrolling, the edit (manage) mode checkboxes, and persistence of the user's favorite selection in the Framework mod settings.

This API complements `InGameMenuButtonRegistry`: that registry inserts buttons into the vanilla option list, while this one collects quick actions in the otherwise empty area to its left. A mod may register the same action in both places; the registries are independent.

## Public API

Namespace: `Lilly.Framework.UI`

### FavoriteShortcut

`FavoriteShortcut(id, label, action, tooltip = null, order = 0, isVisible = null, isEnabled = null)`

- `Id`: stable, non-empty registration key. Comparison is ordinal and case-sensitive. Use a namespaced ID such as `MyMod.OpenDashboard`.
- `Label`: non-empty button label. Pass the translation key directly; do not call `.Translate()` during registration. `DisplayLabel` resolves it using the active language when drawn.
- `Action`: required callback invoked when clicked.
- `Tooltip`: optional tooltip; translation keys are also resolved when drawn.
- `Order`: relative order among registered shortcuts. Lower values appear first.
- `IsVisible`: optional visibility predicate.
- `IsEnabled`: optional enabled-state predicate.

### FavoriteShortcutRegistry

- `Register(FavoriteShortcut shortcut, bool isFavoriteByDefault = true)`: registers a shortcut. `isFavoriteByDefault` decides the initial panel state before the user changes it.
- `Register(string id, string label, Action action, ..., bool isFavoriteByDefault = true)`: convenience overload.
- `Unregister(string id)`: remove a registration.
- `IsFavorite(string id)`: current favorite state (explicit user choice wins over the registration default).
- `SetFavorite(string id, bool isFavorite)`: set and immediately persist the favorite state. Use this when a consumer mod wants its own settings UI to control panel membership.
- `PanelWidth`: panel width in pixels. Default: 260; clamped to 150–420 and to the available screen space.
- `ShowPanelHeader`: show the "Favorites" header row. Default: true.
- `ShowManageMode`: show the Edit/Done button that toggles checkbox edit mode. Default: true.

Repeated registration of the same ID replaces the existing entry and keeps its registration sequence. The user's saved choice is keyed by ID and survives registration replacement, mod updates, and saves; IDs of mods that are not loaded are preserved, never pruned.

## Normal integration

Register during the consumer mod's initialization path:

~~~csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        FavoriteShortcutRegistry.Register(
            id: "MyMod.OpenDashboard",
            label: "MyMod_OpenDashboard", // translation key; resolved when the button is drawn
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            tooltip: "MyMod_OpenDashboardTooltip",
            order: 100,
            isFavoriteByDefault: true);
    }
}
~~~

Register with `isFavoriteByDefault: false` when the action should stay out of the panel until the user enables it in edit mode. Use `isVisible` to restrict a shortcut to the appropriate runtime state (for example only while a colony is loaded) and `isEnabled` when it should remain visible but temporarily unavailable. These predicates may be evaluated during GUI drawing, so keep them fast and side-effect-free. Actions should open a window or schedule longer work instead of performing expensive work during the click callback.

## User editing

When the panel header is shown, an Edit button switches the panel to manage mode: every visible registered shortcut is listed with a checkbox, and toggling a checkbox immediately saves the choice to the Framework mod settings (`favoriteShortcutIds` / `hiddenFavoriteShortcutIds`). Clicking any shortcut runs its action and leaves manage mode. The panel is hidden entirely when no shortcut is both visible and favorited, so an empty favorites list never leaves a stray box in the menu.

## Verification

Test in RimWorld 1.7:

1. Register no favorites and confirm the in-game menu looks and behaves exactly like vanilla.
2. Register several shortcuts (favorite by default and not by default) and confirm only the default favorites appear, in ascending order.
3. Open the in-game menu, click Edit, toggle checkboxes, and confirm the panel updates and the choice survives a game restart.
4. Click a favorite and confirm the consumer action runs (for example its window opens above the menu).
5. Verify tooltips, `isVisible`, `isEnabled`, unregister, same-ID replacement, and that the vanilla Save / Options / exit actions and the web-links column are unchanged and fully clickable.
6. Test a long translated label and a narrow window; confirm the panel width is clamped to the screen and the option column never leaves the window.

A successful Release build does not prove in-game UI compatibility. Record compile, game load, layout, and interaction verification separately.
