---
name: lilly-framework-favorite-shortcuts
description: Register consumer-mod actions as favorites in the panel to the left of the RimWorld 1.7 in-game menu, with user-editable, persisted favorite selection.
---

# Favorite shortcuts (in-game menu left panel)

## Ownership

`Lilly.Framework.UI.FavoriteShortcutRegistry` is the shared registration API for the favorites panel shown to the left of the vanilla in-game menu option list. The Framework reserves panel width inside the expanded `MainTabWindow_Menu` (the same window `InGameMenuButtonRegistry` already enlarges) and shifts the whole option group right by that width, preserving the menu's right edge and the vanilla web-links column. The panel appears while at least one registered shortcut passes its visibility predicate, even when the user has not selected any favorites yet. This keeps the Edit control reachable so users can opt in shortcuts registered with `isFavoriteByDefault: false`. Mods that do not register shortcuts change nothing.

Consumer mods register their own actions, labels, and visibility policies. Clicking a favorite button invokes the consumer's action exactly like an in-game menu button. The Framework owns the panel layout, scrolling, manage-mode checkboxes, and persistence of the user's favorite selection in the Framework mod settings.

This API complements `InGameMenuButtonRegistry`: that registry inserts buttons into the vanilla option list, while this one collects quick actions in the otherwise empty area to its left. A mod may register the same action in both places; the registries are independent.

## Public API

Namespace: `Lilly.Framework.UI`

### FavoriteShortcut

`FavoriteShortcut(id, label, action, tooltip = null, order = 0, isVisible = null, isEnabled = null)`

- `Id`: stable, non-empty registration key. Comparison is ordinal and case-sensitive. Use a namespaced ID such as `MyMod.OpenDashboard`.
- `Label`: non-empty button label. Pass the translation key directly; do not call `.Translate()` during registration. `DisplayLabel` resolves it using the active language when drawn.
- `Action`: required callback invoked when clicked.
- `Tooltip`: optional tooltip; translation keys are also resolved when drawn.
- `Order`: relative order among registered shortcuts. Lower values appear first; registration sequence breaks ties.
- `IsVisible`: optional visibility predicate. A false result hides the shortcut from both normal and manage views; use it only when the action is unavailable in the current game state.
- `IsEnabled`: optional enabled-state predicate. A false result leaves the shortcut visible but disables its action button.

### FavoriteShortcutRegistry

- `Register(FavoriteShortcut shortcut, bool isFavoriteByDefault = true)`: registers or replaces a shortcut. The default is used only when no persisted user choice exists. Re-registering the same ID also refreshes its default, but does not override an explicit saved choice.
- `Register(string id, string label, Action action, ..., bool isFavoriteByDefault = true)`: convenience overload.
- `Unregister(string id)`: removes the current registration. It deliberately does not delete the saved favorite choice or registration default; if the same ID is registered later, its saved user choice remains available.
- `IsFavorite(string id)`: returns the explicit saved user choice when present, otherwise the latest registration default.
- `SetFavorite(string id, bool isFavorite)`: sets and immediately persists a user choice. Use this when a consumer mod wants its own settings UI to control panel membership.
- `PanelWidth`: requested panel width. Default: 260; configured value is clamped to 150–420 and then to screen space. If the remaining width is too narrow to use, the panel is temporarily hidden rather than covering the option column or vanilla links.
- `ShowPanelHeader`: show the Favorites title row. Default: true.
- `ShowManageMode`: show the Edit/Done button. Default: true. This control works independently from `ShowPanelHeader`.

User choices are stored in the Framework mod settings as `favoriteShortcutIds` and `hiddenFavoriteShortcutIds`. Both lists are serialized as RimWorld value collections, deduplicated after load, and preserve IDs belonging to consumer mods that are not currently loaded. An ID in both lists is normalized in favor of the explicit favorite list.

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
            isFavoriteByDefault: false);
    }
}
~~~

Use `isFavoriteByDefault: true` when the shortcut should be visible on first install. Use false when it should be opt-in; the panel still appears with its Edit control while registered visible shortcuts exist, even if no item is selected. Use `isVisible` to restrict a shortcut to the appropriate runtime state (for example only while a colony is loaded) and `isEnabled` when it should remain visible but temporarily unavailable. These predicates may be evaluated during GUI drawing, so keep them fast and side-effect-free. Exceptions hide or disable only the affected shortcut and are logged once per shortcut/callback. Actions should open a window or schedule longer work instead of performing expensive work during the click callback.

## User editing

When manage mode is enabled, Edit switches the panel to manage mode: every visible registered shortcut is listed with a checkbox, including shortcuts whose default is false. Toggling a checkbox immediately saves the choice to Framework mod settings. Clicking a shortcut runs its action and leaves manage mode. When no shortcuts are selected, the panel remains visible with an empty-state hint so the user can still enter Edit and select the first favorite.

The title row and Edit/Done control can be enabled independently. Setting `ShowPanelHeader = false` does not disable manage mode; setting `ShowManageMode = false` hides the control and exits manage mode.

## Verification

Test in RimWorld 1.7:

1. Register no shortcuts and confirm the in-game menu looks and behaves exactly like vanilla.
2. Register several shortcuts with both default true and false; confirm favorites show in ascending order and Edit lists every visible registration.
3. Register all shortcuts with `isFavoriteByDefault: false`; confirm the empty panel still exposes Edit and allows a shortcut to be enabled.
4. Toggle checkboxes in Edit and confirm the selection survives a full game restart, including IDs belonging to temporarily absent consumer mods.
5. Re-register the same ID with a new label, action, order, and default; confirm its registration updates while an explicit saved user choice wins.
6. Verify tooltips, `isVisible`, `isEnabled`, unregister/re-register, and that vanilla Save / Options / exit actions and the web-links column remain fully clickable.
7. Test long translated labels and narrow window widths; confirm the favorites panel and dynamically expanded option column are measured together and remain inside the parent window.
8. Set `ShowPanelHeader = false` with manage mode enabled and confirm Edit/Done remains accessible; then disable manage mode and confirm it exits cleanly.

A successful Release build does not prove in-game UI compatibility. Record compile, game load, layout, and interaction verification separately.
