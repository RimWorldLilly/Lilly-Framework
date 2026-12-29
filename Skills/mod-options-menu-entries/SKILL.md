# Mod Options menu entries

`Lilly.Framework.UI.ModOptionsMenuEntryRegistry` lets consumer mods register one or more extra buttons directly below RimWorld's vanilla **Mod Options** button in the main Options dialog.

## Registration

```csharp
using Lilly.Framework.UI;
using Verse;

public sealed class ExampleMod : Mod
{
    public ExampleMod(ModContentPack content) : base(content)
    {
        ModOptionsMenuEntryRegistry.Register(
            id: "ExampleMod.OpenOptionsOrganizer",
            label: "Example: Mod Options Organizer".Translate(),
            action: () => Find.WindowStack.Add(new ExampleOptionsOrganizerWindow()),
            tooltip: "Open the organized mod settings list.".Translate(),
            order: 100);
    }
}
```

The consumer should register once during mod initialization. Re-registering the same ID replaces the previous registration; `Unregister(id)` removes it.

## Entry behavior

- Entries are drawn below the vanilla Mod Options button. The vanilla button and its action are not replaced.
- Lower `order` values are drawn first. Registration order breaks ties.
- `isVisible` and `isEnabled` callbacks are optional. They must be fast and side-effect free because they are evaluated while the settings dialog is drawn.
- An exception in a visibility or enabled callback hides/disables only that entry and logs the first failure for that callback.
- An exception in the click action is logged and does not remove access to the vanilla settings button.
- Labels and tooltips are supplied by the consumer; use the consumer's translation keys.

## Implementation boundary

The Framework scopes rendering to `Dialog_Options.DoWindowContents` and the exact translated vanilla `ModSettings` button label. It does not patch or replace `Dialog_ModSettings`, does not change the vanilla button's click action, and does not insert entries into unrelated `Listing_Standard` windows.

The API owns registration order, visibility/enabled evaluation, safe callback execution and row rendering. The consumer owns the destination window, its UI, and its data.

## Verification

In RimWorld 1.7, verify:
1. The vanilla Mod Options button remains in its original position and still opens `Dialog_ModSettings`.
2. Registered entries appear immediately below it in ascending order.
3. Multiple consumers do not duplicate an entry when they reuse the same ID.
4. Visibility/enabled conditions and action failures affect only the associated entry.
5. No extra entries appear in other windows that use `Listing_Standard.ButtonText`.
