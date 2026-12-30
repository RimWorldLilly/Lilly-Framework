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
    public FrameworkTagFolderAssignments TagFolders = new FrameworkTagFolderAssignments();

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref Tags, "tags");
        Scribe_Deep.Look(ref TagAssignments, "tagAssignments");
        Scribe_Deep.Look(ref TagFolders, "tagFolders");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Tags ??= new FrameworkTagLibrary();
            TagAssignments ??= new FrameworkTagAssignments();
            TagFolders ??= new FrameworkTagFolderAssignments();
            Tags.EnsureDefaults();
            TagAssignments.EnsureDefaults();
            TagFolders.EnsureDefaults();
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
- `TryCreateOrGet(name, out tag, out created, colorHex)` returns a case-insensitive existing tag or appends a new definition.
- `EnsureUntaggedTag(displayName)` creates or returns the reserved virtual `untagged` system tag. It matches targets with no tag IDs and is never saved as a target assignment.
- `GetOrderedTags()` returns display order; `GetOrderedTags(false)` excludes system tags; `Find(tagId)` resolves a stable ID.

## Assignment operations

```csharp
// Assign one tag.
settings.TagAssignments.SetAssigned(packageId, tag.Id, true);

// Apply a tag to several selected targets in one operation.
settings.TagAssignments.SetAssigned(selectedPackageIds, tag.Id, true);

// Replace tag sets or clear all tags on a multi-selection.
settings.TagAssignments.ReplaceAssignedTags(selectedPackageIds, selectedTagIds);
settings.TagAssignments.ClearTags(selectedPackageIds);

// Read None / Partial / All assignment state.
FrameworkTagAssignmentState state =
    settings.TagAssignments.GetAssignmentState(selectedPackageIds, tag.Id);

// Read tags for one target, or all targets associated with a tag.
IReadOnlyList<string> tagIds = settings.TagAssignments.GetTagIds(packageId);
IReadOnlyList<string> packageIds = settings.TagAssignments.GetTargetKeys(tag.Id);

// Remove the association when deleting a target or a tag definition.
settings.TagAssignments.RemoveTarget(packageId);
settings.TagAssignments.RemoveTag(tag.Id);
```

The collection does not validate target keys against installed mods or Defs. Consumers decide whether missing targets should remain visible and when to remove their data.


## Per-tag folders and bulk moves

A regular tag may contain an ordered folder list. The stable default folder ID is `uncategorized`. Older saves that do not contain folder data receive this default folder during tag normalisation. Folder placement is stored separately from tag membership, so existing assignments are not rewritten.

Add one more field to consumer-owned ModSettings:

```csharp
public FrameworkTagFolderAssignments TagFolders =
    new FrameworkTagFolderAssignments();

// In ExposeData:
Scribe_Deep.Look(ref TagFolders, "tagFolders");

// In PostLoadInit:
TagFolders ??= new FrameworkTagFolderAssignments();
TagFolders.EnsureDefaults();
```

- `FrameworkTagFolderUtility`: get ordered folders, create, rename, reorder, and remove a folder. The default folder cannot be deleted. Removing another folder moves its explicit folder mappings to the default folder.
- `FrameworkTagFolderAssignments`: stores `(target key, tag ID) -> folder ID`. An assigned target without an explicit mapping is treated as belonging to the tag's default folder. `GetTargetKeys(tagId, folderId, assignments)` includes these implicit default-folder members; the two-argument overload returns only explicit mappings.
- `FrameworkTagManagementUtility.SetAssigned`: assign/unassign a tag and synchronise its folder mapping. A new assignment goes into the default folder; unassigning clears that tag's folder mapping.
- `FrameworkTagManagementUtility.RemoveTag`: removes the tag definition, all its target assignments, and all folder mappings together.
- `FrameworkTagFolderManagerWindow`: create, rename, reorder and remove folders for one tag.
- `FrameworkTagFolderSelectionWindow`: move one or more targets into a folder. Choosing a folder automatically assigns its parent tag to those targets.
- `FrameworkTagFolderGrouping.GroupByFolders`: build ordered folder groups for one tag, including legacy targets that still rely on the implicit default folder.

Use the extended UI constructors when the consumer has persisted the folder assignment model:

```csharp
Find.WindowStack.Add(new FrameworkTagSelectionWindow(
    settings.Tags,
    settings.TagAssignments,
    selectedPackageIds,
    settings.Write,
    "Manage mod tags",
    settings.TagFolders));

Find.WindowStack.Add(new FrameworkTagManagerWindow(
    settings.Tags,
    settings.TagAssignments,
    settings.Write,
    settings.TagFolders));
```

The original selector and manager constructors remain available. Without the optional folder model, the existing tag UI remains unchanged.


Use the management helpers when tags and folders must stay synchronised:

```csharp
// Assign to a tag and its default folder.
FrameworkTagManagementUtility.SetAssigned(
    selectedPackageIds, tag.Id, true,
    settings.Tags, settings.TagAssignments, settings.TagFolders);

// Move every selected target into a chosen folder.
// This also assigns the parent tag if a target does not have it yet.
settings.TagFolders.SetFolder(
    selectedPackageIds, settings.Tags, settings.TagAssignments,
    tag.Id, folder.Id);

// Remove a tag definition and all associated data together.
FrameworkTagManagementUtility.RemoveTag(
    settings.Tags, settings.TagAssignments, settings.TagFolders, tag.Id);
```

Do not call `FrameworkTagLibrary.Remove` directly when folder data is in use; use the coordinated removal helper above or remove the assignment and folder records yourself.


Build a consumer-owned folder view for a tag:

```csharp
IReadOnlyList<FrameworkTagFolderGroup<InstalledMod>> folders =
    FrameworkTagFolderGrouping.GroupByFolders(
        installedMods,
        selectedTag,
        settings.TagAssignments,
        settings.TagFolders,
        mod => mod.PackageId,
        includeEmptyFolders: false);
```

The default folder is always kept first and cannot be deleted. Its name can be changed. Existing assignments without a folder record are included in its target list.

## Grouping, tag search and state counts

`FrameworkTagGrouping.GroupByTags` builds ordered tag groups from any consumer target type. A target with multiple tags appears in each matching group, as in Organizer's tag grouping mode. The optional untagged group contains targets with no assignments.

```csharp
IReadOnlyList<FrameworkTagGroup<InstalledMod>> groups =
    FrameworkTagGrouping.GroupByTags(
        installedMods,
        settings.Tags,
        settings.TagAssignments,
        mod => mod.PackageId,
        includeUntaggedGroup: true,
        untaggedLabel: "No tag");
```

`FrameworkTagSearch.MatchesTarget` matches a query against assigned tag names; consumers still search their own metadata fields. `FrameworkTagStatistics.GetCounts` produces per-tag target, active, mutable and enabled-mutable counts using consumer-provided predicates (for example, active mods and protected mods).

`FrameworkTagFilterMode` supports `Any`, `All`, and `Unassigned`. Any/All with no selected IDs still match every target; Unassigned matches targets with no tag IDs. The reserved system tag returned by `EnsureUntaggedTag` is read-only and cannot be renamed, recolored, reordered, or deleted.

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
- Decide how tags interact with categories and sorting. The Framework provides generic grouping, tag-name search, unassigned filtering, folder membership, and count helpers, while consumers own target metadata search and filter-state persistence.
- Register actual API use in `Consumers/<ModName>.json` only after the consumer source calls the API.


## Shared editable labels

For categories, groups, and other consumer-owned labels that need both a rename action and optional background color, use the generic API in [Label editing](../label-editing/SKILL.md). It provides `FrameworkLabelEditorWindow`, `FrameworkColorPickerWindow`, `FrameworkLabelWidgets`, and `FrameworkLabelColorUtility`. Existing `FrameworkTagColorPickerWindow` callers remain supported and use the same HSV picker.
