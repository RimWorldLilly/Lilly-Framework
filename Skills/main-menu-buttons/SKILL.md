---
name: lilly-framework-main-menu-buttons
description: Register consumer-mod buttons in the vanilla RimWorld 1.7 main menu and coordinate custom option-list renderers with the shared Framework UI.
---

# Main-menu button extension

## Ownership

`Lilly.Framework.UI.MainMenuButtonRegistry` is the single owner of the shared title-menu button column. Consumer mods register their own action and visibility policy; they do not create competing `MainMenuDrawer` / `OptionListingUtility` renderers, scroll views, or separate title-menu coordinates.

The Framework merges registrations into the vanilla primary option list and owns the shared column width, top expansion, button height, spacing, official-links column offset, and overflow scrolling. Existing vanilla options and other mods' options are kept in the list. Button labels and tooltips are resolved at draw time, so consumers should pass translation keys directly instead of caching an early `.Translate()` result.

## Public API

Namespace: `Lilly.Framework.UI`

### MainMenuButton

`MainMenuButton(id, label, action, tooltip = null, order = 0, isVisible = null, isEnabled = null)`

- `Id`: stable, non-empty registration key. Comparison is ordinal and case-sensitive.
- `Label`: non-empty button label. Pass the translation key directly; do not call `.Translate()` during registration. `DisplayLabel` resolves it using the active language when drawn.
- `Action`: required callback invoked when the button is clicked.
- `Tooltip`: optional tooltip; translation keys are also resolved when drawn.
- `Order`: relative order among registered buttons. Lower values appear first.
- `IsVisible`: optional visibility predicate.
- `IsEnabled`: optional enabled-state predicate.

### MainMenuButtonRegistry

- `Register(MainMenuButton button)`: append after vanilla primary options.
- `Register(string id, string label, Action action, ...)`: convenience append overload.
- `RegisterBefore(string targetButtonLabel, MainMenuButton button)`: insert before the first matching primary-list option. Pass a translation key such as `"Mods"` (preferred); the Framework resolves it against the active language when the list is inserted. Already-localized labels remain supported for compatibility.
- `RegisterBefore(string targetButtonLabel, string id, string label, Action action, ...)`: convenience insertion overload.
- `RegisterAfter(string targetButtonLabel, MainMenuButton button)`: insert immediately after the first matching primary-list option. Translation keys are resolved at insertion time.
- `RegisterAfter(string targetButtonLabel, string id, string label, Action action, ...)`: convenience insertion overload.
- `Unregister(string id)`: remove a registration.
- `InsertRegisteredButtons(List<ListableOption> options)`: merge visible registrations into a custom-rendered primary list. It is idempotent for reused list instances and returns the number of inserted buttons.
- `ColumnWidth`: primary button column width. Default: 230 px.
- `VanillaButtonHeightScale`: scale for vanilla buttons. Default: 0.85.
- `RegisteredButtonHeight`: minimum base height for registered buttons before scaling. Default: 45 px, matching vanilla `ListableOption.minHeight`.
- `OptionSpacing`: spacing between options. Default: 7 px, matching vanilla `OptionListingUtility`.
- `BottomExpansion`: maximum initial title-menu area expansion downward. Default: 110 px. The legacy `TopExpansion` alias also controls downward expansion.

Repeated registration of the same ID replaces the existing entry including its target. Registrations sharing a target keep ascending `Order`, followed by registration sequence. If a target label is missing, the button is appended so it remains accessible and a warning is logged once. The target is resolved when the primary list is inserted, not when the consumer registers it. Prefer the original translation key such as `"Mods"`; the Framework translates it using the active language immediately before matching the localized `ListableOption.label`. Already-localized labels are still accepted. This avoids caching a translation too early during startup and remains correct if the active language changes before the menu is drawn. The game-provided option list exposes localized labels rather than the original translation keys, so matching still occurs against the resolved display label at this integration point.

## Normal integration

Register from the consumer mod's initialization path:

~~~csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        MainMenuButtonRegistry.RegisterAfter(
            "Mods",
            id: "MyMod.OpenDashboard",
            label: "MyMod_OpenDashboard", // translation key; resolved when the button is drawn
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            order: 100);
    }
}
~~~

Use `isVisible` for title-screen/state restrictions. Keep visibility and enabled predicates fast and side-effect-free because they can be evaluated during GUI drawing. Button actions should open a window or schedule longer work rather than performing expensive work immediately.

## Other mods that modify the title menu

The Framework's Harmony Prefix runs early and adds registered ListableOptions to the actual primary list. Mods that append to or modify that existing list keep Framework entries alongside their own options. A later renderer that iterates the supplied list will see these entries.

A mod that replaces the option list or draws from a different list must explicitly merge Framework registrations after constructing its final title-menu list and immediately before drawing:

~~~csharp
MainMenuButtonRegistry.InsertRegisteredButtons(primaryOptions);
DrawMyCustomOptions(primaryOptions);
~~~

Do not call this on settings, language-selector, or in-game option lists. Call it only for the primary title-menu list. The operation removes stale Framework ListableOptions before rebuilding, so it is safe when the same list instance is reused every GUI frame.

The Framework cannot force a third-party renderer to display an entry if that renderer discards the supplied list and does not call the integration API. Such a renderer needs a small compatibility integration or must adopt the shared Framework API. For first-party mods, remove their own title-menu renderer and register their action directly with `MainMenuButtonRegistry`.

## Shared layout

Defaults:

- Primary column width: 230 px (vanilla baseline: 170 px).
- Initial downward expansion: up to 110 px. When the full option list needs more room, the viewport grows into remaining screen space; if the content still exceeds available screen height, it scrolls. The menu top edge stays in place.
- Vanilla button height scale: 0.85.
- Registered button minimum base height: 45 px, matching vanilla `ListableOption.minHeight`. Its label's measured wrap height is also respected. The same 0.85 scale is applied to both, so a one-line button renders at about 38.25 px.
- Option spacing: 7 px, matching vanilla `OptionListingUtility`.
- The official-links column is shifted to stay beside the expanded primary column.
- Both vanilla and registered buttons use the same scrollable primary list. The vanilla title list is wrapped even when no Framework button is registered, so vanilla-only overflow also scrolls.

Configure the public properties during initialization only when a consumer has a clear shared-layout requirement. Use `BottomExpansion` for downward space; the legacy `TopExpansion` alias now writes to `BottomExpansion` and no longer moves the menu upward. Avoid per-mod offsets or independent scroll views.

## Verification

Test in RimWorld 1.7:

1. Confirm the title menu contains every vanilla option and all Framework registrations.
2. Confirm a `RegisterBefore("Mods", ...)` entry appears directly before Mods in English and Korean. Also verify a registration created before translations are ready still resolves at draw time.
3. Register several buttons for one target and verify ascending order and stable ties.
4. Compare one-line vanilla and Framework buttons at the default 0.85 scale; verify their visible heights and spacing are identical.
5. Add options from another mod to the same list; confirm Framework entries survive.
6. For a custom renderer, call `InsertRegisteredButtons` after its final list mutations and before it draws.
7. Verify button actions, visibility, enabled state, tooltips and repeated-list idempotence.
8. Verify scroll reachability, column alignment and the in-game return-to-title flow.
9. Test with first-party consumers such as Lilly Mod Manager and Pawn Editor enabled together.

A successful Release build does not prove in-game UI compatibility. Record compile, load, layout, and interaction verification separately.
