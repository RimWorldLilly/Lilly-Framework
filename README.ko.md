[AI 작업 가이드](AI_WORK_GUIDE.md) | [공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[English](README.en.md)

# Lilly Framework

Lilly Framework는 RimWorld 1.7 모드에서 의류와 장비의 공통 설정 UI 및 적용 코드를 재사용하기 위한 프레임워크입니다.

## 제공 기능

- Stat Base / Factor / Offset 공통 편집기. 각 StatDef별 원본 유지, 값 지정, 원본 제거를 지원합니다.
- ThingCategoryDef, Trade Tags, Apparel Tags, BodyPartGroupDef, ApparelLayerDef 선택기.
- 고정 제작 재료와 수량, StuffCategory, Stuff 수량, 제작 수량 및 작업량 편집.
- 레시피 제작대의 원본 유지 / 추가 / 교체 / 사용 안 함.
- 무기 근접·원거리 속성.
- 선택적 커스텀 ApparelLayerDef 등록 및 Def별 drawOrder.
- 모드별 Def 그룹, 검색, 다중 선택, 현재 목록에 없는 저장 항목 보존.
- 탭별 복사 / 붙여넣기 및 이름 지정 템플릿 저장 / 불러오기.
- 런타임 원본 스냅샷 복원 기반 Modify 적용기.
- 공통 StatFactor 및 ApparelLayer 정렬 Harmony 패치.

## 탭 구성과 제외

호스트 모드는 EquipmentSettingsFeatures 비트 플래그로 공통 탭을 선택합니다. 포함하지 않은 기능은 탭 목록에서 완전히 제외되고 해당 기능의 저장값도 Def에 적용하지 않습니다. 탭을 다시 활성화하면 저장된 기존 값을 그대로 사용할 수 있습니다.

예:
- 의류 모드: Stats, CraftingMaterials, CraftingOptions, RecipeWorktables, ApparelTags, BodyParts, ApparelLayers.
- 단순 장비 모드: Stats, CraftingMaterials, CraftingOptions.
- 무기 모드: Stats, CraftingMaterials, CraftingOptions, RecipeWorktables, Weapon, TradeTags.

TargetPicker를 끄면 호스트가 제공한 대상 전체에 공통 설정을 적용합니다. 켜면 창 왼쪽에 대상 선택기가 표시됩니다.

## 자체 탭 삽입

호스트 모드는 하나 이상의 EquipmentSettingsTab을 반환할 수 있습니다.

- First: 공통 탭보다 앞.
- Before: 지정한 공통 탭보다 앞.
- After: 지정한 공통 탭보다 뒤.
- Last: 모든 공통 탭 뒤.

탭 ID는 전역적으로 충돌하지 않도록 호스트 PackageId를 접두사로 사용하는 것을 권장합니다. 자체 탭에는 렌더 함수와 표시 조건을 등록할 수 있습니다. 공통 탭을 제외하더라도 자체 탭의 배치는 원래 공통 탭 순서를 기준으로 유지됩니다.

## 호스트 모드 통합

Lilly.Framework.dll을 프로젝트에 참조하고 About.xml에서 Lilly.Framework에 대한 필수 의존성을 선언합니다. 호스트는 EquipmentSettingsProfile을 자체 ModSettings 또는 프리셋 모델 안에 저장합니다.

기본 Modify 적용 예:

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
            "의상 외형",
            DrawVisualSettings,
            EquipmentSettingsTabPlacement.Before,
            EquipmentSettingsTabIds.Stats);
    }

    public override void WriteSettings() => mod.WriteSettings();
}
~~~

창 열기:

~~~csharp
Find.WindowStack.Add(new EquipmentSettingsWindow(host));
~~~

EquipmentSettingsHostBase.ApplyTargets는 처음 적용할 때 각 ThingDef의 원본 상태를 캡처합니다. 재적용할 때 원본을 복원한 다음 공통 설정을 적용하므로 값을 반복 누적하지 않습니다. 원본 복원은 현재 런타임 세션의 스냅샷을 기준으로 하며 세이브 간 영구 백업은 아닙니다.

## Clone 방식 통합

EDP와 같이 복제 Def를 생성하는 모드는 EquipmentSettingsHostBase.ApplyTargets를 그대로 사용하지 말고 IEquipmentSettingsHost.ApplyTargets를 재정의합니다. 호스트가 먼저 원본 ThingDef를 복제하고 DefDatabase에 등록한 뒤 EquipmentSettingsApplier.Apply(clone, Profile, Content, false, EnabledFeatures)를 호출해 활성화된 공통 기능만 반영할 수 있습니다.

복제 Def의 shortHash, graphic data/cache 복사, Def 소유권 검사, 고유 RecipeDef 생성·갱신, 기존 복제 Def 보존/비활성화는 호스트의 Clone 도메인 책임입니다. 프레임워크의 현재 적용기는 기존 Implied RecipeDef 동기화를 지원하지만 EDP 수준의 범용 명시적 RecipeDef 복제·삭제 정책을 제공하지 않습니다.

## 저장 데이터

프로필은 IExposable이며 Def 참조를 DefName 문자열로 저장합니다. 해당 Def를 제공하는 모드가 비활성화되어도 저장된 이름은 제거하지 않습니다. UI는 현재 찾지 못하는 선택값을 누락 항목으로 보여줍니다. 탭을 제외하거나 기능 플래그를 변경해도 프로필의 설정값은 유지됩니다.

호스트는 프로필을 Scribe로 직접 저장해야 합니다.

~~~csharp
Scribe_Deep.Look(ref equipmentProfile, "equipmentProfile");
if (Scribe.mode == LoadSaveMode.PostLoadInit)
{
    equipmentProfile ??= new EquipmentSettingsProfile();
    equipmentProfile.EnsureDefaults();
}
~~~

## 제한 및 주의

- 대상은 기존 ThingDef입니다. 새로운 복제 ThingDef를 등록하는 전체 Clone 엔진은 제공하지 않습니다.
- Modify 스냅샷은 런타임 메모리에만 존재합니다. 월드·게임 재시작 뒤에도 원본을 복원해야 하는 기능은 호스트가 저장 전략을 별도로 설계해야 합니다.
- 다른 모드의 Def에 적용할 경우 대상 목록을 호스트에서 엄격히 제한해야 합니다.
- recipeMaker가 없는 독립 RecipeDef의 복제·수정은 호스트에서 처리해야 합니다.
- StatFactor와 ApparelLayer 정렬 Harmony 패치는 프레임워크 DLL이 로드되면 등록됩니다. 적용하려는 Def에 해당 Extension이 없으면 아무 동작도 하지 않습니다.
- 같은 StatWorker를 수정하는 다른 Harmony 패치와의 계산 순서는 게임 내에서 검증해야 합니다.
- 현재 구현은 첫 프레임워크 통합 버전입니다. EDP/Clothes로의 실제 이전과 세이브 마이그레이션은 이 저장소만으로 자동 수행되지 않습니다.

## 빌드

저장소 루트에서 Build.bat을 실행합니다. RimWorld 1.7 설치 환경에서는 .NET SDK 10, Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0의 RimWorld 1.7 DLL이 필요합니다. GitHub Actions는 RimWorldModBase의 참조 DLL을 사용해 Release 빌드하고 Assemblies/Lilly.Framework.dll을 갱신합니다.

## 개발 현황

초기 프레임워크 구현은 공통 모델·UI·Modify 적용·스냅샷·Harmony 유틸리티를 포함합니다. 실제 RimWorld 로드, UI 상호작용, 대규모 대상 적용, Clone 모드 통합은 별도 검증이 필요합니다.

[저작권 및 라이선스]
저작권자: Lilly
라이선스: 이 저장소에는 LICENSE 파일이 없으며 별도의 오픈소스 라이선스가 명시되어 있지 않습니다.