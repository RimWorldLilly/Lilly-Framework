# Tag management

This skill describes the reusable tag API in `Lilly.Framework.Tags` and its shared UI in `Lilly.Framework.UI`.

## Ownership and storage

The consumer owns the data lifetime and save location. Keep the library and assignments in the consumer's own `ModSettings` or `GameComponent`; do not assume the Framework stores or synchronizes tag data globally.

- `FrameworkTagLibrary`: ordered tag definitions with stable IDs, names and six-digit RGB hex colors.
- `FrameworkTagAssignments`: maps consumer-defined target keys to one or more tag IDs.
- `FrameworkTagDefinition.Id` is the saved identity. Never use the tag name as an assignment key.
- `FrameworkTagAssignments` compares target keys case-insensitively and tag IDs ordinally. PackageId is therefore a suitable target key for mod-level tagging.
- Unknown tag IDs are retained during normalization. Do not discard associations simply because a definition is temporarily unavailable.

Example ModSettings fields:

```csharp
using Lilly.Framework.Tags;
using Verse;

public sealed class ExampleSettings : ModSettings
{
    public FrameworkTagLibrary Tags = new FrameworkTagLibrary();
    public FrameworkTagAssignments TagAssignments = new FrameworkTagAssignments();

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref Tags, "tags");
        Scribe_Deep.Look(ref TagAssignments, "tagAssignments");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Tags ??= new FrameworkTagLibrary();
            TagAssignments ??= new FrameworkTagAssignments();
            Tags.EnsureDefaults();
            TagAssignments.EnsureDefaults();
        }
    }
}
```

## Tag definition operations

- `TryCreate(name, out tag, colorHex)`: rejects blank names and case-insensitive duplicate names.
- `TryRename(tagId, newName)`: rejects blank or duplicate names without changing the tag ID.
- `TrySetColor(tagId, colorHex)`: accepts six hexadecimal RGB digits, with or without a leading `#`.
- `Move(tagId, targetIndex)`: changes display order.
- `Remove(tagId)`: removes the definition. Also call `FrameworkTagAssignments.RemoveTag(tagId)` to remove its associations.
- `GetOrderedTags()` returns display order; `Find(tagId)` resolves a stable ID.

## Assignment operations

```csharp
// Assign one tag.
settings.TagAssignments.SetAssigned(packageId, tag.Id, true);

// Apply a tag to several selected targets in one operation.
settings.TagAssignments.SetAssigned(selectedPackageIds, tag.Id, true);

// Read tags for one target, or all targets associated with a tag.
IReadOnlyList<string> tagIds = settings.TagAssignments.GetTagIds(packageId);
IReadOnlyList<string> packageIds = settings.TagAssignments.GetTargetKeys(tag.Id);

// Remove the association when deleting a target or a tag definition.
settings.TagAssignments.RemoveTarget(packageId);
settings.TagAssignments.RemoveTag(tag.Id);
```

The collection does not validate target keys against installed mods or Defs. Consumers decide whether missing targets should remain visible and when to remove their data.

## Shared UI

Open the integrated selector for one or multiple targets:

```csharp
Find.WindowStack.Add(new FrameworkTagSelectionWindow(
    settings.Tags,
    settings.TagAssignments,
    selectedPackageIds,
    settings.Write,
    "Manage mod tags"));
```

The selector displays each tag's assignment count and supports mixed selections. Clicking a mixed tag assigns it to every supplied target; clearing it removes the tag from all supplied targets. The selector also owns the inline management path:

- A create row stays below the tag list. Its name field receives keyboard focus when the window opens.
- Enter or the Add button uses the same operation. A case-insensitive name match assigns the existing tag to all supplied targets; otherwise a new tag is created at the end of the library and assigned to them.
- The E button opens `FrameworkLabelEditorWindow` to rename the tag and edit its background color through the shared color picker.
- Every selector change invokes `onChanged` immediately. There are no Apply or Cancel buttons in the selector.

`FrameworkTagManagerWindow` remains available as an optional standalone compatibility API for consumers that need its delete and ordering controls; the selector does not open it. Tag colors use the same shared HSV wheel, brightness adjustment, preset palette, and RGB hex input as label editing.

Render compact colored labels in a consumer-owned row:

```csharp
FrameworkTagWidgets.DrawChips(
    chipRect,
    settings.Tags,
    settings.TagAssignments.GetTagIds(packageId),
    maxVisible: 5);
```

The renderer calculates a black or white foreground from relative luminance and places the full tag list in a tooltip when chips overflow.

## Filtering

```csharp
bool matchesAny = FrameworkTagFilter.Matches(
    settings.TagAssignments.GetTagIds(packageId),
    selectedTagIds,
    FrameworkTagFilterMode.Any);

bool matchesAll = FrameworkTagFilter.Matches(
    settings.TagAssignments.GetTagIds(packageId),
    selectedTagIds,
    FrameworkTagFilterMode.All);
```

An empty selected-tag collection matches all targets. `Any` requires at least one selected tag; `All` requires every selected tag. The helper does not own search UI or filter-state persistence.

## Consumer responsibilities

- Persist the library and assignments from the consumer's normal settings/save lifecycle.
- Invoke the supplied `onChanged` callback to write settings after UI changes.
- Use a stable target key (PackageId for mods, or a consumer-defined stable ID for other targets).
- Decide whether tag management is allowed in the main menu, during gameplay, or both.
- Choose how tags interact with categories, search, grouping and sorting. The Framework tag API does not impose a category model or duplicate items into groups.
- Register actual API use in `Consumers/<ModName>.json` only after the consumer source calls the API.


## Shared editable labels

For categories, groups, and other consumer-owned labels that need both a rename action and optional background color, use the generic API in [Label editing](../label-editing/SKILL.md). It provides `FrameworkLabelEditorWindow`, `FrameworkColorPickerWindow`, `FrameworkLabelWidgets`, and `FrameworkLabelColorUtility`. Existing `FrameworkTagColorPickerWindow` callers remain supported and use the same HSV picker.
