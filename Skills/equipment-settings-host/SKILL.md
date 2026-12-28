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
- Source/UI/EquipmentSettingsCommonTabDrawer.cs
- Source/UI/EquipmentSettingsWindow.cs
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

프로필은 Def 참조의 대부분을 DefName 문자열로 저장하므로 미설치 모드의 항목도 데이터에서 임의로 제거하지 않습니다. 비교 Def의 식별 등 동명 Def 구분이 필요한 필드는 PackageId도 함께 사용합니다. 공통 창의 의상 외형 체크박스는 값이 바뀌는 즉시 `Host.WriteSettings()`를 호출해 프리셋 프로필에 반영합니다.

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

TargetPicker의 선택 상태는 Framework가 자동으로 세이브별 저장소에 보관합니다. 최초 접근 시 전체 대상을 선택하며, 사용자가 선택/해제한 상태는 같은 세이브에서 창을 닫고 다시 열어도 복원됩니다. 저장 후 새로 추가된 Def는 기본 선택 상태로 추가하고, 기존에 알고 있던 해제 Def는 해제 상태를 유지합니다. 메인 메뉴에서 게임 없이 연 경우에는 현재 애플리케이션 세션에서만 상태가 유지됩니다. 상단의 전체 선택/해제 버튼은 검색·모드·카테고리 필터와 무관하게 GetTargets 전체를 처리합니다. 모드/카테고리 그룹 행과 개별 타일의 체크박스는 표시 범위만 변경합니다.

GetTargets는 기본적으로 본인 모드 Def만 반환하도록 범위를 정합니다. 외부 모드 Def를 수정하는 경우 명시적인 opt-in 정책과 복원 전략이 필요합니다.

### 탭별 독립 적용

`EquipmentSettingsProfile.DisabledTabIds`는 일괄 적용에서 제외할 공통 탭 ID 목록입니다. 기본값은 빈 목록이므로 기존 프로필은 모든 지원 탭을 적용합니다. 탭별 복사 / 붙여넣기 및 템플릿은 각 탭의 설정값만 다루며, 적용 포함 여부는 프로필의 독립 상태로 유지됩니다. UI에서는 현재 탭 복사 / 현재 탭 붙여넣기 / 현재 탭 저장 / 현재 탭 불러오기를 공용 하단 도구 모음에 배치하고, 현재 프리셋 지정 버튼 바로 왼쪽에 표시합니다. 탭 상단에 적용 포함 / 제외 버튼을 만들지 않습니다. 탭을 우클릭하면 공통 탭 체크 목록 창을 열고 체크를 즉시 DisabledTabIds에 저장합니다. 현재 탭 불러오기 메뉴는 현재 모드의 저장 항목과 동일 탭을 저장한 다른 모드 항목을 함께 표시합니다. 다른 모드 항목에 마우스를 올리면 해당 모드의 저장 목록을 하위 메뉴로 엽니다. 표시에는 모드 이름과 PackageId를 사용하고, 불러오기는 현재 탭 설정만 교체합니다. ThingCategory, Trade Tags, Apparel Tags, Body Parts, Stuff Categories, Apparel Layers, Stats, Crafting Materials, RecipeWorktables 안에는 현재 탭 Save/Load와 중복되는 목록별 Save/Load UI를 추가하지 않습니다. 적용 방식·검색·필터는 고정 폭의 한 줄 도구 그룹으로 배치하고, 검색창이 행 전체를 차지하지 않게 합니다. 버튼 라벨은 짧게 유지하며 전체 설명은 툴팁에 둡니다. 스탯 모드 버튼과 값 입력은 같은 행에 배치합니다.

`EquipmentSettingsHostBase`는 `IEquipmentSettingsTabApplyHost`를 구현합니다.

- `ApplyTargetsForTab(targets, tabId)`: 현재 탭의 기능만 추가 적용합니다. 해당 대상에 이전 적용 기록이 있으면 기존에 적용된 다른 탭의 기능도 합쳐 원본 스냅샷에서 다시 적용하므로 다른 탭의 변경이 사라지지 않습니다.
- `ApplyTargetsForEnabledTabs(targets)`: 각 대상에 연결된 프로필의 적용 포함 탭을 다시 계산해 적용합니다. 제외된 탭은 원본 스냅샷으로 복원됩니다.
- `IEquipmentSettingsApplyCancellationHost`: 원본 런타임 스냅샷을 추적하는 Modify 호스트에 적용 취소 UI를 제공합니다. `EquipmentSettingsHostBase`는 `HasAppliedChanges`와 `CancelAppliedChanges()`를 구현하며, 취소 시 추적 중인 대상 Def 및 implied RecipeDef를 원본으로 복원하고 프로필·프리셋 값은 변경하지 않습니다. 스냅샷은 현재 실행 세션에만 존재하므로 게임 재시작 후에는 이전 적용을 취소할 수 없습니다. 자체 Clone 또는 별도 적용 경로는 자체 취소 정책을 구현해야 합니다.
- 공통 설정 창 하단 도구 모음은 가로 공간이 충분하면 한 줄, 좁은 창에서는 두 줄로 표시합니다. 취소 버튼은 원본 스냅샷이 있는 호스트에서만 활성화됩니다.
- 기본 `ApplyTargets(targets)` 역시 프로필별 적용 포함 상태를 사용합니다. 세이브 로드 / 설정 복원 시에도 제외된 탭이 다시 적용되지 않습니다.

`EquipmentSettingsWindow`는 탭을 우클릭해 열린 체크 목록에서 각 공통 탭의 일괄 적용 포함 상태를 독립적으로 저장하고, 하단에서 `현재 탭만 적용` 또는 `활성 탭 일괄 적용`을 실행합니다. 현재 탭 적용은 누적 방식이고, 활성 탭 일괄 적용은 체크 상태를 기준으로 하는 정확한 재계산 방식입니다. 따라서 체크를 해제한 탭의 제외 상태를 실제 Def에 반영하려면 활성 탭 일괄 적용을 실행해야 합니다.

`IEquipmentSettingsHost`를 직접 구현하고 `EquipmentSettingsHostBase`를 상속하지 않는 호스트는 `IEquipmentSettingsTabApplyHost`도 구현해야 독립 적용 UI를 제공합니다. 소비 모드가 `ApplyTargets`를 재정의하더라도 `base.ApplyTargets(targets)`를 호출하면 탭별 기능 마스크가 보존됩니다. `EquipmentSettingsHostBase`의 인터페이스 진입점은 기존 가상 `ApplyTargets` 호출을 통과하므로 소비 모드의 후처리 경로도 유지됩니다.

## Focused Host: 외부 모드 소유 Def 한정 편집

소비 모드가 자신의 Mod Options에서 특정 Def만 편집하는 경우, 다른 모드의 전체 Apparel Preset Manager에 대상을 섞지 않고 별도의 Focused Host를 둡니다. 현재 공개 API로도 다음 형태를 직접 구현할 수 있습니다.

~~~csharp
public sealed class FocusedRecipeHost : EquipmentSettingsHostBase
{
    private readonly MyMod mod;
    public FocusedRecipeHost(MyMod mod) => this.mod = mod;

    public override string WindowTitle => "My Recipe Worktable Settings";
    public override ModContentPack Content => mod.Content;
    public override EquipmentSettingsProfile Profile => mod.Settings.RecipeProfile;
    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.RecipeWorktables;

    public override IEnumerable<ThingDef> GetTargets()
    {
        ThingDef target = DefDatabase<ThingDef>.GetNamedSilentFail("MyMod_Apparel");
        if (target != null && target.modContentPack == Content && target.recipeMaker != null)
            yield return target;
    }

    public override void WriteSettings() => mod.WriteSettings();
}

// Mod Options의 실제 사용자 동작에서 호출합니다.
Find.WindowStack.Add(new EquipmentSettingsWindow(new FocusedRecipeHost(mod)));
~~~

규칙:
- Profile은 소비 모드가 소유한 ModSettings에 저장합니다. Framework 설정이나 다른 모드의 프리셋 라이브러리를 빌려 쓰지 않습니다.
- GetTargets()는 정확한 소유 ModContentPack 또는 PackageId를 검사합니다. 이름이 같은 외부 Def를 포함하면 안 됩니다.
- TargetPicker를 켜지 않으면 대상 선택 탭 없이 호스트가 반환한 Def만 설정 창에 전달됩니다.
- 작업대 종류 선택만 필요하면 RecipeWorktables만 활성화합니다. 적용 시 recipeMaker.recipeUsers, implied RecipeDef 및 캐시가 동기화됩니다.
- 이 기능은 레시피가 유효한 작업대 종류를 설정합니다. 이미 맵에 배치된 모든 Building_WorkTable.BillStack에 Bill을 추가하거나 삭제하지 않습니다. 플레이어는 선택된 작업대에서 RimWorld 기본 Bill UI로 필요한 Bill을 추가합니다.
- 소비 모드가 Framework 없이도 독립 동작해야 한다면 기본 XML recipeUsers를 유지하고, Framework 창 호출은 소비 모드가 별도로 선택적 통합해야 합니다.

향후 EquipmentSettingsFocusedHost 편의 API를 추가해 위의 대상 제공·프로필 저장·기능 플래그 연결 반복을 줄이는 것이 REQ-27의 Framework 공통 작업입니다. 이 편의 API는 아직 구현되지 않았으므로 위 예시처럼 현재 공개된 EquipmentSettingsHostBase를 사용합니다.

## 4. 공통 목록 탐색과 활성/비활성 필터

공통 선택 탭은 목록별 독립 상태 필터를 제공합니다. 일반 목록은 고정 폭 검색 / 필터 그룹을 사용하고, Stats와 RecipeWorktables는 항목 제목 오른쪽에 전체 / 체크됨 / 체크 안 됨 버튼을 나란히 표시합니다.

1. **전체**: 활성 항목과 비활성 항목을 모두 표시.
2. **체크됨**: 현재 프로필에서 선택/설정된 항목만 표시.
3. **체크 안 됨**: 현재 프로필에서 선택/설정되지 않은 항목만 표시.

이 필터는 보기만 변경하며 프로필 값을 바꾸지 않습니다. 실제 설정 변경은 오른쪽 항목 열의 체크박스나 스탯 모드 컨트롤로 수행합니다. 각 공통 목록은 서로 독립적인 필터 상태를 가집니다. Stats 도구 줄은 비교 Def 선택·해제와 고정 폭 검색창을 같은 줄에 둡니다. RecipeWorktables는 제작대 적용 방식 왼쪽, 검색 / 필터 그룹 오른쪽으로 배치합니다. 검색 입력과 버튼은 남는 줄 전체 폭으로 늘리지 않습니다.

모드 / 카테고리 / 항목 각 열은 해당 열 내부에 독립 세로 스크롤을 둡니다. 공통 탭은 Framework 바깥 스크롤 래퍼를 끄고 실제 표시 영역 전체를 ModCategoryTreeDrawer에 전달합니다.

### 모드 / 카테고리 / 항목 열

분류 데이터가 있는 목록에는 3열 탐색기를 사용합니다.

| 탭 / 목록 | 모드 열 | 카테고리 열 |
|---|---|---|
| 제작 재료 | ThingDef 소유 모드 | ThingCategoryDef 및 상위 카테고리 |
| 스탯 | StatDef 소유 모드 | StatCategoryDef |
| ThingCategoryDef | 카테고리 Def 소유 모드 | ThingCategoryDef 상위 계층 |
| 레시피 작업대 | 작업대 ThingDef 소유 모드 | 작업대 ThingCategoryDef 및 상위 카테고리 |
| Trade Tags / Apparel Tags | 해당 태그를 사용하는 ThingDef의 모드 | 태그를 사용하는 ThingDef들의 ThingCategoryDef 합집합 |

모드 열이나 카테고리 열의 행은 오른쪽 목록을 좁히는 탐색 필터입니다. 각 행의 선택 개수 요약은 해당 그룹 안에서 현재 설정된 항목 수를 보여줍니다. All 행을 선택하면 해당 열의 제한을 해제합니다.

자체 카테고리 계층이 없는 목록에는 임의의 카테고리를 만들지 않고 2열을 사용합니다.

| 탭 / 목록 | 탐색 구조 | 활성 상태 판정 |
|---|---|---|
| StuffCategory | 모드 / 항목 | StuffCategoryDefName이 프로필 목록에 존재 |
| BodyPartGroup | 모드 / 항목 | BodyPartGroupDefName이 프로필 목록에 존재 |
| ApparelLayer | 모드 / 항목 | ApparelLayerDefName이 프로필 목록에 존재 |
| Trade / Apparel Tags | 모드 / 항목 또는 ThingCategory가 있는 경우 3열 | 해당 태그 문자열이 프로필 목록에 존재 |
| Stats | 모드 / StatCategory / 항목 | Base, Factor, Offset 중 하나라도 KeepOriginal 이외의 모드 |

스탯의 활성화됨은 개별 StatDef에 명시적 설정이 존재한다는 뜻입니다. 전역 ClearOriginalStats 옵션 자체가 모든 StatDef를 활성화 상태로 바꾸지는 않습니다.

검색은 표시 이름, DefName/키, 모드 이름 및 사용 가능한 카테고리 경로를 대상으로 합니다. 모드와 카테고리 필터는 현재 검색 및 활성/비활성 결과 안에서만 선택지를 보여줍니다.

### 누락된 저장 항목

저장된 Def나 재료가 현재 로드된 모드 목록에서 사라진 경우, 기본 전체 목록 또는 활성화됨 보기에서 누락 항목으로 계속 표시합니다. 좁은 모드/카테고리 필터나 비활성화됨 필터를 적용하면 누락 항목은 그 범위에 해당하지 않으므로 숨깁니다. 누락 항목 체크를 해제하면 호스트 프로필에서 해당 저장값을 제거합니다.

이 공통 UI 동작은 EquipmentSettingsCommonTabDrawer가 렌더링하는 Framework 탭에 적용됩니다. GetCustomTabs()로 등록한 호스트 전용 탭에는 자동 적용되지 않으며, 그 UI와 상태 필터는 호스트가 소유합니다.


### 다른 창에서 재사용하는 모드 / 카테고리 계층 선택기

공통 선택 목록의 모드·카테고리 탐색은 독립 공개 UI 컴포넌트인 `Lilly.Framework.UI.ModCategoryTreeDrawer`를 사용합니다. EDP 제작 재료 탭처럼 왼쪽 카테고리 창에 부모·자식 트리를 표시하고, 선택한 부모 카테고리의 모든 하위 항목을 오른쪽 목록에 표시합니다. 가지가 있는 카테고리는 바닐라 Reveal/Collapse 화살표로 접고 펼칩니다. 모드 열은 별도 탐색 열로 앞에 배치됩니다. 카테고리를 여러 단계로 전환하는 버튼을 만들거나 소비 모드마다 트리 UI를 다시 구현하지 않습니다. 독립 창/탭에서 사용하는 전체 API는 [Category tree picker SKILL](../category-tree-picker/SKILL.md)을 참조합니다.

주요 API:
- `ModCategoryTreeNode(key, label, parentKey)`: 임의의 카테고리 트리 노드. 부모는 `parentKey`로 연결합니다.
- `ModCategoryTreeItem<TValue>`: 항목의 안정 키, 표시 이름, 모드 키/이름, 값, 카테고리 키, 검색용 문자열을 전달합니다.
- `ModCategoryTreeState`: 검색문, 활성 상태 필터, 선택된 모드/카테고리, 각 열의 스크롤 및 접힌 카테고리 키를 보관합니다. 반드시 독립 선택기마다 필드로 하나씩 생성합니다. 기본은 모두 펼침이고 `CollapsedCategoryKeys`에 들어간 키만 접힙니다. `sourceItems`와 `sourceCategories`를 동일한 `List` 인스턴스로 유지하면 정렬·카테고리 조회·기본 탐색 데이터를 상태별로 캐시합니다.
- `ModCategoryTreeFactory.FromThingCategories`: ThingCategoryDef 목록과 조상으로 계층 노드를 자동 생성합니다. Vanilla Root는 탐색 트리에서 제외합니다.
- `ModCategoryTreeFactory.GetThingCategoryKeys`: 항목에 직접 연결된 ThingCategoryDef의 안정 키를 반환합니다.
- `ModCategoryTreeDrawer.DrawSearchAndFilter`: 검색과 전체 / 활성화됨 / 비활성화됨 필터 UI를 그립니다.
- `ModCategoryTreeDrawer.Draw`: 모드 / 계층 카테고리 / 항목의 3열 UI를 렌더링합니다. `showModColumn: false`로 카테고리 / 항목 2열을 구성할 수 있습니다. 항목 선택, 그룹 선택 개수, 현재 표시 결과 전체 선택/해제, 사용자 지정 항목 행을 지원합니다.
- `SetCategoryExpanded`, `IsCategoryExpanded`, `SetAllCategoriesExpanded`는 접힘 상태를 관리합니다. 검색 중에는 일치하는 조상 경로를 임시 확장하며 접힘 설정 자체는 보존합니다.
- 재사용 중인 `List`의 내부 항목을 수정했다면 다음 `Draw` 전에 `state.InvalidateDataCache()`를 호출합니다. 새로운 `List` 인스턴스를 전달하면 캐시는 자동으로 다시 만들어집니다.

예시:

~~~csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Core;
using Lilly.Framework.UI;
using RimWorld;
using Verse;

// Window의 필드로 보관합니다. 매 프레임 새로 만들지 않습니다.
private readonly ModCategoryTreeState materialPickerState =
    new ModCategoryTreeState();
private readonly HashSet<string> selectedDefKeys =
    new HashSet<string>(StringComparer.Ordinal);
private List<ThingDef> cachedMaterials;
private List<ModCategoryTreeNode> cachedCategoryNodes;
private List<ModCategoryTreeItem<ThingDef>> cachedMaterialItems;

private void DrawMaterialPicker(Rect searchRect, Rect pickerRect)
{
    cachedMaterials ??= DefDatabase<ThingDef>.AllDefsListForReading
        .Where(def => def != null && def.category == ThingCategory.Item
            && def.apparel == null && def.equipmentType == EquipmentType.None)
        .ToList();

    cachedCategoryNodes ??= ModCategoryTreeFactory.FromThingCategories(
        DefDatabase<ThingCategoryDef>.AllDefsListForReading);

    cachedMaterialItems ??= cachedMaterials.Select(def =>
        new ModCategoryTreeItem<ThingDef>(
            DefIdentity.GetKey(def),
            def.LabelCap.ToString(),
            DefSelectionUtility.GetModGroupKey(def),
            DefSelectionUtility.GetModGroupLabel(def),
            def,
            ModCategoryTreeFactory.GetThingCategoryKeys(def.thingCategories),
            new[] { def.defName }))
        .ToList();

    // HashSet은 Window/Settings가 소유하고, 선택 변경 후 저장 시점도 호스트가 결정합니다.
    ModCategoryTreeDrawer.DrawSearchAndFilter(searchRect, materialPickerState);
    ModCategoryTreeDrawer.Draw(
        pickerRect, cachedMaterialItems, cachedCategoryNodes,
        selectedDefKeys, materialPickerState);
}
~~~

커스텀 행에서 재료 수량 등 추가 필드를 편집하려면 `drawItem` 콜백을 전달합니다. 콜백의 `setSelected(bool)`를 호출하면 선택 집합과 `setItemSelected` 콜백이 함께 갱신됩니다. 기본 행은 체크박스이며, `drawItemHeader`와 `itemRowHeight`로 열 머리글과 행 높이를 지정할 수 있습니다.

카테고리 노드는 ThingCategoryDef에 한정되지 않습니다. StatCategoryDef 등 다른 계층은 `ModCategoryTreeNode`를 직접 만들어 전달할 수 있습니다. 항목에 여러 카테고리 키를 부여하면 여러 카테고리 아래에 나타나며, 부모 행에는 자손 항목 전체가 집계됩니다. 카테고리 없는 목록에는 카테고리 열이 자동으로 생략됩니다.

`ModCategoryTreeDrawer`는 UI 표시와 임시 탐색 상태만 소유합니다. Def 목록 구성, 선택 키 저장, 값 편집, 설정 저장, 게임별 유효성 검사는 호스트 모드 책임입니다.

## 5. 자체 탭 삽입

~~~csharp
public override IEnumerable<EquipmentSettingsTab> GetCustomTabs()
{
    yield return new EquipmentSettingsTab(
        "Lilly.MyMod.VisualOptions",
        "Visual options",
        DrawVisualOptions,
        EquipmentSettingsTabPlacement.After,
        EquipmentSettingsTabIds.Stats);

    // Full-pane dashboard with its own internal scroll areas.
    yield return new EquipmentSettingsTab(
        "Lilly.MyMod.TextureLibrary",
        "Texture library",
        DrawTextureLibrary,
        EquipmentSettingsTabPlacement.After,
        EquipmentSettingsTabIds.RecipeWorktables,
        useFrameworkScroll: false);
}
~~~

탭 배치: First, Before, After, Last. Before/After는 공통 탭 ID를 anchorTabId로 사용합니다. 같은 위치는 Order와 등록 순서로 정렬됩니다. 자체 탭 ID는 충돌하지 않도록 모드 고유 접두사를 포함합니다.

DrawContent는 UnityEngine.Rect와 EquipmentSettingsContext를 받습니다. 렌더 콜백은 UI 호출 중 RimWorld GUI API만 사용하고 다른 창이나 스크롤 상태는 호스트가 관리합니다.

기본값인 `useFrameworkScroll: true`에서는 Framework가 탭별 스크롤 영역을 제공합니다. 아이콘 그리드, 3열 탐색기, 여러 개의 독립 스크롤 목록처럼 화면 전체를 사용하는 대시보드형 탭은 `useFrameworkScroll: false`로 등록할 수 있습니다. 이 경우 DrawContent에 실제로 보이는 콘텐츠 Rect를 전달하며, 필요한 내부 스크롤은 호스트가 직접 구현합니다.

호스트가 창을 여는 동안에만 필요한 임시 편집 상태를 관리한다면 `IEquipmentSettingsWindowLifecycleHost`를 구현합니다. 창 생성 시 `OnEquipmentSettingsWindowOpened()`, 닫힐 때 `OnEquipmentSettingsWindowClosing()`이 호출됩니다. 설정 저장은 별도로 `WriteSettings()`에서 처리합니다.

## 6. Clone 방식 호스트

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

## 7. 레시피와 작업대 연결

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


## Separate TargetPicker candidate sets

A host can expose a picker-only candidate set without changing the definitions edited by the common settings tabs. Implement IEquipmentSettingsTargetPickerProvider when preset assignment targets differ from IEquipmentSettingsHost.GetTargets():

~~~csharp
public override IEnumerable<ThingDef> GetTargets()
{
    // Defs that the Stats / RecipeWorktables tabs actually edit.
    yield return randomApparelTemplateDef;
}

public IEnumerable<ThingDef> GetTargetPickerTargets()
{
    // Defs that can be assigned to an EquipmentPresetDefinition.
    return DefDatabase<ThingDef>.AllDefsListForReading.Where(IsSupportedTarget);
}
~~~

The common TargetPicker displays GetTargetPickerTargets(), while EquipmentSettingsContext.SelectedTargets and the Apply buttons continue to use GetTargets(). The footer Assign Targets to Active Preset action assigns the selected picker candidates through EquipmentPresetLibrary.AssignTarget. host.WriteSettings() is called after assignment, allowing the host to synchronize Def-level opt-in components or other preset-managed metadata. When this interface is not implemented, the legacy behavior is unchanged: GetTargets() supplies both picker candidates and the definitions edited by settings tabs.

GetTargetPickerTargets() must return only supported, explicitly intended candidates. The Framework does not infer mod ownership or automatically mutate candidate Defs.


The provider also declares SelectAllTargetsByDefault. Set it to false when selecting every possible Def by default could cause broad or unintended assignments. New candidates follow this policy as well; a previously known, deliberately cleared candidate remains cleared. Hosts that do not implement the optional provider retain the legacy select-all default.


## Required component targets and coverage navigation

Hosts can implement `IEquipmentSettingsTargetPickerRequiredSelectionProvider.GetRequiredTargetPickerTargets()` for candidate Defs that must always participate in the active preset assignment. The Framework adds them to the persisted selected set, restores them as selected even if an older save had cleared them, and preserves them through Select All / Clear All and group-level bulk actions. Their item tiles display a checked checkbox with the required-selection tooltip.

The shared TargetPicker is a four-column view: mod, hierarchical ThingCategoryDef, target-item grid, and covered parts. The covered-parts column groups candidates by the actual `ApparelProperties.bodyPartGroups` metadata, and does not infer coverage from labels or apparel layers. Defs without coverage groups remain available in a separate entry. The target-item header reuses the public `ModCategoryTreeDrawer.DrawSelectionStatusFilters(Rect, DefSelectionFilter, Action<DefSelectionFilter>)` method, so All / Checked / Unchecked button visuals stay identical across Framework selection lists.
