[AI Work Guide](AI_WORK_GUIDE.md) | [Shared development rules](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[한국어](README.ko.md)

# Lilly Framework

Lilly Framework provides reusable equipment and apparel settings UI and application code for RimWorld 1.7 mods.

## Features

- Shared Stat Base / Factor / Offset editor with Keep Original, Set Value, and Remove Original modes per StatDef.
- Selectors for ThingCategoryDef, Trade Tags, Apparel Tags, BodyPartGroupDef, and ApparelLayerDef.
- Fixed crafting materials and counts, StuffCategory, Stuff count, product count, and work amount.
- Recipe worktable modes: Keep Original, Add, Replace, and None.
- Melee and ranged weapon setting controls.
- Optional custom ApparelLayerDef registration and per-Def draw-order overrides.
- Mod-grouped definition lists, search, multi-selection, and preservation of unavailable saved entries.
- Per-tab copy/paste and named template save/load.
- In-place Modify applier with runtime original-state snapshots.
- Shared StatFactor and apparel layer sorting Harmony patches.

## Omitting common tabs

Hosts choose common tabs through the EquipmentSettingsFeatures flags. A feature not enabled is removed from the tab bar and its saved values are not applied to Defs. Re-enabling the feature makes the saved values available again.

TargetPicker shows a source selector on the left. Without it, the entire host-provided target list is used.

## Inserting host-owned tabs

A host may return multiple EquipmentSettingsTab objects.

- First: before all common tabs.
- Before: before a selected common tab.
- After: after a selected common tab.
- Last: after all common tabs.

Use a host-specific package identifier in custom tab IDs to avoid collisions. Each custom tab can provide a drawing callback and a visibility predicate. Anchors are resolved against the full common-tab order even when the anchor tab is hidden.

## Integrating a host mod

Reference Lilly.Framework.dll and declare a required Lilly.Framework dependency in About.xml. Store EquipmentSettingsProfile inside the host's own ModSettings or preset model.

Example Modify host:

~~~csharp
public sealed class ClothesSettingsHost : EquipmentSettingsHostBase
{
    private readonly LillyClothesMod mod;

    public ClothesSettingsHost(LillyClothesMod mod) => this.mod = mod;

    public override string WindowTitle => "Lilly Clothes";
    public override ModContentPack Content => mod.Content;
    public override EquipmentSettingsProfile Profile => mod.Settings.EquipmentProfile;

    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.Stats
        | EquipmentSettingsFeatures.CraftingMaterials
        | EquipmentSettingsFeatures.CraftingOptions
        | EquipmentSettingsFeatures.RecipeWorktables
        | EquipmentSettingsFeatures.ApparelTags
        | EquipmentSettingsFeatures.BodyParts
        | EquipmentSettingsFeatures.ApparelLayers
        | EquipmentSettingsFeatures.TargetPicker;

    public override IEnumerable<ThingDef> GetTargets() =>
        DefDatabase<ThingDef>.AllDefsListForReading.Where(
            def => def != null && def.apparel != null && def.modContentPack == Content);

    public override IEnumerable<EquipmentSettingsTab> GetCustomTabs()
    {
        yield return new EquipmentSettingsTab(
            "Lilly.Clothes.Visuals",
            "Apparel Visuals",
            DrawVisualSettings,
            EquipmentSettingsTabPlacement.Before,
            EquipmentSettingsTabIds.Stats);
    }

    public override void WriteSettings() => mod.WriteSettings();
}
~~~

Open the window:

~~~csharp
Find.WindowStack.Add(new EquipmentSettingsWindow(host));
~~~

EquipmentSettingsHostBase.ApplyTargets captures each ThingDef's original state on first apply. On later applies it restores that snapshot before applying the shared profile, avoiding cumulative changes. Snapshots are runtime-only and are not persistent backups across game restarts.

## Clone-mode integration

A clone-oriented host such as EDP should override IEquipmentSettingsHost.ApplyTargets rather than using the default EquipmentSettingsHostBase implementation. The host clones the original ThingDef and registers it, then applies shared settings by calling EquipmentSettingsApplier.Apply(clone, Profile, Content, false, EnabledFeatures).

Clone ownership, shortHash assignment, graphic data/cache cloning, generated-Def collision checks, explicit RecipeDef generation/update, and stale generated-Def policy remain host-specific responsibilities. The current framework applier synchronizes existing implied recipes but does not provide a general explicit RecipeDef cloning/deletion engine equivalent to EDP.

## Saved data

EquipmentSettingsProfile implements IExposable. Definition references are stored as defName strings, so saved choices are not erased when a supplying mod is temporarily unavailable. The UI displays unresolved entries as missing values. Disabling a tab or feature does not remove the profile data.

The host owns serialization:

~~~csharp
Scribe_Deep.Look(ref equipmentProfile, "equipmentProfile");
if (Scribe.mode == LoadSaveMode.PostLoadInit)
{
    equipmentProfile ??= new EquipmentSettingsProfile();
    equipmentProfile.EnsureDefaults();
}
~~~

## Limitations and cautions

- The current applier modifies an existing ThingDef. It does not register cloned ThingDefs.
- Modify snapshots are runtime-memory only. Hosts requiring restoration across game or process restarts need their own persisted snapshot strategy.
- Hosts must strictly scope target lists, especially when modifying other mods' Defs.
- Explicit RecipeDefs that do not come from a recipeMaker must be handled by the host.
- Framework Harmony patches register when the framework assembly loads. They do nothing for Defs without the corresponding extension.
- Calculation order with other Harmony patches on StatWorker requires in-game compatibility testing.
- This is the initial framework integration. Migration of EDP/Clothes, save-data migration, actual game loading, UI interaction, and bulk-application testing are not performed by this repository's initial commit.

## Build

Run Build.bat from the repository root. A RimWorld 1.7 installation requires .NET SDK 10 or newer, Assembly-CSharp.dll, UnityStubs.dll, and the RimWorld 1.7 Harmony 3.0 assembly. GitHub Actions builds Release using the RimWorldModBase reference DLLs and updates Assemblies/Lilly.Framework.dll.

## Development status

The initial implementation includes the common settings model, editor UI, in-place Modify applier, runtime snapshots, and shared Harmony utilities. Actual RimWorld loading, UI interaction, bulk target application, and integration with Clone hosts still require validation.

[Copyright and License]
Copyright holder: Lilly
License: This repository has no LICENSE file and does not declare an open-source license.