---
name: lilly-framework-equipment-settings-host
description: RimWorld 1.7 장비·의류 모드에 Lilly Framework 공통 설정 탭, 대상 선택기, Modify 또는 Clone 적용기, 자체 탭 및 레시피 작업대 연결을 통합할 때 사용합니다.
---

# Equipment settings host

## 사용 목적

장비·의류 ThingDef의 공통 설정을 편집·적용하는 소비 모드가 EquipmentSettingsWindow와 공통 프로필을 호스트할 때 사용합니다.

주요 네임스페이스:
- Lilly.Framework
- Lilly.Framework.Settings
- Lilly.Framework.Integration
- Lilly.Framework.Application
- Lilly.Framework.UI

주요 소스:
- Source/Integration/EquipmentSettingsHost.cs
- Source/Integration/EquipmentSettingsPresetHost.cs
- Source/Settings/EquipmentSettingsModels.cs
- Source/Core/EquipmentSettingsFeatures.cs
- Source/Application/EquipmentSettingsApplier.cs
- Source/Application/EquipmentDefCloneService.cs
- Source/Application/EquipmentRecipeUtilities.cs
- Source/UI/EquipmentSettingsTabRegistry.cs

## 1. 프로필을 호스트 설정에 저장

EquipmentSettingsProfile은 IExposable입니다. 소비 모드가 자체 ModSettings 안에 소유·저장합니다.

~~~csharp
public override void ExposeData()
{
    base.ExposeData();
    Scribe_Deep.Look(ref equipmentProfile, "equipmentProfile");

    if (Scribe.mode == LoadSaveMode.PostLoadInit)
    {
        equipmentProfile ??= new EquipmentSettingsProfile();
        equipmentProfile.EnsureDefaults();
    }
}
~~~

프로필은 Def 참조의 대부분을 DefName 문자열로 저장하므로 미설치 모드의 항목도 데이터에서 임의로 제거하지 않습니다. 비교 Def의 식별 등 동명 Def 구분이 필요한 필드는 PackageId도 함께 사용합니다.

## 2. Modify 호스트

~~~csharp
public sealed class MyEquipmentHost : EquipmentSettingsHostBase
{
    private readonly MyMod mod;

    public MyEquipmentHost(MyMod mod) => this.mod = mod;

    public override string WindowTitle => "My Equipment";
    public override ModContentPack Content => mod.Content;
    public override EquipmentSettingsProfile Profile => mod.Settings.EquipmentProfile;

    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.Stats
        | EquipmentSettingsFeatures.CraftingMaterials
        | EquipmentSettingsFeatures.CraftingOptions
        | EquipmentSettingsFeatures.RecipeWorktables
        | EquipmentSettingsFeatures.TargetPicker;

    public override IEnumerable<ThingDef> GetTargets() =>
        DefDatabase<ThingDef>.AllDefsListForReading.Where(
            def => def != null && def.modContentPack == Content
                && (def.IsApparel || def.IsWeapon));

    public override void WriteSettings() => mod.WriteSettings();
}
~~~

열기:

~~~csharp
Find.WindowStack.Add(new EquipmentSettingsWindow(host));
~~~

EquipmentSettingsHostBase는 Modify 전용 편의 구현입니다.

- 최초 적용 시 원본 ThingDef 상태를 런타임 스냅샷으로 캡처.
- 재적용 전 원본을 복원한 뒤 현재 프로필을 적용해 누적 변경 방지.
- 이전 적용 대상에서 빠진 Def는 저장된 스냅샷으로 복원.
- 실제 적용은 EquipmentSettingsApplier를 호출.

스냅샷은 메모리 전용이며 세이브나 게임 재시작을 넘어 유지되지 않습니다. 대상 Def 목록은 호스트가 엄격하게 제한해야 합니다.

## 3. 기능 플래그 및 TargetPicker

EquipmentSettingsFeatures 비트 플래그로 공통 탭을 선택합니다. 호스트가 활성화하지 않은 기능은 UI에서 제외되고 그 설정값도 Def에 적용되지 않지만 프로필 데이터는 지워지지 않습니다.

TargetPicker를 활성화하면 적용 대상은 별도 좌측 패널이 아니라 공통 설정 창의 **적용 대상 탭**으로 표시됩니다. 창에서 사용자가 고른 대상만 ApplyTargets로 전달합니다. TargetPicker가 꺼져 있으면 호스트의 GetTargets 전체를 대상으로 사용합니다.

GetTargets는 기본적으로 본인 모드 Def만 반환하도록 범위를 정합니다. 외부 모드 Def를 수정하는 경우 명시적인 opt-in 정책과 복원 전략이 필요합니다.

## 4. 자체 탭 삽입

~~~csharp
public override IEnumerable<EquipmentSettingsTab> GetCustomTabs()
{
    yield return new EquipmentSettingsTab(
        "Lilly.MyMod.VisualOptions",
        "Visual options",
        DrawVisualOptions,
        EquipmentSettingsTabPlacement.After,
        EquipmentSettingsTabIds.Stats);
}
~~~

탭 배치: First, Before, After, Last. Before/After는 공통 탭 ID를 anchorTabId로 사용합니다. 같은 위치는 Order와 등록 순서로 정렬됩니다. 자체 탭 ID는 충돌하지 않도록 모드 고유 접두사를 포함합니다.

DrawContent는 UnityEngine.Rect와 EquipmentSettingsContext를 받습니다. 렌더 콜백은 UI 호출 중 RimWorld GUI API만 사용하고 다른 창이나 스크롤 상태는 호스트가 관리합니다.

## 5. Clone 방식 호스트

Clone 방식은 원본 Def를 직접 수정하지 않고 새 generated ThingDef를 만드는 모드에 사용합니다. 이 경우 기본 Modify ApplyTargets를 그대로 사용하지 말고 clone lifecycle을 호스트가 소유합니다.

~~~csharp
EquipmentDefCloneResult result = EquipmentDefCloneService.CreateAndApply(
    source,
    "MyMod_Custom_" + source.defName,
    source.label + " Custom",
    Content,
    profile,
    features,
    synchronizeImpliedRecipes: true,
    explicitRecipeHandler: SyncExplicitRecipes,
    updateExisting: true);
~~~

Clone service 제약:

- source, owner, profile이 필요하며 source는 owner 자신의 Def일 수 없습니다.
- cloneDefName은 ASCII 문자로 시작하고 ASCII 문자/숫자/밑줄만 사용할 수 있습니다.
- updateExisting=false가 기본입니다.
- updateExisting=true여도 동일 owner가 소유한 generated ThingDef만 갱신합니다. 외부 모드/Core Def 충돌은 거부합니다.
- ThingDef 주요 그래픽 및 설정 데이터를 복제하지만 모든 모드 고유 필드를 자동으로 깊은 복제하지는 않습니다.
- 기존 implied recipe 동기화를 지원합니다. 독립 explicit RecipeDef 생성/삭제/정리는 호스트 callback 정책입니다.
- callback 실패는 SafeExecutionUtility로 격리되고 반환 적용 결과의 경고를 확인해야 합니다.

EquipmentSettingsApplier.Apply는 이미 등록된 ThingDef에 공통 설정만 적용합니다. Def 복제나 등록은 수행하지 않습니다.

## 6. 레시피와 작업대 연결

EquipmentRecipeUtilities.RegisterImpliedRecipes는 ThingDef.recipeMaker로부터 생성되는 기존 implied RecipeDef의 작업대 연결을 추가하거나 교체합니다.

EquipmentRecipeUtilities.RegisterExplicitRecipes는 지정된 기존 RecipeDef의 recipeUsers를 변경합니다. RecipeDef 자체를 생성하거나 레시피 재료/결과를 만드는 API가 아닙니다.

EquipmentBulkWorktableMode:
- Add: 지정 작업대만 추가. 이미 있으면 중복 추가하지 않음.
- Replace: recipeUsers를 지정 작업대 하나로 교체.

작업대는 ThingDef.IsWorkTable이어야 합니다. WorkGiverDef.fixedBillGiverDefs는 폰 자동 작업 연결이므로 recipeUsers와 별개로 호스트에서 처리합니다.

## 통합 체크리스트

- [ ] Framework DLL 참조와 About.xml 필수 의존성 추가.
- [ ] Profile을 소비 모드 ModSettings 안에 저장하고 PostLoadInit 기본값 보정.
- [ ] EnabledFeatures를 실제 모드 기능에 맞게 최소화.
- [ ] TargetPicker 탭과 다른 탭을 한 창에서 제공.
- [ ] GetTargets에서 수정 대상 범위를 제한.
- [ ] Modify snapshot은 런타임 전용인 점을 명확히 안내.
- [ ] Clone lifecycle과 standalone RecipeDef lifecycle은 호스트가 관리.
- [ ] 실제 게임에서 적용·복원·레시피·캐시 상태 검증.
