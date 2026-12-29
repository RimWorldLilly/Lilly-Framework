---
name: lilly-framework-in-game-menu-buttons
description: Register consumer-mod buttons in the RimWorld 1.7 in-game pause menu and use the shared expandable, scrollable option layout.
---

# In-game menu button extension

## Ownership

`Lilly.Framework.UI.InGameMenuButtonRegistry` is the shared registration API for the in-game menu opened from the main Menu button while a game is running. It targets the vanilla options list containing actions such as Save, Options, and return-to-menu actions. It does not register buttons in the title screen or the bottom MainButton bar.

Consumer mods register their own actions, labels, and visibility policies. The Framework does not add a consumer-specific entry by default. It merges registrations into the actual vanilla in-game option list and resizes the real `MainTabWindow_Menu` parent window. The window remains anchored to the bottom-right, so added width extends left and added height extends upward. The list uses the expanded parent content area up to the configured visible-height limit, then scrolls. Do not create a competing `MainMenuDrawer` or `OptionListingUtility` patch just to add another in-game menu button.

## Public API

Namespace: `Lilly.Framework.UI`

### InGameMenuButton

`InGameMenuButton(id, label, action, tooltip = null, order = 0, isVisible = null, isEnabled = null)`

- `Id`: stable, non-empty registration key. Comparison is ordinal and case-sensitive.
- `Label`: non-empty button label. Pass the translation key directly; do not call `.Translate()` during registration. `DisplayLabel` resolves it using the active language when drawn.
- `Action`: required callback invoked when clicked.
- `Tooltip`: optional tooltip; translation keys are also resolved when drawn.
- `Order`: relative order among Framework registrations. Lower values appear first.
- `IsVisible`: optional visibility predicate.
- `IsEnabled`: optional enabled-state predicate.

### InGameMenuButtonRegistry

- `Register(InGameMenuButton button)`: append after the vanilla in-game options.
- `Register(string id, string label, Action action, ...)`: convenience append overload.
- `RegisterBefore(string targetButtonLabel, InGameMenuButton button)`: insert before the first option with the matching currently displayed label.
- `RegisterBefore(string targetButtonLabel, string id, string label, Action action, ...)`: convenience insertion overload.
- `RegisterAfter(string targetButtonLabel, InGameMenuButton button)`: insert immediately after the first option with the matching currently displayed label.
- `RegisterAfter(string targetButtonLabel, string id, string label, Action action, ...)`: convenience insertion overload.
- `Unregister(string id)`: remove a registration.
- `InsertRegisteredButtons(List<ListableOption> options)`: merge visible registrations into a custom-rendered in-game menu list. The operation removes stale Framework entries before rebuilding and returns the number inserted.
- `ColumnWidth`: minimum menu column width. Default: 280 px; vanilla baseline: 170 px. The Framework automatically expands beyond this width to fit the widest visible registered label (up to 640 px or the current screen width minus margins), expanding left while preserving the right edge.
- `VanillaButtonHeightScale`: shared scale used to derive the single fixed height for every in-game vanilla row and Framework-registered row. Default: 0.85.
- `RegisteredButtonHeight`: base height used for every in-game row, not only registered rows. Default: 45 px to match vanilla `ListableOption.minHeight`; combined with the default 0.85 scale, every row is exactly 38.25 px high. The height is applied inside `ListableOption.DrawOption` before its button Rect and return value are created, so drawing and row advancement cannot diverge.
- `OptionSpacing`: spacing between options. Default: 7 px, matching vanilla `OptionListingUtility`.
- `MaximumVisibleHeight`: maximum visible list height before overflow scrolling. Default: 720 px.
- `ExpandUpwardForRegisteredButtons`: when true, increases the actual parent menu window height by the displayed height of visible registered buttons, preserving the window's bottom edge. This reserves room for buttons inserted before vanilla entries. Default: true.
- `TopExpansion`: obsolete compatibility property; it no longer changes layout. Use `ExpandUpwardForRegisteredButtons` to opt into upward growth.

Repeated registration of the same ID replaces the existing entry, including its target label. Registrations sharing a target keep ascending `Order`, followed by registration sequence. If a target label is missing in the current game state, the button is appended and a warning is logged once. Target translation keys are resolved when the in-game option list is assembled, so pass keys such as `"Options"` directly rather than calling `.Translate()` during mod initialization.

## Normal integration

Register during the consumer mod's initialization path:

~~~csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        InGameMenuButtonRegistry.ExpandUpwardForRegisteredButtons = true;
        InGameMenuButtonRegistry.RegisterBefore(
            "Save",
            id: "MyMod.OpenDashboard",
            label: "MyMod_OpenDashboard", // translation key; resolved when the button is drawn
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            tooltip: "Open the My Mod dashboard.",
            order: 100);
    }
}
~~~

Use `RegisterAfter("Options".Translate().ToString(), ...)` when a consumer action belongs immediately below the vanilla Options button. The built-in Mod Settings button already occupies that position; other registrations targeting the same vanilla Options row are ordered by ascending `Order` and then registration sequence.

Use `isVisible` to restrict a button to the appropriate runtime state or game conditions, and `isEnabled` when the button should remain visible but temporarily unavailable. These predicates may be evaluated during GUI drawing, so keep them fast and side-effect-free. Button actions should open a window or schedule longer work instead of performing expensive work during the click callback.

The Framework uses a 280 px minimum in-game menu column and measures the widest currently visible registered label before drawing. It automatically widens the actual right-anchored `MainTabWindow_Menu` window to fit that label (up to 640 px or the current screen width minus margins), expanding left while preserving its right edge. The window also receives 120 px of additional vertical room and, by default, reserves the displayed height of visible registered buttons when they are inserted before vanilla entries. Because the tab window is bottom-anchored, this height is added upward while preserving its bottom edge. The in-game menu uses the registered-button size as its fixed row height for both vanilla and Framework buttons. With the defaults, every button is exactly 38.25 px high (45 px base × 0.85). The Framework replaces the height calculation inside vanilla `ListableOption.DrawOption` itself, before that one value is used for both the visible button Rect and the returned row advance. Scroll-content measurement and parent-window height reservation use that same fixed value. Long text does not silently increase one row and misalign the next; the menu column is widened for registered labels before it reaches the configured screen-width cap. The visible list uses the expanded parent-window content area up to `MaximumVisibleHeight`, then scrolls when necessary. Consumers can set `ExpandUpwardForRegisteredButtons = false` to disable the extra window-height reservation for registered rows. The same parent-window and scroll behavior applies to the vanilla menu when no consumer button is registered. The obsolete `TopExpansion` property remains only for compatibility. The title menu's `MainMenuButtonRegistry` settings are independent and do not affect this layout.

## Other mods that replace the in-game menu renderer

The Framework automatically inserts registrations when the vanilla `MainMenuDrawer.DoMainMenuControls` path draws the in-game primary option list. A mod that builds and draws a replacement list must call:

~~~csharp
InGameMenuButtonRegistry.InsertRegisteredButtons(inGameOptions);
DrawMyInGameMenuOptions(inGameOptions);
~~~

Call this only for the in-game primary menu option list. Do not call it for the title screen, settings windows, language selectors, or unrelated option lists. The custom renderer owns its own column sizing and overflow layout; it can use the public layout properties above. The Framework cannot preserve a button if a replacement renderer discards the shared list and does not call the integration API.

## Verification

Test in RimWorld 1.7:

1. Open the in-game menu from a loaded colony/map and confirm the vanilla Save, Options, and exit actions remain present.
2. Register several buttons and verify append order, `RegisterBefore`, ascending `order`, and stable registration ties.
3. Confirm every vanilla Save / Options / exit row has exactly the same visible height as a Framework-registered row (38.25 px with defaults), and that the following row begins after the same height plus 7 px spacing.
4. With `ExpandUpwardForRegisteredButtons` enabled (the default), verify parent-window reservation uses the same fixed height for every visible registered row while its bottom edge remains fixed. Disable it and verify only the base 120 px height expansion remains.
5. Test short and very long translated labels, confirm button height stays identical, the column widens left while its right edge remains fixed, and scrolling still works when content exceeds `MaximumVisibleHeight`.
6. Verify button actions, tooltips, `isVisible`, `isEnabled`, unregister, and same-ID replacement.
7. Test overflow scrolling with only vanilla options and with many registered buttons; verify the real parent window stays on-screen and no entry becomes unreachable.
8. Test with other mods that append options or patch `MainMenuDrawer.DoMainMenuControls` / `OptionListingUtility.DrawOptionListing`.

A successful Release build does not prove in-game UI compatibility. Record compile, game load, layout, and interaction verification separately.
