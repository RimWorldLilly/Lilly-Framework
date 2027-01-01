# Head-attached custom apparel layers

RimWorld 1.7 renders vanilla `ApparelLayerDefOf.Overhead` and `ApparelLayerDefOf.EyeCover` apparel under the pawn's head render node. Custom layers are not recognized by the vanilla hard-coded comparison unless the Framework compatibility patch is active.

## Supported naming convention

A custom `ApparelLayerDef` is classified as head-attached when its `defName` ends with either suffix (case-insensitive):

- `_Overhead`
- `_EyeCover`

Examples: `LillyClothes_Layer_Overhead`, `MyMod_HeadAccessory_EyeCover`.

The consumer mod still owns the layer Def, label, drawOrder, and assignment to each apparel Def. Framework does not create layers or rewrite apparel XML.

## Public classification API

```csharp
using Lilly.Framework.Application;
using Verse;

bool isHeadAttached = EquipmentApparelLayerUtility.IsHeadAttachedLayer(layer);
```

The method returns true for the two vanilla layers and for custom layers following the suffix convention. Its classification result is independent of the global rendering toggle, so consumer UI and domain rules remain stable when the player disables the compatibility patch.

## Framework Mod Options

The **Enable custom *_Overhead / *_EyeCover head layers** option is enabled by default.

- Enabled: the Framework render patch treats custom suffix layers like vanilla Overhead/EyeCover and connects their apparel render nodes to the head node.
- Disabled: only the vanilla Overhead and EyeCover comparisons remain active. Custom suffix layers follow the game's original non-head-layer path.
- Vanilla Overhead and EyeCover behavior is never disabled.
- The setting is read when apparel render nodes are generated. Existing worn apparel may need its render nodes refreshed before the change is visible; no game restart is required.

The Framework installs the render patch once through its normal Harmony bootstrap. The option changes the runtime predicate used by the transpiler, so consumer mods do not need to install or toggle their own Harmony patches.

## Consumer requirements

1. Keep `Lilly.Framework` as a required dependency and load after it.
2. Define custom layer names ending in `_Overhead` or `_EyeCover`.
3. Assign the custom layer to apparel in the consumer mod's Defs.
4. Use `EquipmentApparelLayerUtility.IsHeadAttachedLayer` for any code that needs to classify those layers.
5. Do not duplicate the Harmony transpiler in the consumer mod.

A future `LillyRandomApparel_Layer_Overhead` or `LillyRandomApparel_Layer_EyeCover` definition will be handled automatically while the Framework option is enabled.

## Verification checklist

- Vanilla Overhead apparel remains attached to the head.
- Vanilla EyeCover apparel remains attached to the head.
- A custom `*_Overhead` layer attaches to the head while enabled.
- A custom `*_EyeCover` layer attaches to the head while enabled.
- Disabling the option restores the original non-head behavior for custom suffix layers without changing vanilla behavior.
- A custom layer without either suffix is unaffected.
- The game log contains no missing-transpiler-pattern warning on the supported RimWorld 1.7 build.
