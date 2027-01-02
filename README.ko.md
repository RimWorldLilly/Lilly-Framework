[AI 작업 가이드](AI_WORK_GUIDE.md) | [공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[English](README.en.md) | [API 스킬 문서](Skills/README.md) | [소비 모드 통합 가이드](Skills/INTEGRATION_GUIDE.md) | [소비 모드 API 사용 현황](Consumers/README.md)

# Lilly Framework

Lilly Framework는 RimWorld 1.7 모드에서 의류와 장비의 공통 설정 UI 및 적용 코드를 재사용하기 위한 프레임워크입니다.

소비 모드가 소유하는 카테고리·그룹·태그 라벨의 이름과 배경색을 편집하는 공통 API도 제공합니다. `FrameworkLabelEditorWindow`와 `FrameworkColorPickerWindow`는 RimWorld 기본 원반형 HSV 색상 휠, 밝기 조절, 프리셋 팔레트 및 RGB 16진수 입력을 제공합니다. 중복 이름 검사와 저장은 소비 모드 콜백이 담당하며, `FrameworkLabelWidgets.DrawLabel`은 배경 휘도에 따라 검정 또는 흰색 글자색을 자동 선택합니다. 자세한 내용은 [라벨 편집 API 스킬](Skills/label-editing/SKILL.md)을 참고하세요.

## 제공 기능

- Stat Base / Factor / Offset 공통 편집기. 각 StatDef별 원본 유지, 값 지정, 원본 제거를 지원합니다.
- ThingCategoryDef, Trade Tags, Apparel Tags, BodyPartGroupDef, ApparelLayerDef 선택기.
- 고정 제작 재료와 수량, StuffCategory, Stuff 수량, 제작 수량 및 작업량 편집.
- 레시피 제작대의 원본 유지 / 추가 / 교체 / 사용 안 함.
- 무기 근접·원거리 속성.
- 선택적 커스텀 ApparelLayerDef 등록 및 Def별 drawOrder. 착용 의류 정렬 전에 모드 변경으로 해석되지 않는 레이어 참조를 정리하고, 비정상 의류 Def는 안전한 비교자로 처리합니다.
- 커스텀 머리 부착 레이어의 실제 렌더 노드 연결과 패턴 설정은 Lilly Apparel Layer Manager가 소유한다. Framework는 EquipmentApparelLayerManager 런타임 레이어 등록 API와 EquipmentApparelLayerUtility 레거시 호환 분류 API를 제공한다.
- 공통 선택 목록마다 전체 / 활성화됨 / 비활성화됨 상태 필터를 제공합니다. Stats와 RecipeWorktables는 항목 제목 오른쪽에 전체 / 체크됨 / 체크 안 됨 필터를 표시합니다. 모드 적용 방식과 검색·필터는 고정 폭의 한 줄 도구 그룹으로 구성하고, 검색 입력이 줄 전체를 차지하지 않도록 합니다. 공개 ModCategoryTreeDrawer는 모드 / 카테고리 / 항목 열을 렌더링하고 각 열이 독립 세로 스크롤을 사용합니다. 부모 카테고리 선택 시 모든 하위 항목을 표시하며, 누락된 저장 항목도 기본 보기에서 보존·표시합니다.
- 공통 대상 선택기의 모드·카테고리·항목 3열 탐색, 부분 선택 표시 및 가상화된 의류 타일 그리드. 상단 전체 선택·해제는 검색·모드·카테고리 필터와 관계없이 모든 대상을 처리하고, 그룹과 개별 타일은 해당 범위만 바꿉니다. 적용 대상 선택/해제는 GameComponent를 통해 세이브별로 저장되어 창을 다시 열어도 유지됩니다. 저장 이후 새로 추가된 Def는 기본 전체 선택으로 포함하고, 이미 알고 있던 해제 항목은 해제 상태를 유지합니다.
- 현재 탭 복사 / 현재 탭 붙여넣기 / 현재 탭 저장 / 현재 탭 불러오기, 프리셋 지정, 적용 버튼은 하단 도구 모음에 배치합니다. 가용 너비가 충분하면 한 줄로 정렬하고, 좁은 창에서만 두 줄 레이아웃을 사용합니다. Modify 호스트가 지원하는 경우 적용 취소 버튼은 원본 런타임 Def 스냅샷으로 되돌리며 프로필·프리셋 편집값은 유지합니다. 이 취소는 현재 실행 세션에서 원본 스냅샷을 보유한 대상에만 적용됩니다. 일괄 적용 탭 선택은 개별 탭 상단 버튼이 아니라 탭을 우클릭했을 때 열리는 체크박스 목록에서 관리합니다. 모든 공통 설정은 현재 탭 저장·불러오기로 보존하므로 ThingCategory, Trade Tags, Apparel Tags, Body Parts, Stuff Categories, Apparel Layers, Stats, Crafting Materials 안에 별도의 목록 저장·불러오기 UI를 중복 표시하지 않습니다. 기존 목록 템플릿 저장 데이터와 관련 API는 호환성을 위해 유지하지만 공통 탭 화면에서는 개별 조작을 노출하지 않습니다. 탭 템플릿과 대상 선택은 세이브별 저장소를 사용하고, 활성 게임 데이터는 GameComponent를 통해 해당 .rws 세이브에 저장합니다. 기존 ModSettings 템플릿은 세이브 최초 접근 시 한 번 가져옵니다. 현재 탭 불러오기 메뉴에는 현재 모드의 저장 항목과 다른 모드의 저장 항목을 함께 표시합니다. 다른 모드 항목에 마우스를 올리면 해당 PackageId가 저장한 같은 탭의 템플릿 하위 메뉴가 펼쳐집니다. 모드 이름과 PackageId를 함께 표시하며, 현재 탭의 값만 가져옵니다.
- 공통 설정 탭마다 일괄 적용 포함 / 제외 상태를 독립 저장합니다. 탭을 우클릭하면 일괄 적용에 사용할 공통 탭 체크 목록이 열리고, 체크 변경은 기존 DisabledTabIds 프로필 데이터에 즉시 저장됩니다. 호스트가 추가한 커스텀 탭은 선택적 적용 콜백을 등록하면 하단의 현재 탭만 적용 버튼으로 공통 탭과 같은 도구 모음에서 저장할 수 있습니다. 버튼·토글·검색·필터·라벨은 고정 폭을 사용하고, 긴 설명과 전체 텍스트는 관련 컨트롤의 툴팁으로 제공합니다. 검색은 고정 폭의 검색 : 라벨 / 입력 / 필터 그룹으로 표시하고 남는 행 너비를 불필요하게 채우지 않습니다. 설정 방식 버튼과 값 입력은 한 줄에 함께 배치할 수 있으면 한 줄로 표시합니다. 현재 탭만 추가 적용할 때는 이전에 적용한 다른 탭을 보존하고, 활성 탭 일괄 적용은 체크된 탭만 다시 계산해 제외된 탭의 변경을 원본으로 복원합니다. 기존 프로필은 모든 탭을 체크된 상태로 시작합니다.
- 카테고리·프리셋 라이브러리, 대상 Def별 프리셋 연결 및 기본 프리셋.
- PackageId별 XML 전체 설정 백업 / 복원.
- 비교 Def의 Base / Factor / Offset 값 미리보기.
- ThingCategory 계층 경로를 이용한 제작 재료 필터.
- 레시피 제작대의 일괄 등록 유틸리티 (implied 및 기존 explicit RecipeDef).
- 표시 이름 접미사와 선택적 ApparelAppearance (CompColorable 제거, 기본 몸체 숨김, 제작 재료 색상 전달). 의상 외형 체크값은 변경 즉시 호스트 ModSettings에 저장합니다.
- Modify 적용기와 원본 Def 런타임 스냅샷 / 복원.
- 선택형 Clone ThingDef 생성·갱신 서비스.
- 공통 StatFactor, ApparelLayer 정렬 및 기본 몸체 표시 Harmony 패치.
- 공통 Def 식별 키 생성 및 defName 단독 저장값 마이그레이션.
- 레시피 유형(생산 / 수술 / 기타) 1차 분류, 생산물 ThingCategoryDef 계층 및 생산물 카테고리 없음 그룹 생성.
- TransferableOneWay 수송 적재의 최대 선택, 폰 수 제한 선택, 질량 용량 자동 채우기 알고리즘.
- 타이틀 화면 및 게임 중 메뉴 버튼 열 확장, 크기 조정, 초과 항목 스크롤 및 모드별 버튼 등록 API. 게임 중 메뉴에는 바닐라 옵션 바로 다음에 모드 설정 버튼을 기본 제공하며, 누르면 게임 설정의 모드 옵션 카테고리로 이동합니다.
- 게임 중 메뉴 옵션 열 왼쪽에 소비 모드가 등록하는 공통 즐겨찾기 바로가기 패널. 소비 모드는 안정적인 ID, 번역 라벨, 클릭 액션, 표시/활성 조건 및 기본 선택 여부를 등록하고, 사용자는 편집 모드에서 표시 여부를 선택합니다. 선택값은 Framework 설정에 저장되며 등록 모드가 일시적으로 로드되지 않아도 보존됩니다.


## 타이틀 메뉴 버튼 확장 API

`Lilly.Framework.UI.MainMenuButtonRegistry`는 타이틀 메뉴 버튼 열을 단독으로 관리하는 공통 API입니다. 소비 모드는 버튼을 등록하고, Framework는 기본 버튼 목록 병합, 삽입 순서, 버튼 크기, 열 너비, 오른쪽 링크 열 위치 및 스크롤을 통합 관리합니다. 소비 모드는 `MainMenuDrawer` 또는 `OptionListingUtility` 패치를 따로 만들어 같은 UI를 다시 그리지 않습니다.

- 기본 버튼 열 너비는 230px이며 바닐라 Mods 버튼을 포함한 기본 옵션 목록과 Framework 등록 버튼을 하나의 열에서 표시합니다.
- 타이틀 버튼 영역은 위로 이동하지 않고 아래로 최대 110px 기본 확장합니다. 전체 옵션이 더 필요로 하면 화면 아래 여유 공간까지 표시 영역을 늘리고, 그래도 화면 높이를 넘으면 세로 스크롤을 표시합니다. 오른쪽 공식 링크 열은 버튼 열 너비에 맞춰 이동합니다.
- 바닐라 버튼은 기본 높이(45px)에 0.85배를 적용해 표시합니다. Framework 등록 버튼도 바닐라 `ListableOption`과 같은 45px 최소 높이와 라벨 줄바꿈 높이를 사용하므로 실제 버튼 크기가 일치합니다(한 줄 기준 약 38.25px). 버튼 사이 간격도 바닐라 기본값과 같은 7px입니다.
- 타이틀 메뉴의 바닐라 옵션 목록은 소비 모드 버튼이 등록되지 않은 상태에서도 화면 가용 높이를 넘으면 같은 세로 스크롤 영역을 사용합니다.
- `Register`는 기본 옵션 목록 뒤에 추가합니다. `RegisterBefore` / `RegisterAfter`는 대상 옵션의 앞 / 뒤에 삽입합니다. 타이틀 화면의 `Mods` 바로 뒤에는 `RegisterAfter("Mods", ...)`를 사용합니다. 대상 번역 키는 목록 병합 시점에 현재 언어로 확인합니다.
- 버튼 `label`과 `tooltip`에는 번역 키를 그대로 전달하고 등록 시점에 `.Translate()`를 호출하지 않습니다. Framework가 실제 표시 시점의 현재 언어로 해석하므로 초기화 순서에 따라 키 문자열이 버튼에 고정되지 않습니다.
- 동일 대상에 여러 등록 버튼이 있으면 낮은 `order`가 위에 오며, 등록 순서가 같은 경우 먼저 등록한 항목이 위에 표시됩니다.

예시:

```csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        MainMenuButtonRegistry.RegisterAfter(
            "Mods",
            id: "MyMod.OpenDashboard",
            label: "My Mod",
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            order: 100);
    }
}
```

- `Register(MainMenuButton)` 또는 간편 오버로드 `Register(id, label, action, ...)`는 바닐라 기본 옵션 뒤에 추가합니다.
- `RegisterBefore(targetButtonLabel, MainMenuButton)` 또는 간편 오버로드 `RegisterBefore(targetButtonLabel, id, label, action, ...)`는 첫 번째 일치 옵션 바로 앞에 삽입합니다. `RegisterAfter`의 두 오버로드는 첫 번째 일치 옵션 바로 뒤에 삽입합니다. `"Mods"`처럼 원본 번역 키를 전달하면 실제 메뉴 목록을 처리하는 시점의 언어로 번역해 비교합니다. 이미 번역된 표시 문자열도 지원합니다. 번역 후에도 대상이 실제로 없을 때만 목록 끝에 추가하고 진단 경고를 한 번 기록합니다.
- `order`는 Framework 등록 버튼 사이의 순서이며, 바닐라 옵션 자체의 순서는 변경하지 않습니다.
- `isVisible`과 `isEnabled`는 GUI 프레임마다 반복 호출될 수 있으므로 빠르고 부작용이 없어야 합니다.
- `Unregister(id)`는 해당 등록을 해제합니다. 같은 ID로 재등록하면 기존 등록을 교체합니다.
- `ColumnWidth`, `VanillaButtonHeightScale`, `RegisteredButtonHeight`, `OptionSpacing`, `BottomExpansion`으로 공유 레이아웃을 조정할 수 있습니다. `TopExpansion`은 기존 호환을 위해 남겨진 폐기 예정 별칭이며 실제로는 아래쪽 확장을 설정합니다.
- 다른 모드가 기본 옵션 목록을 보존하면서 항목을 추가하면 Framework가 해당 항목도 같은 스크롤 목록에 포함합니다. 별도 Prefix에서 자체 목록을 만들어 그리는 모드는 렌더링 직전에 `MainMenuButtonRegistry.InsertRegisteredButtons(options)`를 호출해야 등록 버튼을 병합할 수 있습니다. 목록을 통째로 교체하면서 이 API도 호출하지 않는 모드의 내부 렌더링은 Framework가 자동으로 변경할 수 없습니다.

게임 내 검증에서는 기본 버튼 순서, 다른 모드가 추가한 옵션과의 병합, 동일 대상의 여러 등록 버튼 순서, 버튼 클릭, 스크롤 및 다른 타이틀 메뉴 렌더러와의 조합을 확인합니다. CI 컴파일 성공은 게임 내 UI 검증 완료를 의미하지 않습니다.

## 게임 중 메뉴 버튼 확장 API

`Lilly.Framework.UI.InGameMenuButtonRegistry`는 게임 플레이 중 메인 메뉴 버튼을 눌렀을 때 열리는 메뉴(저장, 옵션, 메인 메뉴로 나가기 등)에 소비 모드 버튼을 추가하는 API입니다. 타이틀 화면의 `MainMenuButtonRegistry`와 독립적으로 동작합니다. Framework가 바닐라 옵션 목록에 등록 버튼을 병합하고, 메뉴 너비와 실제 목록 높이를 늘리며, 화면 공간을 초과하면 스크롤을 제공합니다. 소비 모드는 필요한 진입 버튼을 직접 등록하며, 바닐라 옵션 버튼은 교체하지 않습니다.

- 기본 메뉴 열 너비는 280px이며 최소 너비로 취급합니다. 긴 등록 버튼 이름이 있으면 가장 긴 라벨이 한 줄로 들어가도록 최대 640px 또는 화면 가용 너비까지 자동 확장합니다. 메뉴 오른쪽 가장자리는 유지하고 왼쪽으로 확장합니다.
- 바닐라 버튼과 Framework 추가 버튼은 모두 45px 최소 높이에 0.85배를 적용해 한 줄 기준 약 38.25px로 표시합니다. 등록 버튼은 라벨 길이와 무관하게 같은 높이를 유지하며 옵션 간격도 바닐라와 같은 7px로 통일합니다.
- 게임 중 메뉴는 내부 목록이 아니라 실제 `MainTabWindow_Menu` 창 크기를 확장합니다. 오른쪽 아래 앵커를 유지하므로 추가 너비는 왼쪽으로, 추가 높이는 위쪽으로 확장됩니다. 기본 세로 여유 공간은 120px이며, `ExpandUpwardForRegisteredButtons`(기본 true)는 등록 버튼 행 높이만큼 실제 창 높이를 추가 확보합니다. 화면 크기 제한은 바닐라 `MainTabWindow.InitialSize`가 적용합니다.
- 확장된 창의 콘텐츠 영역을 목록 표시 공간으로 사용하고 `MaximumVisibleHeight`(기본 720px)를 넘는 항목은 세로 스크롤로 접근합니다. 바닐라 메뉴만 사용하는 경우에도 동일한 창 크기 및 스크롤 처리를 적용합니다.
- `Register`는 바닐라 메뉴 뒤에 추가하고 `RegisterBefore` / `RegisterAfter`는 현재 언어로 표시되는 대상 라벨 바로 앞 / 뒤에 삽입합니다. 예를 들어 `RegisterAfter("Options".Translate().ToString(), ...)`는 옵션 버튼 바로 다음에 항목을 배치합니다.
- 같은 ID로 다시 등록하면 기존 항목을 교체하며, `Unregister(id)`로 해제합니다. 대상 라벨을 찾지 못하면 버튼을 목록 끝에 추가하고 경고를 한 번 기록합니다.
- 표시 조건과 활성 조건 콜백은 GUI 중 반복 호출될 수 있으므로 부작용 없이 빠르게 작성합니다.

예시:

```csharp
using Lilly.Framework.UI;
using Verse;

public sealed class MyMod : Mod
{
    public MyMod(ModContentPack content) : base(content)
    {
        InGameMenuButtonRegistry.RegisterAfter(
            "Options",
            id: "MyMod.OpenDashboard",
            label: "MyMod_OpenDashboard",
            action: () => Find.WindowStack.Add(new MyModDashboardWindow()),
            tooltip: "MyMod_OpenDashboardTooltip",
            order: 100);
    }
}
```

다른 모드가 기본 메뉴 렌더러를 자체 구현해 옵션 목록을 교체하는 경우, 최종 목록을 그리기 직전에 `InGameMenuButtonRegistry.InsertRegisteredButtons(options)`를 호출해 등록 항목을 병합해야 합니다. 이 API는 게임 중 메뉴의 실제 기본 옵션 목록에서만 호출하며 타이틀 화면, 설정 창, 언어 선택 메뉴에는 사용하지 않습니다. 사용자 지정 렌더러의 열 너비와 스크롤은 해당 렌더러가 별도로 맞춰야 합니다.

실제 RimWorld 1.7에서는 기본 저장/옵션/나가기 버튼 보존, 다른 모드 옵션과의 병합, 삽입 순서, 메뉴 확장, 스크롤, 클릭 및 타 모드의 MainMenuDrawer 패치와의 조합을 확인해야 합니다. CI 컴파일 성공만으로 런타임 UI 검증을 완료했다고 기록하지 않습니다.

## 재사용 가능한 모드 / 카테고리 계층 선택기

`Lilly.Framework.UI.ModCategoryTreeDrawer`는 EquipmentSettingsWindow에 종속되지 않고 Mod Options, 게임 내 Window, 프리셋 편집기, 레시피/스탯 선택기 등 여러 창과 탭에서 재사용할 수 있는 공통 선택 UI입니다. 모드 목록 / 계층 카테고리 트리 / 항목 목록 3열을 기본 제공하며, 카테고리 행은 바닐라 Reveal/Collapse 화살표로 접고 펼칠 수 있습니다. 부모 카테고리 선택은 펼침 상태와 관계없이 모든 하위 카테고리의 항목을 포함합니다.

- `ModCategoryTreeState`: 검색, 전체/활성/비활성 필터, 모드/카테고리 선택, 열별 스크롤, 접힌 카테고리 키를 보관합니다. 각 Window 및 독립 선택기마다 필드로 하나씩 만듭니다. 기본값은 모두 펼침이며 `CollapsedCategoryKeys`에 들어간 키만 접힙니다. 입력 컬렉션을 동일한 `List` 인스턴스로 유지하면 정렬·카테고리·기본 탐색 데이터를 캐시하며, 같은 리스트 내부를 수정한 경우 `InvalidateDataCache()`로 무효화합니다.
- `ModCategoryTreeNode`: `Key`, `Label`, `ParentKey`를 이용한 카테고리 노드.
- `ModCategoryTreeItem<T>`: 안정 키, 항목명, 모드 ID/이름, 값, 연결 카테고리 키.
- `ModCategoryTreeFactory.FromThingCategories`: ThingCategoryDef와 상위 카테고리 계층 자동 구성.
- `ModCategoryTreeFactory.GetThingCategoryKeys`: ThingDef의 직접 카테고리 키 구성.
- `ModCategoryTreeDrawer.DrawSearchAndFilter`: 고정 폭 검색 및 전체/활성/비활성 필터 UI. 도구 그룹 폭은 `SearchAndFilterPreferredWidth = 368f`이며, 검색만 표시할 때는 `SearchOnlyPreferredWidth = 300f`를 사용합니다.
- `ModCategoryTreeDrawer.Draw`: 모드 / 카테고리 트리 / 항목 3열 렌더링, 그룹 선택 개수, 현재 표시 항목 전체 선택/해제, 체크박스 또는 커스텀 항목 행. `showModColumn: false`이면 카테고리 / 항목 2열로 사용합니다.\n- `ModCategoryTreeState.SetCategoryExpanded` / `IsCategoryExpanded`: 단일 노드의 접힘 상태 조회·변경. `SetAllCategoriesExpanded(categoryNodes, expanded)`로 전체 트리를 펼치거나 접습니다.

예시:

~~~csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Core;
using Lilly.Framework.UI;
using RimWorld;
using Verse;

// Keep these as Window fields; cache Def data rather than rebuilding it every frame.
private readonly ModCategoryTreeState pickerState = new ModCategoryTreeState();
private readonly HashSet<string> selectedKeys =
    new HashSet<string>(StringComparer.Ordinal);
private List<ModCategoryTreeNode> cachedNodes;
private List<ModCategoryTreeItem<ThingDef>> cachedItems;

private void DrawPicker(Rect searchRect, Rect itemRect)
{
    cachedNodes ??= ModCategoryTreeFactory.FromThingCategories(
        DefDatabase<ThingCategoryDef>.AllDefsListForReading);

    cachedItems ??= defs.Select(def =>
    new ModCategoryTreeItem<ThingDef>(
        DefIdentity.GetKey(def), def.LabelCap.ToString(),
        DefSelectionUtility.GetModGroupKey(def),
        DefSelectionUtility.GetModGroupLabel(def),
        def,
        ModCategoryTreeFactory.GetThingCategoryKeys(def.thingCategories)))
        .ToList();

    ModCategoryTreeDrawer.DrawSearchAndFilter(searchRect, pickerState);
    ModCategoryTreeDrawer.Draw(itemRect, cachedItems, cachedNodes, selectedKeys, pickerState);
}
~~~

선택 집합과 데이터 저장은 호출한 모드가 소유합니다. ThingCategoryDef 외의 자체 분류 체계는 `ModCategoryTreeNode`를 직접 구성해 같은 UI에 연결할 수 있습니다. 검색 중에는 일치하는 카테고리와 조상 경로를 임시로 펼치며, 검색을 지우면 접어 둔 상태가 복원됩니다. 가지 접기는 표시만 바꾸며 부모 선택의 후손 포함 규칙은 바뀌지 않습니다. 카테고리 없는 목록에는 카테고리 열이 자동으로 생략됩니다. 실제 ThingFilter 데이터 편집에는 이 선택기를 쓰지 말고 바닐라 `ThingFilterUI.DoThingFilterConfigWindow`를 사용합니다.

## 공통 Def 식별

`Lilly.Framework.Core.DefIdentity`는 모드 간 동명 Def 충돌을 방지하기 위한 공통 식별 API입니다.

- `GetKey(def)`: 소문자 PackageId와 DefName을 `PackageId|DefName` 형식의 키로 반환합니다. PackageId가 없으면 `core`를 사용합니다.
- `Matches(savedKeys, def)`: 새 키와 기존 defName 단독 저장값을 모두 인식합니다.
- `Resolve(loadedDefs, savedKey)`: 정확히 하나로 식별되는 Def만 반환합니다. 레거시 defName이 여러 모드에 중복되면 임의 선택하지 않고 `null`을 반환합니다.
- `ResolveAll(loadedDefs, savedKey)`: PackageId 키는 정확한 Def 하나를 찾고, 레거시 defName은 일치하는 모든 Def를 반환합니다.
- `MigrateLegacyKeys(selectedKeys, loadedDefs)`: 선택된 기존 defName 값을 현재 로드된 동일 이름 Def 각각의 고유 키로 확장합니다. 일치하는 Def가 없는 레거시 값은 제거하지 않습니다.

예시:

```csharp
using Lilly.Framework.Core;

string key = DefIdentity.GetKey(recipe);
bool selected = DefIdentity.Matches(savedKeys, recipe);
RecipeDef resolved = DefIdentity.Resolve(
    DefDatabase<RecipeDef>.AllDefsListForReading, savedKey);
IReadOnlyList<RecipeDef> ambiguousMatches = DefIdentity.ResolveAll(
    DefDatabase<RecipeDef>.AllDefsListForReading, legacyDefName);
int migrated = DefIdentity.MigrateLegacyKeys(
    selectedKeys,
    DefDatabase<RecipeDef>.AllDefsListForReading);
```

동일한 DefName이 여러 모드에서 로드된 경우 마이그레이션은 각 Def의 PackageId 키를 모두 추가합니다. 기존 저장값이 모드 미설치 등으로 현재 로드된 Def와 일치하지 않으면 원본 레거시 키를 보존합니다.

## 공통 Def 목록 필터 유틸리티

`Lilly.Framework.Core.DefSelectionUtility`는 Def 선택 창에서 반복되는 검색·정렬·선택 상태 필터·모드별 그룹화 로직을 제공합니다.

- `FilterAndSort<TDef>`: 표시 이름, DefName, 모드 이름, PackageId 검색과 전체 / 선택 / 미선택 필터를 적용하고 모드·표시 이름 순으로 정렬합니다.
- `GroupByMod<TDef>`: PackageId 기준으로 Def를 묶은 읽기 전용 그룹 목록을 반환합니다.
- `GetModGroupKey` / `GetModGroupLabel`: 그룹 식별 키와 표시 이름을 반환합니다.
- `MatchesSearch<TDef>`: 기본 검색 필드에 호스트가 전달한 추가 검색 필드를 결합합니다.
- `GetSelectionSummary<TDef>`: 모드·카테고리 등 Def 묶음의 선택 상태를 전체 선택 / 일부 선택 / 미선택으로 구분하고 선택 수를 반환합니다. 현재 활성화된 모드·카테고리 필터 상태와는 별개입니다.
- `GetWorkTables` / `IsWorkTable`: 실제 `ThingDef.IsWorkTable` 플래그로 제작대를 판별합니다. 선택적으로 `AllRecipes`가 하나 이상 있는 작업대만 반환합니다.
- `SetSelectionForVisible<TDef>`: 현재 UI 필터를 모두 적용한 표시 목록에 대해서만 선택/해제를 일괄 적용합니다. 원본 전체 Def 목록을 함께 전달해 레거시 키를 먼저 마이그레이션하므로 숨겨진 동명 Def가 영향을 받지 않습니다.

선택 필터는 `DefIdentity`를 사용하므로 PackageId 키와 레거시 DefName 단독 키를 모두 인식합니다.

```csharp
List<ThingDef> workTables = DefSelectionUtility.GetWorkTables(
    DefDatabase<ThingDef>.AllDefsListForReading,
    requireAtLeastOneRecipe: true);

List<ThingDef> visible = DefSelectionUtility.FilterAndSort(
    workTables, searchText, selectedDefKeys, DefSelectionFilter.Unselected);

int changed = DefSelectionUtility.SetSelectionForVisible(
    workTables, visible, selectedDefKeys, selected: true); // 현재 표시 목록만 선택

DefSelectionSummary modState =
    DefSelectionUtility.GetSelectionSummary(modGroup.Definitions, selectedDefKeys);
DefSelectionSummary categoryState =
    DefSelectionUtility.GetSelectionSummary(categoryRecipes, selectedDefKeys);
// State: None / Partial / All — 모드·카테고리 목록에 체크 / 일부 선택 표시를 그릴 때 사용
```

모드별 전체 선택과 표시 목록 전체 선택은 다른 작업입니다. 모드·카테고리 선택기에서는 현재 필터 활성 표시와 별도로 GetSelectionSummary의 상태를 체크 표시로 렌더링해야 실제 선택 여부를 구분할 수 있습니다. `SetSelectionForVisible`에는 검색·모드·카테고리·선택 상태 등 모든 필터를 거친 최종 표시 목록을 전달해야 합니다. 전체 Def 목록이 아니라 표시 목록만 전달하면 안 됩니다.

## 탭 구성과 제외

호스트 모드는 EquipmentSettingsFeatures 비트 플래그로 공통 탭을 선택합니다. 포함하지 않은 기능은 탭 목록에서 완전히 제외되고 해당 기능의 저장값도 Def에 적용하지 않습니다. 탭을 다시 활성화하면 저장된 기존 값을 그대로 사용할 수 있습니다.

예:
- 의류 모드: Stats, CraftingMaterials, CraftingOptions, RecipeWorktables, ApparelTags, BodyParts, ApparelLayers.
- 단순 장비 모드: Stats, CraftingMaterials, CraftingOptions.
- 무기 모드: Stats, CraftingMaterials, CraftingOptions, RecipeWorktables, Weapon, TradeTags.

TargetPicker를 끄면 호스트가 제공한 대상 전체에 공통 설정을 적용합니다. 켜면 공통 설정 창에 **적용 대상** 탭이 추가되며, 별도의 좌우 분할 패널 없이 탭을 전환해 대상을 선택합니다.

공통 `EquipmentSettingsWindow`의 적용 대상 선택기는 **모드 / ThingCategoryDef 카테고리 / 대상 항목 그리드 / 커버 파츠** 4열입니다. 네 열은 각각 독립 스크롤을 사용합니다. 커버 파츠는 각 Def의 `ApparelProperties.bodyPartGroups`에서 읽으며, 커버 파츠가 없는 무기와 비의류 Def는 별도 그룹으로 표시합니다. 그룹 체크박스는 전체 / 일부 / 미선택 상태를 보여주며, 대상 항목 열에는 Framework 공통 전체 / 체크됨 / 체크 안 됨 상태 필터와 왼쪽 체크박스를 표시합니다. 호스트가 필수 대상으로 지정한 컴포넌트 포함 Def는 체크된 상태로 고정되어 해제되지 않습니다.

## 공통 설정 목록의 모드·카테고리 열 및 상태 필터

TargetPicker뿐 아니라 공통 설정 탭의 선택 목록에도 모드별 탐색과 선택 상태 필터를 적용합니다. 일반 목록은 고정 폭 검색 / 필터 그룹에서 **전체 → 활성화됨 → 비활성화됨** 순서로 전환합니다. Stats와 RecipeWorktables는 항목 제목 오른쪽에 **전체 / 체크됨 / 체크 안 됨** 필터 버튼을 표시합니다. 모든 필터는 표시만 변경하며 설정값 자체는 변경하지 않습니다. Stats 항목명은 표시 라벨만 한 줄로 표시하고 DefName은 해당 항목의 툴팁에서 확인합니다. Stats 검색은 비교 Def 선택·해제 컨트롤 오른쪽의 고정 폭 검색 입력에 배치됩니다. 검색 입력이 줄 전체를 차지하지 않으며 모드 / 카테고리 / 항목 열은 각각 독립된 세로 스크롤을 사용합니다.

카테고리 데이터가 있는 제작 재료, 스탯, ThingCategoryDef, 레시피 작업대, Trade Tags 및 Apparel Tags는 모드 / 카테고리 / 항목 열을 사용합니다. Trade Tags와 Apparel Tags의 카테고리는 해당 태그를 보유한 ThingDef들의 ThingCategory 계층을 합쳐 구성합니다.

StuffCategory, BodyPartGroup, ApparelLayer처럼 별도의 ThingCategory 계층을 갖지 않는 목록은 모드 / 항목 열을 사용합니다. Stats의 활성화됨 판정은 Base / Factor / Offset 가운데 적어도 하나의 개별 설정이 KeepOriginal이 아닌 경우입니다. 다른 선택 목록은 프로필에 해당 키가 저장되어 있는지를 기준으로 판정합니다.

모드와 카테고리 행은 항목 목록을 좁히는 탐색 필터이며 그룹별 선택 수를 함께 표시합니다. 자체 탭은 호스트가 UI를 소유하므로 이 공통 목록 UI가 자동 적용되지는 않습니다.

## 자체 탭 삽입

호스트 모드는 하나 이상의 EquipmentSettingsTab을 반환할 수 있습니다.

- First: 공통 탭보다 앞.
- Before: 지정한 공통 탭보다 앞.
- After: 지정한 공통 탭보다 뒤.
- Last: 모든 공통 탭 뒤.

탭 ID는 전역적으로 충돌하지 않도록 호스트 PackageId를 접두사로 사용하는 것을 권장합니다. 자체 탭에는 렌더 함수와 표시 조건을 등록하고, 별도 생성자 오버로드로 선택적 적용 콜백을 제공할 수 있습니다. 이 오버로드는 기존 생성자 시그니처를 유지하므로 기존에 컴파일된 소비 모드와 바이너리 호환성을 보존합니다. 사용자가 하단의 현재 탭만 적용을 누르면 Framework가 콜백을 실행한 다음 호스트 WriteSettings를 호출합니다. 활성 탭 일괄 적용과 우클릭 체크 목록은 기존과 같이 공통 설정 탭만 처리합니다. 공통 탭을 제외하더라도 자체 탭의 배치는 원래 공통 탭 순서를 기준으로 유지됩니다.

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


## 개별 프리셋 파일 저장 / 불러오기 API

`Lilly.Framework.Application.PresetStorageUtility`는 호스트가 소유한 임의의 `IExposable` 모델을 이름이 있는 XML 프리셋 파일로 저장·불러옵니다. 대상 `ThingDef` 인자를 받지 않으므로 대상 Def가 아직 선택되지 않았거나 전혀 없는 탭 설정, 프리셋 편집기의 전역 선택값에도 사용할 수 있습니다.

- `GetPresetNames(packageId, collectionName)`: 컬렉션의 저장된 프리셋 이름 목록.
- `Exists(packageId, collectionName, presetName)`: 파일 존재 확인.
- `Save<T>(packageId, collectionName, name, preset, overwrite)`: `IExposable` 설정 객체 저장. 기본값은 기존 파일 보호이며 덮어쓰기는 명시해야 합니다. 임시 파일을 먼저 기록한 뒤 완료 시 목적 파일로 이동합니다.
- `Load<T>(packageId, collectionName, name)`: 새 객체로 불러옵니다. 모델의 `ExposeData` / `PostLoadInit`가 필드 기본값과 버전 마이그레이션을 처리해야 합니다.
- `Rename` / `Delete`: 같은 컬렉션 안에서 이름 변경 및 삭제.

저장 경로는 `Config/LillyFramework/<PackageId>/Presets/<CollectionName>/<PresetName>.xml`입니다. PackageId와 컬렉션을 분리해 소비 모드 간 파일이 섞이지 않게 하고, 컬렉션 이름으로 탭별 프리셋과 전체 프리셋을 구분할 수 있습니다. UI, 프리셋 목록 상태, 적용 대상 및 실제 적용 시점은 호스트 책임입니다. 호출은 RimWorld 메인 스레드의 Scribe 작업 흐름에서 수행해야 합니다.

예시 — 대상 Def를 요구하지 않는 탭 선택값 저장:

```csharp
string packageId = mod.Content.PackageId;
string collection = "Tab_" + tabId;

// 탭 설정만 복제해 독립 프리셋 파일로 저장
EquipmentSettingsProfile snapshot = profile.CreateTabSnapshot(tabId);
PresetStorageUtility.Save(packageId, collection, presetName, snapshot);

// 프리셋 편집기 등에서 대상 Def 없이 불러와 현재 프로필에 복원
EquipmentSettingsProfile loaded =
    PresetStorageUtility.Load<EquipmentSettingsProfile>(
        packageId, collection, presetName);
profile.CopyTabFrom(loaded, tabId);
mod.WriteSettings();
```

`EquipmentSettingsBackupManager`는 전체 ModSettings / 프리셋 라이브러리 백업용이고, `PresetStorageUtility`는 개별 프리셋 파일용입니다. 두 API의 저장 범위는 서로 다릅니다.

## 세이브별 데이터 저장

`Lilly.Framework.Application.SaveGameDataStorage`는 `GameComponent` 기반으로 `IExposable` 데이터를 현재 게임 세이브에 저장합니다. 각 세이브가 자체 데이터를 가지므로 다른 세이브를 불러오면 그 세이브의 값이 복원됩니다. 이 API는 Config 파일을 만드는 `PresetStorageUtility`와 다릅니다.

공통 장비 설정 창의 현재 탭 템플릿은 활성 게임 중 PackageId별 세이브 저장소를 사용합니다. 첫 접근 때 기존 ModSettings 템플릿을 한 번 가져옵니다. 불러오기 메뉴는 현재 모드의 저장 항목을 바로 표시하고 다른 모드의 저장 항목은 모드별 하위 메뉴로 분류합니다. 다른 모드 항목에 마우스를 올리면 그 모드가 저장한 현재 탭의 템플릿이 펼쳐집니다. 선택한 템플릿은 현재 프로필의 해당 탭 설정만 교체하며 다른 탭의 값은 유지합니다. 실제 세이브 파일 반영은 일반 저장 또는 자동 저장 시점에 이뤄집니다. 공통 탭 UI는 현재 탭 템플릿만 제공하며 목록별·공통 스탯별 개별 Save/Load 버튼을 표시하지 않습니다. 기존 목록 및 스탯 템플릿 저장 모델과 API는 구형 설정 데이터·외부 코드의 호환성을 위해 유지됩니다. 활성 프로필과 EquipmentPresetLibrary 자체의 저장 위치는 계속 호스트 ModSettings이며, 소비 모드가 원한다면 별도로 SaveGameDataStorage와 연결해야 합니다.

## 프리셋 라이브러리와 공유 템플릿

기존 단일 EquipmentSettingsProfile 호스트는 기존 API 그대로 사용할 수 있습니다. 대상별로 서로 다른 설정을 적용해야 하는 모드는 EquipmentSettingsPresetHostBase와 EquipmentPresetLibrary를 선택해 사용합니다.

- 사용자 분류 및 여러 프리셋 생성 / 복제 / 삭제.
- 프리셋 이름과 설명 저장 및 이름·설명 통합 검색.
- 기본 프리셋과 현재 편집 중인 활성 프리셋 선택.
- 대상 Def별 프리셋 할당. 키는 PackageId|DefName이므로 서로 다른 모드의 동일 DefName이 충돌하지 않습니다.
- 활성 프리셋에 선택 대상 일괄 연결.
- 공용 탭 템플릿과 기존 Trade/Apparel 태그·Def 목록, 제작 비용, 공통 스탯 템플릿의 저장 모델/API. 공통 설정 창 UI에서는 현재 탭 템플릿만 조작하며 기존 목록별 템플릿은 호환성을 위해 데이터/API만 유지합니다.
- 전체 프리셋 라이브러리와 공유 템플릿을 XML로 백업 / 복원. 저장 경로는 Config/LillyFramework/<PackageId>/입니다.

프리셋 호스트 예시:

~~~csharp
public sealed class MyEquipmentHost : EquipmentSettingsPresetHostBase
{
    private readonly MyMod mod;

    public override string WindowTitle => "My Equipment";
    public override ModContentPack Content => mod.Content;
    public override EquipmentPresetLibrary PresetLibrary => mod.Settings.PresetLibrary;

    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.Stats
        | EquipmentSettingsFeatures.CraftingMaterials
        | EquipmentSettingsFeatures.CraftingOptions
        | EquipmentSettingsFeatures.RecipeWorktables
        | EquipmentSettingsFeatures.TargetPicker;

    public override IEnumerable<ThingDef> GetTargets() =>
        DefDatabase<ThingDef>.AllDefsListForReading.Where(
            def => def != null && def.modContentPack == Content && (def.IsApparel || def.IsWeapon));

    public override void WriteSettings() => mod.WriteSettings();
}
~~~

PresetLibrary는 호스트의 ModSettings 안에 Scribe_Deep.Look으로 저장합니다. 기존 단일 프로필 호스트는 이 클래스로 변경할 필요가 없습니다. EquipmentSettingsPresetHostBase는 대상별로 할당된 프리셋 프로필을 찾아 Modify 적용하며, 할당되지 않은 대상에는 기본 프리셋을 적용합니다.

## Clone 및 레시피 유틸리티

EDP와 같이 복제 Def를 생성하는 모드는 EquipmentSettingsHostBase.ApplyTargets를 그대로 사용하지 말고 IEquipmentSettingsHost.ApplyTargets를 재정의하거나 별도 Clone 호스트를 사용합니다. EquipmentDefCloneService.CreateAndApply는 원본 ThingDef에서 그래픽·아이콘 참조, 주요 가변 목록, ApparelProperties, RecipeMakerProperties 및 Framework Extension을 복사한 뒤 새 ThingDef를 DefDatabase에 등록하고 활성화된 공통 설정을 적용합니다.

updateExisting: true를 지정하면 같은 ContentPack이 소유한 generated ThingDef만 기존 항목을 갱신합니다. 다른 모드나 Core의 동일 DefName은 덮어쓰지 않습니다.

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

독립 RecipeDef의 생성 / 삭제, 원본 누락 시 복제 Def 보존 정책은 모드별 의미가 다르므로 호스트 콜백에서 처리합니다. 프레임워크는 이미 존재하는 implied 및 explicit 레시피에 대해 작업대 연결과 캐시 동기화를 제공합니다.

- EquipmentRecipeUtilities.RegisterImpliedRecipes(...): ThingDef.recipeMaker에서 생성된 레시피에 작업대를 추가하거나 교체합니다.
- EquipmentRecipeUtilities.RegisterExplicitRecipes(...): 지정한 기존 RecipeDef의 recipeUsers를 추가하거나 교체합니다.
- WorkGiverDef.fixedBillGiverDefs는 폰의 자동 작업 연결이며 recipeUsers와 별개입니다. 작업대가 폰의 자동 작업 대상이어야 한다면 호스트에서 해당 WorkGiverDef도 별도로 연결해야 합니다.

## 신규 Bill 반복 기본값 API

프레임워크는 **Lilly.Framework.Bills** 네임스페이스에 신규 생산 Bill의 RepeatCount / TargetCount / Forever 기본값 API를 제공합니다. 호스트는 IBillDefaultsProvider를 등록해 레시피별 규칙과 작업대별 fallback 규칙을 반환합니다. 모든 공급자의 레시피 규칙을 먼저 확인하고, 적용 가능한 규칙이 없을 때 작업대 규칙을 평가합니다.

표준 BillUtility.MakeNewBill 생성 경로로 만들어진 Bill만 BillStack.AddBill에서 한 번 적용합니다. 기존 Bill과 Clipboard 복제 Bill은 자동 변경하지 않습니다. 프리셋 UI, 규칙 저장·정렬, Def 선택은 호스트 책임입니다. 자세한 통합 예제와 제한은 [Bill defaults 스킬 문서](Skills/bill-defaults/SKILL.md)를 참고하세요.

EquipmentRecipeUtilities의 recipeUsers 작업대 연결 및 WorkGiverDef.fixedBillGiverDefs의 자동 작업 연결과는 서로 다른 기능입니다.

## 의상 외형 기능

EquipmentSettingsFeatures.ApparelAppearance를 활성화한 호스트만 의상 외형 탭을 표시할 수 있습니다. 선택 기능은 다음과 같습니다.

- CompColorable만 기존 ThingDef.comps 목록에서 제거합니다. 원본 목록은 Modify 스냅샷에서 복원됩니다.
- 착용된 해당 의상이 머리 장식(Overhead / EyeCover) 이외의 레이어를 가질 때 기본 몸체를 숨기는 Extension을 지정합니다.
- recipeMaker.useIngredientsForColor를 지정해 제작 재료 색상이 결과물에 전달되는지를 제어합니다. 이는 Stuff 요구량이나 StuffCategory 설정과 별개입니다.

## 제한 및 주의

- Clone 서비스는 ThingDef와 주요 그래픽 / 설정 데이터 복사를 제공하지만, 모든 모드 고유 필드나 EDP의 전체 explicit RecipeDef 동기화 정책을 자동 대체하지 않습니다.
- Modify 스냅샷은 런타임 메모리에만 존재합니다. 월드·게임 재시작 뒤에도 원본을 복원해야 하는 기능은 호스트가 저장 전략을 별도로 설계해야 합니다.
- 다른 모드의 Def에 적용할 경우 대상 목록을 호스트에서 엄격히 제한해야 합니다.
- recipeMaker가 없는 독립 RecipeDef의 생성 / 복제 / 삭제는 explicitRecipeHandler에서 호스트가 처리해야 합니다.
- StatFactor와 ApparelLayer 정렬 Harmony 패치는 프레임워크 DLL이 로드되면 등록됩니다. 적용하려는 Def에 해당 Extension이 없으면 아무 동작도 하지 않습니다.
- 같은 StatWorker를 수정하는 다른 Harmony 패치와의 계산 순서는 게임 내에서 검증해야 합니다.
- EDP/Clothes의 실제 이전, 기존 ModSettings 데이터 마이그레이션, 세이브 호환성 테스트는 별도 통합 작업입니다.

## 빌드

저장소 루트에서 Build.bat을 실행합니다. RimWorld 1.7 설치 환경에서는 .NET SDK 10, Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0의 RimWorld 1.7 DLL이 필요합니다. GitHub Actions는 RimWorldModBase의 참조 DLL을 사용해 Release 빌드하고, 변경된 Assemblies/Lilly.Framework.dll을 About 버전 / CHANGELOG의 누적 커밋 규칙에 맞춰 커밋합니다.

## 개발 현황

프레임워크는 공통 프로필 및 프리셋 라이브러리, 공유 템플릿 / 백업, Modify·Clone 적용 유틸리티, 레시피 작업대 유틸리티와 선택형 ApparelAppearance를 제공합니다. 실제 RimWorld 로드, UI 상호작용, 대량 대상 적용 및 소비 모드 통합은 별도 검증이 필요합니다.

[저작권 및 라이선스]
저작권자: Copyright (C) 2026 Lilly
라이선스: GNU General Public License v3.0 only (GPL-3.0-only)
라이선스 전문: https://github.com/RimWorldLilly/Lilly-Framework/blob/main/LICENSE

## 실패 격리 실행 유틸리티

`Lilly.Framework.Core.SafeExecutionUtility`는 선택적 호환성 코드, 확장 콜백 및 독립 실행 섹션의 예외를 격리합니다.

- `TryRun(operation, action, subject, logSource, logOnce)`: Action 실행 후 성공 여부를 반환합니다.
- `TryRun<T>(operation, action, out result, fallback, subject, logSource, logOnce)`: 값을 반환하는 작업은 실패 시 지정한 fallback을 돌려줍니다.
- 기본 동작은 작업명·대상·예외 형식별 중복 로그를 억제합니다. `logOnce: false`로 매 실패를 기록할 수 있습니다.
- 콜백을 호출한 호출자는 반환된 bool을 확인해 후속 처리를 결정합니다. 예외를 다시 던지지 않으므로, 필수 작업에서 무조건 성공으로 취급해서는 안 됩니다.

예시:

```csharp
bool completed = SafeExecutionUtility.TryRun(
    "Optional compatibility callback",
    () => compatibilityCallback(),
    subject: targetDef);

bool queried = SafeExecutionUtility.TryRun(
    "Read optional integration data",
    () => ReadIntegrationData(),
    out var data,
    fallback: new List<Def>(),
    subject: integrationMod);
```


## 레시피 유형 및 생산물 카테고리 분류

`Lilly.Framework.Core.RecipeProductCategoryUtility`는 레시피 유형을 먼저 구분한 뒤 생산 레시피에 한해 생산물 `ThingCategoryDef` 계층을 표시하는 `BuildGroupsByType`를 제공합니다.

- 생산: `RecipeDef.products`에 유효한 생산물이 있거나 `specialProducts`가 지정된 레시피. 도축(`Butchery`), 제련(`Smelted`), 석재 블록(`StoneBlocks`)처럼 일반 products 목록을 사용하지 않는 레시피도 포함합니다.
- 수술: RimWorld의 `RecipeDef.IsSurgery` 판정 사용. 이 값은 레시피의 `AllRecipeUsers` 중 폰 카테고리 대상이 있는지를 검사하는 게임 내 판정입니다.
- 기타: 수술이 아니며 일반/특수 생산물도 정의되지 않은 레시피.
- 생산물 카테고리: 생산 그룹 아래에서 생산물의 직접 `ThingCategoryDef`와 모든 상위 카테고리를 계층으로 구성합니다. 특수 생산이거나 제품 카테고리가 없는 경우 생산 그룹 아래에 별도의 카테고리 없음 그룹으로 보존합니다.
- 그룹 루트는 `IsTypeGroup`으로, 생산물 카테고리 없음 그룹은 `IsUncategorized`로 구분합니다. `Kind`, `Depth`, `Recipes`를 이용해 UI를 구성할 수 있습니다.
- 커스텀 RecipeWorker가 `products` / `specialProducts` 외부에서 생산물을 만드는 모드는 `classifyRecipe` 콜백으로 분류를 재정의할 수 있습니다.

```csharp
IReadOnlyList<RecipeTypeCategoryGroup> groups =
    RecipeProductCategoryUtility.BuildGroupsByType(
        DefDatabase<RecipeDef>.AllDefsListForReading,
        includeRecipe: IsEligibleRecipe,
        productionLabel: "생산",
        surgeryLabel: "수술",
        otherLabel: "기타 작업",
        uncategorizedProductLabel: "생산물 카테고리 없음");

// Depth 0 + IsTypeGroup=true: 생산 / 수술 / 기타 작업
// Depth 1+: 생산물 ThingCategoryDef 계층
```

기존 `BuildGroups` API는 생산물 카테고리만 필요한 기존 호출자를 위해 그대로 유지합니다. 유형별 선택 UI에서는 `BuildGroupsByType`를 사용해야 수술 및 기타 레시피가 생산물 없음 그룹에 섞이지 않습니다.

## 수송 적재 선택 유틸리티

`Lilly.Framework.Transport.TransferableSelectionUtility`는 `Dialog_LoadTransporters` 등의 수송 적재 목록에서 재사용할 수 있는 선택 알고리즘을 제공합니다. UI, Harmony 패치, 정렬 기준 및 실제 질량 계산 함수는 호스트가 소유합니다.

- `SelectMaximum`: 전체 / 폰 / 비폰 항목을 각 Transferable의 최대 수량으로 선택합니다.
- `SelectPawnCount`: 전달받은 목록 순서대로 지정한 폰 수를 선택하고, 남는 폰 행은 0으로 조정합니다. 우선순위가 중요하면 호출 전에 목록을 정렬해야 합니다.
- `FillItemsToMassCapacity`: 폰을 제외한 항목을 전달받은 순서대로 처리하며, 질량 계산 콜백과 이진 탐색으로 예약 질량을 제외한 용량까지 수량을 증가시킵니다. 기존 선택 수량을 줄이지 않습니다.

예시:

```csharp
TransferableSelectionUtility.SelectMaximum(
    transferables,
    TransferableSelectionKind.Pawns);

TransferableSelectionUtility.SelectPawnCount(
    sortedTransferables,
    requestedPawnCount);

TransferableSelectionUtility.FillItemsToMassCapacity(
    sortedTransferables,
    maxMass,
    reserveMass,
    () => CalculateCurrentMassUsage());
```

질량 콜백은 각 수량 변경 직후 전체 적재 질량을 반환해야 하며, 수량 증가에 따라 값이 감소하지 않는 단조 조건이어야 합니다. 예외가 발생하면 호출자에게 전파되므로, 필요하면 `SafeExecutionUtility`로 작업 경계를 감싸고 실패 여부를 확인하십시오.


## GraphicData 공통 복제

`Lilly.Framework.Core.GraphicDataCloneUtility.Clone`은 RimWorld 1.7의 GraphicData 설정 객체와 그 하위 구성을 독립적으로 복제합니다.

- shader parameters와 attach points의 항목을 개별 MemberwiseClone합니다.
- 첨부 GraphicData를 재귀 복제하고 공유 참조 및 순환 참조를 보존합니다.
- ShadowData, DamageGraphicData, AsymmetricLinkData와 손상 스크래치·Material 목록을 분리합니다.
- Graphic과 Material 같은 렌더링 리소스 자체는 새로 만들지 않고 공유합니다.

기본 호출은 원본의 현재 cached Graphic 참조를 MemberwiseClone으로 유지합니다. `resolveAndShareGraphicCache: true`를 지정하면 `source.Graphic`을 해석한 뒤 복제본과 첨부 GraphicData에 같은 렌더링 리소스를 연결합니다.

```csharp
GraphicData copy = GraphicDataCloneUtility.Clone(source.graphicData);

GraphicData copyWithResolvedCache = GraphicDataCloneUtility.Clone(
    source.graphicData,
    resolveAndShareGraphicCache: true);
```

이 유틸리티는 ThingDef 전체 복제, DefDatabase 등록, ContentFinderRequester 변경, 아이콘 초기화 또는 ThingDef 캐시 갱신을 수행하지 않습니다. 해당 수명주기는 호스트가 관리해야 합니다.


## 신규 Bill 반복 설정 기본값 API

`Lilly.Framework.Bills`는 새 제작 Bill에 반복 방식을 적용하는 공통 API를 제공합니다. UI, 프리셋 저장, 대상 Def 선택 및 규칙 우선순위 데이터는 호스트 모드가 소유합니다.

- `IBillDefaultsProvider`: 레시피별 규칙과 작업대별 fallback 규칙을 순서대로 제공합니다.
- `BillDefaultRule`: RepeatCount, TargetCount, Forever와 수량을 표현합니다.
- `BillDefaultsService.RegisterProvider`: 호스트 규칙 공급자를 등록합니다. 공급자는 Mod 시작 시 한 번 등록하고 모드 종료·재로딩 경계에서 `UnregisterProvider`로 해제할 수 있습니다.
- 레시피 규칙은 모든 공급자를 대상으로 먼저 검사합니다. 유효한 규칙이 없을 때만 작업대 규칙을 검사합니다.
- TargetCount는 `WorkerCounter.CanCountProducts`가 가능한 경우만 적용합니다. 불가능하면 다음 규칙으로 진행합니다.
- 동일한 순서로 규칙을 적용하며, 규칙 열거 중 공급자가 예외를 던지면 해당 공급자만 격리하고 다음 공급자를 계속 처리합니다.

예시:

```csharp
public sealed class MyBillDefaults : IBillDefaultsProvider
{
    public IEnumerable<BillDefaultRule> GetRecipeRules(RecipeDef recipe)
    {
        if (DefIdentity.Matches(recipeKeys, recipe))
            yield return new BillDefaultRule(BillDefaultMode.TargetCount, 20);
    }

    public IEnumerable<BillDefaultRule> GetWorkbenchRules(ThingDef workbench)
    {
        if (DefIdentity.Matches(workbenchKeys, workbench))
            yield return new BillDefaultRule(BillDefaultMode.RepeatCount, 5);
    }
}

// Mod 초기화 시 등록
BillDefaultsService.RegisterProvider(provider);
```

프레임워크 Harmony 패치는 `BillUtility.MakeNewBill`가 만든 Bill만 pending으로 표시하고, 해당 인스턴스가 `BillStack.AddBill`에 추가될 때 한 번 적용합니다. 따라서 클립보드에서 복제한 Bill과 이미 존재하는 Bill은 변경하지 않습니다. 직접 생성한 Bill에는 자동 적용되지 않으며, 호스트가 필요하면 `BillDefaultsService.ApplyToNewBill(workbenchDef, bill)`을 직접 호출할 수 있습니다.

이 API는 반복 방식·수량만 변경합니다. Bill UI, 저장 데이터, 레시피/작업대 선택, 정렬 및 다른 Bill 옵션은 호스트 책임입니다.


## ThingFilter / RecipeMakerProperties 복제

`Lilly.Framework.Core.ThingFilterCloneUtility.Clone`은 RimWorld의 `CopyAllowancesFrom`을 통해 허용 Def, 카테고리, 특수 필터, 품질·내구도 조건 및 기타 허용 설정을 새 ThingFilter로 복사합니다. 원본의 설정 변경 콜백은 복제하지 않습니다.

`Lilly.Framework.Core.RecipeMakerPropertiesCloneUtility.Clone`은 RecipeMakerProperties 전체 필드를 복제한 뒤 변경 가능한 목록과 재료 필터를 분리합니다.

- `defaultIngredientFilter`: ThingFilterCloneUtility로 독립 복제합니다.
- `skillRequirements`: 각 SkillRequirement 객체까지 새로 만듭니다.
- `recipeUsers`, `memePrerequisitesAny`, `researchPrerequisites`, `factionPrerequisiteTags`: 별도 목록으로 복사합니다.
- 목록 안의 Def 참조는 원본 Def를 공유합니다. scalar 필드와 Def 참조는 MemberwiseClone 결과를 유지합니다.

예시:

```csharp
ThingFilter ingredientFilter =
    ThingFilterCloneUtility.Clone(sourceFilter);

RecipeMakerProperties recipeMaker =
    RecipeMakerPropertiesCloneUtility.Clone(source.recipeMaker);
```


## ThingCategoryDef 계층 유틸리티

`Lilly.Framework.Core.ThingCategoryHierarchyUtility`는 카테고리 선택기, 저장고 필터, 의류·재료 목록에서 사용하는 상위 경로 탐색과 하위 카테고리 판별을 제공합니다.

- `GetAncestors(category, includeSelf, stopBefore)`: 현재 카테고리부터 부모 방향으로 조상 목록을 반환합니다.
- `ExpandHierarchy(categories, includeSelf, stopBefore)`: 여러 직접 카테고리를 조상까지 확장하고 중복을 제거한 뒤 계층 경로 순으로 반환합니다.
- `GetPath(category, separator, includeRoot)`: 최상위부터 현재 카테고리까지 지역화된 경로 문자열을 만듭니다. 기본적으로 Vanilla Root는 제외합니다.
- `IsInOrUnderCategory(candidate, selectedAncestor)`: 후보가 선택 카테고리 자신이거나 그 하위 카테고리인지 검사합니다.
- `ThingDefHasCategory(thingDef, selectedAncestor)`: ThingDef의 직접 카테고리 중 하나가 선택 카테고리 아래에 있는지 검사합니다.

모든 부모 탐색은 순환 참조를 감지해 무한 루프를 방지합니다.

```csharp
IReadOnlyList<ThingCategoryDef> categories =
    ThingCategoryHierarchyUtility.ExpandHierarchy(
        apparelDefs.SelectMany(def => def.thingCategories ?? Enumerable.Empty<ThingCategoryDef>()),
        stopBefore: ThingCategoryDefOf.Root);

string path = ThingCategoryHierarchyUtility.GetPath(selectedCategory);
bool matches = ThingCategoryHierarchyUtility.ThingDefHasCategory(
    apparelDef, selectedCategory);
```

이 API는 카테고리 데이터만 계산하며 UI, 필터 상태, 선택 카운트 및 저장값은 소유하지 않습니다.


## Storyteller 공통 설정 API

`Lilly.Framework.Storytellers`는 StorytellerDef 복제·등록, StorytellerCompProperties 구성, 컴포넌트 순서 프로필, 스칼라 필드 오버라이드를 위한 공통 API입니다. 프레임워크는 편집 UI와 호스트 모드의 프로필 저장소를 소유하지 않습니다.

- `StorytellerDefCloneUtility.Clone`: 원본 StorytellerDef와 변경 가능한 설정 객체 그래프를 분리 복제합니다. 중첩 Def, Unity Object, Type, delegate 및 ModContentPack 참조는 공유합니다. 복제할 수 없는 필드 대입은 선택적 경고 콜백으로 알립니다.
- `StorytellerComponentUtility`: 사용 가능한 StorytellerCompProperties 타입을 검색하고, 타입 유효성을 검사하며, 인스턴스 생성·타입 복원을 수행합니다.
- `StorytellerComponentLayoutUtility`: 원본 컴포넌트 인덱스와 추가 타입 이름으로 저장 레이아웃을 만들고 적용합니다. 추가·삭제·이동 시 `comp:index:field` 오버라이드 경로도 함께 재배치합니다.
- `StorytellerFieldOverrideUtility`: `def:Field` / `comp:Index:Field` 경로를 사용하는 필드 검색, 값 직렬화·역직렬화, 단일/일괄 오버라이드 적용을 제공합니다.
- `StorytellerDefRegistrationUtility`: 완성된 복제본을 DefDatabase에 등록·해제하고 선택창 메타데이터를 적용합니다.

예시:

```csharp
using Lilly.Framework.Storytellers;

StorytellerDef clone = StorytellerDefCloneUtility.Clone(source);
List<StorytellerComponentLayoutEntry> layout =
    StorytellerComponentLayoutUtility.CreateDefaultLayout(clone);

StorytellerComponentLayoutUtility.TryAddComponent(
    clone, layout, selectedPropertiesType, out string addError);

StorytellerFieldOverrideUtility.SaveOverride(
    fieldOverrides, "comp:0:minDaysPassed", "12");

foreach (string warning in StorytellerFieldOverrideUtility.ApplyOverrides(
    clone, fieldOverrides))
    Log.Warning(warning);

bool registered = StorytellerDefRegistrationUtility.TryRegisterClone(
    clone, customDefName, label, description, visible, listOrder, out string error);
```

레이아웃 편집을 시작할 때 호스트 프로필의 `hasCustomComponentLayout`이 false이면 `CreateDefaultLayout` 결과를 저장하고 true로 변경해야 합니다. 저장된 레이아웃 적용은 원본 StorytellerDef를 복제한 직후 실행하고, 그 다음 필드 오버라이드를 적용합니다.

이 API는 Incident 일정, 추가 StorytellerTick, 난이도·월드 런타임 전환, 프로필 UI 및 모드별 이름 생성 정책을 제공하지 않습니다. 리스트·SimpleCurve·FloatRange·중첩 객체 편집기도 이 스칼라 오버라이드 API의 범위가 아닙니다.


## TargetPicker 후보 목록 분리

호스트가 프리셋에 연결할 Def와 공통 설정 탭에서 실제로 수정할 Def가 다르면 `IEquipmentSettingsTargetPickerProvider.GetTargetPickerTargets()`를 구현합니다. 적용 대상 탭은 해당 후보를 표시하고 활성 프리셋에 연결하며, Stats / RecipeWorktables 등의 공통 탭과 Apply 버튼은 기존 `IEquipmentSettingsHost.GetTargets()`만 사용합니다. 기존 호스트는 새 인터페이스 없이 이전 동작을 유지합니다.


TargetPicker 후보 목록을 별도로 제공하는 호스트는 `IEquipmentSettingsTargetPickerProvider.SelectAllTargetsByDefault`로 최초 선택 정책을 명시합니다. 다른 모드의 모든 Def가 후보가 되는 UI는 의도하지 않은 전체 프리셋 연결을 막기 위해 false를 사용할 수 있습니다. 기존 TargetPicker 호스트는 기존 전체 선택 기본값을 유지합니다.


## 제3자 코드 및 라이선스 고지

현재 탭 템플릿 불러오기 메뉴의 hover 하위 메뉴 동작과 FloatMenu 거리 처리는 kathanon의 [RimWorld-FloatSubMenu](https://github.com/kathanon/RimWorld-FloatSubMenu) 구현을 바탕으로 수정했습니다. 해당 구성요소에는 BSD 3-Clause License가 적용되며, 원 저작권·조건·면책 문구는 저장소 루트의 [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt)에 보존되어 있습니다. 이 고지는 Lilly Framework 자체 코드의 GPL-3.0-only 라이선스를 대체하지 않습니다.


게임 중 메뉴의 기본 열 너비는 280px이며, 표시 중인 등록 버튼 중 가장 긴 라벨을 측정해 메뉴 전체 너비를 자동 확장합니다(최대 640px 또는 화면 가용 너비). 오른쪽 끝을 유지하며 왼쪽으로 확장하고, 등록 버튼은 라벨 길이와 무관하게 동일한 45px 최소 높이·0.85배 배율·7px 간격을 사용합니다. 등록 버튼이 표시되면 기본 상향 확장으로 기존 하단 위치를 유지합니다.


## 공통 태그 관리 API

`Lilly.Framework.Tags`는 소비 모드가 소유하는 태그 데이터 모델과 대상별 연결 기능을 제공합니다. `FrameworkTagLibrary`와 `FrameworkTagAssignments`를 소비 모드의 ModSettings 또는 GameComponent에 보관하며, Framework는 저장 범위나 대상 수명주기를 대신 결정하지 않습니다.

- 태그는 변경 가능한 이름과 분리된 고유 ID로 식별합니다.
- 하나의 대상에 여러 태그를 지정하고, 여러 대상을 대상으로 태그를 일괄 지정할 수 있습니다.
- 태그 이름 중복을 대소문자 구분 없이 검사하고, 색상은 RGB 16진수 6자리로 저장합니다.
- 다중 대상 태그 지정창 아래에 새 태그 입력란을 제공하며, 창을 열면 입력란에 자동 포커스됩니다. Enter와 추가 버튼은 같은 동작을 수행합니다. 입력 이름이 기존 태그와 중복되면 기존 태그를 선택 대상에 지정하고, 없으면 라이브러리 맨 아래에 새 태그를 생성해 지정합니다. 각 태그의 E 버튼은 공통 라벨 편집기에서 이름과 배경색을 바꿉니다. 변경은 즉시 소비 모드의 저장 콜백으로 전달됩니다. 삭제·순서 조정이 필요한 소비 모드를 위해 별도 FrameworkTagManagerWindow API도 호환용으로 유지합니다.
- RimWorld 기본 원반형 HSV 색상 휠 및 밝기 조절, 프리셋 팔레트와 RGB 16진수 입력을 지원하는 공통 색상 선택창, 한 줄 태그 칩 렌더러를 제공합니다.
- 태그별 폴더 생성·이름 변경·순서 변경·삭제와 대상별 폴더 배치를 지원합니다. 폴더 삭제 시 포함 항목은 기본 폴더로 이동합니다.
- 태그 할당/해제와 폴더 배치를 함께 처리하는 공통 관리 API, 중복 이름 확인 후 생성 또는 기존 태그 지정, 전체 태그 해제와 선택 태그 교체 API를 제공합니다.
- Organizer형 태그별 그룹화, 다중 태그 항목의 중복 그룹 표시, 미분류 그룹, 태그 이름 검색 및 태그별 활성/잠금/활성화 상태 집계 함수를 제공합니다.
- 읽기 전용 시스템 미분류 태그와 Any / All / Unassigned 필터를 지원합니다. 알 수 없는 태그 ID는 정규화 중 자동 삭제하지 않습니다.

사용법과 코드 예제는 [Tag management skill](Skills/tag-management/SKILL.md)을 참고하세요. 소비 모드는 태그 데이터 저장, 대상 식별, 검색·그룹화 정책을 계속 소유합니다.


## 바닐라 모드 옵션 아래 항목 등록 API

`Lilly.Framework.UI.ModOptionsMenuEntryRegistry`는 게임 설정의 바닐라 **모드 옵션** 버튼 바로 아래에 소비 모드의 추가 진입 버튼을 등록합니다. 바닐라 버튼 및 원래 동작은 유지됩니다. 항목의 표시 순서, 표시/활성 조건, 툴팁, 중복 등록 방지 및 클릭 예외 격리를 Framework가 처리합니다.

API 사용법과 검증 기준은 [Mod Options menu entries Skill](Skills/mod-options-menu-entries/SKILL.md)을 참고하세요.


## 커스텀 머리 부착 의류 레이어

커스텀 `ApparelLayerDef`의 머리 렌더 노드 연결과 사용자 지정 패턴 판정은 `Lilly.ApparelLayerManager.ApparelLayerRenderUtility`가 소유합니다. 해당 기능을 사용하는 소비 모드는 Lilly Apparel Layer Manager를 필수 의존성으로 선언하고 `ApparelLayerRenderUtility.IsHeadAttachedLayer(layer)`를 호출해야 합니다. Framework 단독 설치는 커스텀 머리 레이어를 머리 노드로 재지정하지 않습니다. Framework의 `EquipmentApparelLayerUtility.IsHeadAttachedLayer(layer)`는 기존 소비 모드의 소스 호환성을 위한 레거시 래퍼이며 Manager가 로드되면 Manager API에 위임합니다. Framework는 별도로 기본 몸체 숨김과 커스텀 ApparelLayerDef 런타임 등록 API를 제공합니다. 자세한 내용은 [머리 부착 의류 레이어 API 스킬](Skills/head-attached-apparel-layers/SKILL.md)을 참고하세요.


## 게임 중 메뉴 즐겨찾기 바로가기 API

`Lilly.Framework.UI.FavoriteShortcutRegistry`는 소비 모드의 독립적인 액션을 게임 중 메뉴 옵션 열 왼쪽 패널에 등록하는 공용 API입니다. 바닐라 메뉴 버튼과 별도로 동작하므로 기존 Save, Options, 종료 항목을 대체하지 않습니다.

- `Register(id, label, action, tooltip, order, isVisible, isEnabled, isFavoriteByDefault)`로 등록합니다. ID는 `MyMod.OpenDashboard`처럼 모드별 고유 이름을 사용합니다.
- 라벨과 툴팁은 등록 시 번역하지 않은 키를 전달합니다. Framework가 실제 표시 시점에 현재 언어로 해석합니다.
- `isFavoriteByDefault: false`는 최초에 패널 목록에서 숨기는 opt-in 등록입니다. 즐겨찾기가 하나도 선택되지 않아도 편집 버튼은 표시되므로 사용자가 첫 항목을 직접 켤 수 있습니다.
- 사용자의 선택은 Framework ModSettings의 `favoriteShortcutIds` / `hiddenFavoriteShortcutIds`에 저장됩니다. 소비 모드가 현재 로드되지 않아도 해당 ID를 삭제하지 않습니다.
- 같은 ID를 다시 등록하면 액션·라벨·순서가 교체되고 기본값이 갱신됩니다. 이미 저장된 사용자 선택은 유지됩니다. `Unregister`는 등록만 해제하며 저장값은 보존합니다.
- `IsFavorite` / `SetFavorite`는 소비 모드의 자체 UI와 Framework 패널 사이에서 선택 상태를 공유할 때 사용합니다.
- `ShowPanelHeader`, `ShowManageMode`, `PanelWidth`로 제목, 편집 버튼, 패널 너비를 조정할 수 있습니다. 제목을 숨겨도 관리 버튼은 독립적으로 표시할 수 있습니다.

API 시그니처, 예제와 RimWorld 1.7 검증 절차는 [Favorite shortcuts Skill](Skills/favorite-shortcuts/SKILL.md)을 참고하세요. 소비 모드는 자기 액션과 표시 조건만 소유하며 패널 UI와 즐겨찾기 저장은 Framework가 담당합니다.
