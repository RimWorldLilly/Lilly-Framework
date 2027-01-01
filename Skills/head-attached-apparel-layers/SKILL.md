# Head-attached custom apparel layers

RimWorld 1.7 chooses a pawn head render node for vanilla `Overhead` and `EyeCover` apparel. Custom layer classification and render-node routing are owned by **Lilly Apparel Layer Manager**, not Lilly Framework.

## Required dependency and public API

A consumer mod that relies on custom head-attached layers must:

1. Declare package ID `Lilly.ApparelLayerManager` as a required dependency and load after it.
2. Reference `Lilly.ApparelLayerManager.dll`.
3. Use the Manager's public classifier:

```csharp
using Lilly.ApparelLayerManager;
using Verse;

bool isHeadAttached = ApparelLayerRenderUtility.IsHeadAttachedLayer(layer);
```

The Manager's Mod Options window owns the configurable full-name glob patterns. Defaults are `*_Overhead` and `*_EyeCover`; matching is case-insensitive, `*` matches zero or more characters, and `?` matches exactly one character. Vanilla Overhead and EyeCover remain classified as head-attached even when the custom pattern list is empty.

## Framework compatibility

Framework no longer installs a Harmony transpiler for custom head-layer routing and no longer exposes a setting for that behavior. The old setting key is retained as inert serialized compatibility data so existing settings XML remains loadable.

`EquipmentApparelLayerUtility.IsHeadAttachedLayer(layer)` remains public for source compatibility. When Lilly Apparel Layer Manager is loaded it delegates to `ApparelLayerRenderUtility`; without the Manager it falls back to the former vanilla/suffix convention. New integrations must use the Manager API directly so user-configured patterns are respected.

Framework still owns its independent `EquipmentApparelAppearanceExtension.HideBaseBodyWhenWorn` behavior and `EquipmentApparelLayerManager` runtime layer-registration API. These APIs do not perform head render-node routing.

## Verification checklist

- Vanilla Overhead apparel remains attached to the head.
- Vanilla EyeCover apparel remains attached to the head.
- Custom layers matching the Manager patterns attach to the head.
- Empty or edited pattern lists follow the Manager's current settings.
- Unmatched custom layers retain the game's original non-head-layer path.
- Framework alone does not install a duplicate head-layer transpiler.
- Framework's base-body hiding still excludes `PawnRenderNode_Apparel`.
- The game log contains no missing-transpiler-pattern warning on the supported RimWorld 1.7 build.
