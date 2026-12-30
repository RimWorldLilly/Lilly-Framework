# Label editing

This API provides a reusable editor and renderer for labels owned by consumer mods, including categories, groups, and tags. The Framework does not own the edited objects or their persistence.

## Public API

- `FrameworkLabelEditorWindow`: edits a label's name and optional RGB background color. Constructor: `FrameworkLabelEditorWindow(string title, string initialName, string initialBackgroundColorHex, Func<string, string, bool> onApply)`.
- `FrameworkLabelColorUtility`: validates and normalizes six-digit RGB hex, provides a shared palette and random palette selection, and calculates readable foreground contrast.
- `FrameworkLabelWidgets.DrawLabel(Rect rect, string label, string backgroundColorHex)`: draws the normal RimWorld label style when the color is empty, otherwise draws a solid colored background and automatically selects black or white foreground text.

## Example

~~~csharp
using Lilly.Framework.UI;
using Verse;

Find.WindowStack.Add(new FrameworkLabelEditorWindow(
    "Edit category",
    category.Name,
    category.LabelColorHex,
    (newName, colorHex) =>
    {
        // The consumer owns uniqueness rules for the relevant sibling/group scope.
        if (!settings.TryRenameCategory(category.Id, newName))
            return false;

        category.LabelColorHex = colorHex ?? string.Empty;
        settings.Write();
        return true;
    }));

FrameworkLabelWidgets.DrawLabel(labelRect, category.Name, category.LabelColorHex);
~~~

## Ownership and validation

- Keep the stable ID and owning collection in the consumer's own ModSettings or GameComponent.
- Perform duplicate-name validation in the consumer because uniqueness scope differs by feature.
- Persist from the callback after the consumer's update succeeds. Return `false` to keep the editor open when validation or saving fails; return `true` only after the change is accepted.
- Empty color means the default uncolored label style. Store custom colors as six uppercase RGB hex digits without a leading `#`.
- Use the shared renderer so foreground contrast is not hardcoded to white for every color.
- The editor changes only the values supplied by the consumer. It does not rename Defs, mod metadata, or source-owned labels.
