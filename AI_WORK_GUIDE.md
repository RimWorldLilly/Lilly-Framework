# Lilly Framework — AI 작업 가이드

## 1. 프로젝트 개요

- 모드 이름: Lilly Framework
- PackageId: Lilly.Framework
- AssemblyName: Lilly.Framework
- RootNamespace: Lilly.Framework
- GitHub: https://github.com/RimWorldLilly/Lilly-Framework
- 기본 브랜치: main
- 지원 게임: RimWorld 1.7
- 빌드: .NET SDK 10 이상 / Harmony 3.0 (필수 참조)
- 목적: 장비·의류 공통 설정 모델, 탭별 독립 적용 UI, Def 적용 및 선택적 호스트 탭 확장 제공
- 상태: 공통 프리셋 / 템플릿 / 백업, Modify / Clone 유틸리티 및 ApparelAppearance API 구현. RimWorld 실제 실행 및 EDP / Clothes 통합 미검증.

외부 모드가 자체 소유 ThingDef 한두 개만 공통 탭으로 편집하는 요구는 [Focused Host 설계](plan.md)의 REQ-27을 따른다. 제작 작업대 선택은 RecipeWorktables 탭으로 recipeMaker.recipeUsers와 implied RecipeDef를 동기화하는 기능이며, 맵에 설치된 작업대의 BillStack에 Bill을 자동으로 추가하는 기능이 아니다. REQ-27의 전용 편의 API는 아직 계획 단계이므로 구현되었다고 가정하지 않는다.

공통 UI 배치 규칙: 모든 버튼·토글·필터·라벨 열·입력 필드는 고정 폭 또는 명시적인 최대 폭을 사용한다. 긴 버튼 문구는 짧게 표시하고 전체 설명은 툴팁으로 제공한다. 검색은 고정 폭의 검색 라벨 / 입력 / 필터 그룹으로 구성하며 한 줄 전체를 채우지 않는다. 설정 방식과 값 입력을 한 줄에 배치할 수 있으면 두 줄로 분리하지 않는다. 공통 탭별 저장·불러오기는 하단의 현재 탭 도구 모음만 사용하며 목록 내부의 중복 Save/Load 컨트롤을 만들지 않는다. 하단 도구 모음의 현재 탭 복사·붙여넣기·저장·불러오기, 프리셋 지정, 적용 명령은 가로 공간이 충분할 때 한 줄에 정렬하고 좁은 창에서만 두 줄로 전환한다. Modify 원본 복원을 제공하는 호스트는 IEquipmentSettingsApplyCancellationHost를 구현하고 적용 취소를 통해 런타임 Def 스냅샷을 복원하되 프로필 값은 유지한다.

호스트 커스텀 탭은 EquipmentSettingsTab의 적용 콜백 오버로드에서 Action<EquipmentSettingsContext> 콜백을 지정할 수 있다. 이 오버로드는 기존 생성자 시그니처를 유지해 이전에 컴파일된 소비 모드와 바이너리 호환성을 보존한다. Framework 하단의 현재 탭만 적용 버튼은 커스텀 탭 콜백을 실행한 뒤 host.WriteSettings()를 호출한다. 커스텀 탭은 공통 DisabledTabIds 체크 목록과 활성 탭 일괄 적용 대상에 자동 포함되지 않는다.

공통 탭은 EquipmentSettingsProfile.DisabledTabIds로 일괄 적용 포함 여부를 저장한다. UI에서는 탭 상단에 적용 포함/제외 버튼을 만들지 않는다. 공통 탭을 우클릭하면 체크박스 목록 창을 열어 일괄 적용 대상 탭을 선택하며, 변경 즉시 기존 DisabledTabIds를 갱신하고 호스트 설정을 저장한다. 현재 탭 적용은 이전에 적용된 탭의 기능 마스크와 현재 탭을 합쳐 복원하며, 활성 탭 일괄 적용은 각 대상 프로필의 체크 상태를 기준으로 다시 계산한다. 직접 IEquipmentSettingsHost를 구현하는 호스트는 IEquipmentSettingsTabApplyHost 지원 여부와 적용 후처리 경로를 함께 확인한다.

작업 시작 시 루트 README.md 전체, 이 파일, [RimWorldModBase 공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)을 읽는다. Framework API를 소비 모드에 통합할 때는 [Skills/README.md](Skills/README.md)와 [소비 모드 통합 가이드](Skills/INTEGRATION_GUIDE.md)를 먼저 읽고, 해당 기능의 SKILL.md 및 실제 Source 구현을 확인한다.

## 2. 실제 소스 구조

| 경로 | 역할 |
|---|---|
| Source/Settings/EquipmentSettingsModels.cs | IExposable 공통 설정 모델 및 탭 단위 설정 스냅샷 |
| Source/Core/EquipmentSettingsFeatures.cs | 공통 기능 플래그 및 공통 탭 ID |
| Source/Core/DefIdentity.cs | PackageId|DefName 식별 키, 레거시 DefName 선택값 검사 및 마이그레이션 |
| Source/Core/DefSelectionUtility.cs | Def 검색·정렬·선택 필터·모드 그룹화, 실제 작업대 필터, 표시 목록 일괄 선택 및 모드/카테고리 tri-state 선택 요약 API |
| Source/Core/SafeExecutionUtility.cs | 예외 격리 실행, 결과 fallback 및 중복 오류 로그 억제 |
| Source/Core/RecipeProductCategoryUtility.cs | RecipeDef 생산/수술/기타 유형 분류, 생산물 ThingCategory 계층 트리, 특수 생산물·미분류 그룹 |
| Source/Core/ThingCategoryHierarchyUtility.cs | ThingCategoryDef 조상 확장, 경로 생성, 하위 카테고리 매칭 (cycle-safe) |
| Source/UI/ModCategoryTreeDrawer.cs | 여러 독립 창에서 재사용하는 모드/계층 카테고리/항목 선택 UI, 창별 접힘 상태와 검색 중 조상 경로 임시 확장 |\n| Source/UI/ModOptionsMenuEntryRegistry.cs | 바닐라 설정의 Mod Options 버튼 바로 아래에 소비 모드 진입 항목을 등록하는 API |\n| Source/Patches/ModOptionsMenuEntryPatches.cs | Dialog_Options 내부의 바닐라 ModSettings 행 다음에 등록 항목을 렌더링하는 범위 제한 패치 |
| Source/Core/GraphicDataCloneUtility.cs | GraphicData mutable child graph 복제 및 Graphic cache 공유 정책 |
| Source/Core/ThingFilterCloneUtility.cs | ThingFilter 허용 설정 복제 |
| Source/Core/RecipeMakerPropertiesCloneUtility.cs | RecipeMakerProperties의 목록·재료 필터·SkillRequirement 독립 복제 |
| Source/Transport/TransferableSelectionUtility.cs | TransferableOneWay 최대 선택, 폰 수 제한, 질량 용량 기준 적재 알고리즘 |
| Source/Storytellers/StorytellerDefCloneUtility.cs | StorytellerDef 및 변경 가능한 설정 객체 그래프 복제 |
| Source/Storytellers/StorytellerComponentUtility.cs | StorytellerCompProperties 검색, 검증, 생성, 타입 복원 |
| Source/Storytellers/StorytellerComponentLayoutUtility.cs | 컴포넌트 레이아웃 생성·적용·추가·삭제·이동 및 override 경로 재배치 |
| Source/Storytellers/StorytellerFieldOverrideUtility.cs | StorytellerDef / CompProperties 스칼라 필드 검색·직렬화·적용 |
| Source/Storytellers/StorytellerDefRegistrationUtility.cs | 런타임 StorytellerDef 복제본 DefDatabase 등록·해제·메타데이터 적용 |
| Source/Bills/BillDefaultRule.cs | 신규 생산 Bill의 RepeatCount / TargetCount / Forever 기본값 규칙 |
| Source/Bills/IBillDefaultsProvider.cs | 호스트가 제공하는 레시피·작업대별 Bill 기본값 규칙 |
| Source/Bills/BillDefaultsService.cs | 공급자 등록, 규칙 우선순위, 신규 Bill pending 추적 및 적용 |
| Source/Patches/BillDefaultsPatches.cs | BillUtility.MakeNewBill / BillStack.AddBill 신규 Bill 추적 패치 |
| Source/Integration/EquipmentSettingsHost.cs | 호스트 계약, 기본 Modify 통합, IEquipmentSettingsTabApplyHost 탭별 적용 진입점 |
| Source/Integration/EquipmentSettingsPresetHost.cs | 대상별 PresetLibrary 적용 호스트 계약 및 기본 클래스 |
| Source/Settings/EquipmentPresetLibrary.cs | 카테고리·프리셋·대상 연결·전역 템플릿 저장 모델 |
| Source/UI/EquipmentSettingsTabRegistry.cs | 공통 탭 구성, 호스트 탭 위치 해석 및 Window별 선택기 상태 전달 |
| Source/UI/ModCategoryTreeDrawer.cs | 모드 목록 / 들여쓰기 계층 카테고리 트리 / 항목 목록 공통 UI, ThingCategory 어댑터, 검색 및 상태 필터 |\n| Source/Tags/FrameworkTagModels.cs | 태그 정의 라이브러리, 대상별 다중 태그 연결, 보존형 정규화 및 Any/All 필터 모델 |\n| Source/Tags/FrameworkTagColorUtility.cs | RGB 색상 검증, 팔레트 및 자동 전경색 대비 계산 |\n| Source/UI/FrameworkTagManagerWindow.cs | 소비 모드 소유 태그 라이브러리의 생성·이름 변경·삭제·색상·순서 관리 창 |\n| Source/UI/FrameworkTagSelectionWindow.cs | 여러 대상 태그 지정, 하단 즉시 생성, 중복 이름 기존 태그 할당, E 이름/색상 편집 창 |\n| Source/UI/FrameworkTagWidgets.cs | 한 줄 태그 칩 및 넘침 툴팁 렌더러 |

| Source/UI/EquipmentSettingsWindow.cs | 적용 대상 공통 탭의 모드 / ThingCategoryDef / 타깃 아이콘 그리드 3열 선택기, 공통 탭 렌더링, 템플릿 조작, 적용 UI |
| Source/UI/EquipmentSettingsCommonTabDrawer.cs | 공통 설정 탭에서 ModCategoryTreeDrawer를 사용하는 Stats/재료/태그/작업대 선택 렌더링 및 프로필별 편집 콜백 |
| Source/Application/EquipmentSettingsApplier.cs | 기존 ThingDef에 공통 설정 적용, implied RecipeDef 및 캐시 갱신 |
| Source/Application/EquipmentSettingsBackupManager.cs | PackageId별 generic IExposable XML 백업 / 복원 |
| Source/Application/PresetStorageUtility.cs | 대상 Def 독립형 IExposable 개별 프리셋 파일 CRUD 및 PackageId/컬렉션별 XML 저장 |
| Source/Application/EquipmentRecipeUtilities.cs | implied / existing explicit RecipeDef 작업대 일괄 등록 |
| Source/Application/EquipmentDefCloneService.cs | ThingDef Clone 생성 및 호스트 소유 generated Def 갱신 |
| Source/UI/EquipmentPresetLibraryWindow.cs | 프리셋 분류, CRUD, 기본값, 대상 할당 및 전체 백업 UI |
| Source/Application/EquipmentDefSnapshotManager.cs | Modify 방식의 원본 Def 런타임 스냅샷/복원 |
| Source/Application/EquipmentApparelLayerManager.cs | 커스텀 ApparelLayerDef 생성·갱신 |
- 머리 부착 렌더링은 Lilly Apparel Layer Manager 전용이다. 신규 소비 코드는 `Lilly.ApparelLayerManager.ApparelLayerRenderUtility`를 참조하며 Framework의 `EquipmentApparelLayerUtility`는 레거시 호환 래퍼로만 취급한다.
- `EquipmentApparelLayerManager`는 커스텀 ApparelLayerDef 등록을 중앙화한다. 소비 모드는 자체 저장 설정을 Framework의 `EquipmentCustomApparelLayer` 모델로 변환해 `RegisterAll`을 호출할 수 있고, DefName 검증은 공개 `IsValidDefName`을 사용한다.
- Framework의 `PawnRenderNodeWorkerBodyPatch`는 별도 기능인 `EquipmentApparelAppearanceExtension.HideBaseBodyWhenWorn`만 처리한다. 이를 머리 렌더링 패치와 혼동하거나 제거하지 않는다.
| Source/Defs/EquipmentStatFactorsExtension.cs | 장비 StatFactor DefModExtension |
| Source/Defs/EquipmentApparelLayerDrawOrderExtension.cs | ThingDef별 ApparelLayer drawOrder 오버라이드 |
| Source/Defs/EquipmentApparelAppearanceExtension.cs | 해당 의상 착용 시 기본 몸체 표시 정책 |
| Source/Patches/StatWorker_EquipmentFactorsPatch.cs | 착용 의류 및 주 무기 StatFactor 계산 |
| Source/Patches/PawnApparelTrackerSortLayerOrderPatch.cs | 착용 의류의 ThingDef별 레이어 정렬 |
| Source/Patches/PawnRenderNodeWorkerBodyPatch.cs | 선택된 의상 Def의 기본 몸체 숨김 처리 |
| Source/Initialization/FrameworkBootstrap.cs | Framework Harmony 패치 등록 |
| Languages/ | 영어 및 한국어 UI 문자열 |
| Skills/README.md 및 기능별 SKILL.md | AI 소비 모드 개발자가 공통 API를 검색·통합하기 위한 사용법, 예제, 책임 경계 및 검증 절차. 계층 탐색 UI는 Skills/category-tree-picker/SKILL.md 참조 |
| Skills/INTEGRATION_GUIDE.md | 소비 모드 통합 순서, 참조·의존성 설정, 데이터·UI·적용 책임 및 결과 보고 기준 |
| About/About.xml | PackageId, 모드 메타데이터 및 의존성 |


### ModCategoryTreeDrawer 사용 경계

공통 모드 / 카테고리 / 항목 탐색 UI는 `Source/UI/ModCategoryTreeDrawer.cs`에서 단일 구현합니다. 새 창에서 계층 선택기를 만들 때 모드별 버튼을 하나씩 만들거나, 카테고리 단계마다 다음 화면을 여는 버튼 구조를 작성하지 않습니다.

- 창별 상태는 `ModCategoryTreeState` 필드에 저장합니다. 정적 전역 상태를 사용하지 않습니다.
- 입력 항목과 카테고리는 같은 `List` 인스턴스로 재사용합니다. 목록 내용을 제자리에서 변경한 경우 `InvalidateDataCache()`를 호출해 정렬·카테고리 인덱스·탐색 캐시를 무효화합니다.
- `ModCategoryTreeItem<T>`에 키, 라벨, 모드 정보, Value, 카테고리 키를 전달합니다.
- `ModCategoryTreeNode`의 ParentKey가 계층을 정의합니다. 부모 카테고리 선택은 모든 후손 노드의 항목을 포함합니다.
- 카테고리 가지는 기본 펼침 상태이며 `CollapsedCategoryKeys`에 저장된 노드만 접힙니다. `SetCategoryExpanded`, `IsCategoryExpanded`, `SetAllCategoriesExpanded`로 개별/전체 상태를 제어합니다. 검색 중에는 일치하는 하위 항목의 조상 경로를 임시로 펼치며, 검색을 지우면 이전 접힘 상태를 복원합니다.
- 카테고리 행은 일반 텍스트 선택 행과 바닐라 Reveal/Collapse 화살표로 구성합니다. 각 카테고리 수준마다 버튼을 만들거나 단계별 다음 화면으로 이동하는 UI를 작성하지 않습니다.
- 검색, 전체/활성/비활성 상태 필터, 모드별 제한, 카테고리별 개수, 현재 표시 항목 전체 선택/해제는 공통 드로어가 처리합니다.
- 값 변경과 저장은 호출자가 소유합니다. 사용자 지정 항목 UI는 drawItem 콜백을 사용하고, 실제 선택 변경은 전달된 setSelected 콜백으로 반영합니다.
- 기본 3열은 모드 / 카테고리 / 항목입니다. `showModColumn: false`면 카테고리 / 항목 2열로 사용할 수 있습니다. 카테고리가 없는 항목 집합은 카테고리 열을 생략합니다.
- 이 UI는 일반 선택 UI이며 실제 ThingFilter 허용 항목 편집에 쓰지 않습니다. 진짜 `ThingFilter` 설정은 바닐라 `ThingFilterUI.DoThingFilterConfigWindow`를 호출합니다.

독립 선택기의 상세 API와 예제는 [Category tree picker SKILL](Skills/category-tree-picker/SKILL.md)을 확인하고, 장비 호스트 통합은 [Equipment settings host SKILL](Skills/equipment-settings-host/SKILL.md)을 확인합니다.

## 3. 호스트 통합 정책

- 호스트는 EquipmentSettingsProfile을 자체 ModSettings 또는 프리셋 안에 보관한다.
- 개별 탭/전역 프리셋 파일은 PresetStorageUtility를 사용한다. 저장 모델은 IExposable이면 되며 대상 ThingDef 선택을 요구하지 않는다. 전체 ModSettings 백업은 EquipmentSettingsBackupManager를 사용한다.
- 호스트는 IEquipmentSettingsHost를 구현하고 EquipmentSettingsWindow를 연다.
- 기본 EquipmentSettingsHostBase는 Modify 전용 편의 구현이다. 대상 ThingDef의 원본을 런타임에 한 번 캡처하고 적용할 때마다 원본 복원 후 공통 설정을 적용한다.
- 단일 프로필 호스트는 Profile을 직접 보관하며 현재 계약을 유지한다.
- 대상별 프리셋이 필요한 호스트는 EquipmentSettingsPresetHostBase와 EquipmentPresetLibrary를 사용한다. 대상 연결 키는 DefIdentity.GetKey(def)의 PackageId|DefName 형식이며 미할당 Def에는 기본 프리셋이 적용된다.
- 여러 모드의 Def를 저장 목록으로 참조하는 호스트는 DefIdentity.GetKey / Matches / Resolve / ResolveAll / MigrateLegacyKeys를 우선 사용한다. Resolve는 키가 정확히 하나의 Def를 가리킬 때만 반환하며, 중복 DefName-only 값은 null로 처리한다. ResolveAll은 중복된 구형 DefName에 해당하는 모든 로드 Def를 반환한다. 레거시 키 마이그레이션은 동일 이름 Def가 여러 개면 모두 고유 키로 확장하며, 현재 로드되지 않은 Def의 레거시 값은 삭제하지 않는다.
- Def 선택 UI의 공통 검색 / 정렬 / 선택 필터 / 모드 그룹에는 DefSelectionUtility를 우선 사용한다. 선택 필터는 canonical key와 레거시 DefName을 모두 인식한다. 도메인 전용 검색 필드는 additionalSearchValues 콜백으로 전달하고, 게임 UI(Window/Rect/스크롤/체크박스)는 호스트가 소유한다.
- 공통 탭 템플릿 불러오기 메뉴는 현재 모드의 저장 항목과 다른 모드별 항목을 같은 최상위 메뉴에 표시한다. 다른 모드 항목은 hover 하위 메뉴이며, 해당 PackageId의 같은 TabId 템플릿만 표시한다. 모드 이름과 PackageId를 함께 표시하고, 선택 시 현재 프로필의 현재 탭만 CopyTabFrom으로 불러온다. 다른 탭이나 저장 원본은 변경하지 않는다.
- 공통 설정 목록은 각 탭 / 목록별로 선택 상태 보기 필터를 독립 유지한다. 일반 목록은 전체 / 활성화됨 / 비활성화됨 순환 필터를, Stats와 RecipeWorktables는 항목 제목 오른쪽의 전체 / 체크됨 / 체크 안 됨 버튼을 사용한다. 필터는 저장값을 변경하지 않는다. 스탯은 Base / Factor / Offset 중 하나라도 KeepOriginal이 아닌 StatDef를 활성으로 판정하고, 다른 선택 목록은 프로필에 해당 키가 존재하는지를 기준으로 판정한다. Stats 항목명은 표시 라벨만 한 줄로 표시하고 DefName은 항목 툴팁에 제공한다. Stats 검색은 비교 Def 선택·해제 컨트롤 오른쪽의 고정 폭 검색 입력으로 표시하고, RecipeWorktables는 적용 방식 왼쪽 / 검색 및 필터 오른쪽으로 같은 줄에 둔다. 공통 설정 UI는 현재 탭 Save/Load만 노출하고 ThingCategory 등 각 목록 안에는 중복 저장·불러오기 버튼을 표시하지 않는다.
- 공통 선택기에서 카테고리 정보가 있는 목록은 모드 / 카테고리 / 항목 3열로, 카테고리 계층이 없는 목록은 모드 / 항목 2열로 렌더링한다. 각 열의 세로 스크롤은 독립적이며 공통 탭은 EquipmentSettingsWindow의 바깥 스크롤 래퍼를 사용하지 않고 실제 표시 영역을 선택기에 전달한다. 제작 재료와 레시피 작업대는 ThingCategoryHierarchyUtility 경로를 사용하고, Stats는 StatCategoryDef를 사용한다. Trade Tags와 Apparel Tags의 카테고리는 태그를 사용하는 ThingDef들의 ThingCategory 합집합이다. 누락 저장 항목은 기본 전체 보기에서 표시하고 프로필 값을 임의로 버리지 않는다.
- EquipmentSettingsCommonTabDrawer의 공통 목록 상태 필터와 탐색은 Framework UI 책임이다. GetCustomTabs()에 등록한 호스트 전용 UI에는 자동 적용되지 않는다.
- 공통 EquipmentSettingsWindow의 TargetPicker는 **적용 대상 공통 탭**으로 제공한다. 별도 좌우 분할 패널을 만들지 않고 다른 설정 탭과 같은 전체 너비 편집 영역에서 렌더링한다. 탭 콘텐츠는 모드 / ThingCategoryDef / 대상 아이콘 그리드의 3열 UI를 제공한다. ThingCategoryHierarchyUtility로 상위 카테고리를 포함해 분류하고, DefSelectionUtility.GetSelectionSummary로 모드·카테고리 그룹의 None / Partial / All 상태를 실제 선택 상태와 별도로 표시한다. 그룹 체크박스와 현재 필터 행 클릭의 역할을 분리하며, SetSelectionForVisible에는 전체 Def 목록과 최종 표시 목록을 각각 전달한다. 타일 그리드는 현재 스크롤 영역의 행만 그려 대량 Def 미리보기 비용을 제한한다.
- 선택적 호환성 코드, 독립 UI 섹션, 확장 콜백처럼 실패를 격리해도 나머지 작업을 계속할 수 있는 경계에는 SafeExecutionUtility.TryRun을 사용한다. 반환 bool을 확인하고 fallback을 명시한다. 필수 작업이나 상태를 부분 변경할 수 있는 작업을 성공처럼 무조건 무시하도록 감싸지 않는다.
- 레시피 선택 UI의 제품 카테고리 트리는 RecipeProductCategoryUtility.BuildGroups를 우선 사용한다. 레시피 포함 조건과 미분류 그룹 표시명·키는 호스트가 제공하고, 카테고리별 UI 및 실제 선택 상태는 호스트가 소유한다.
- 일반 ThingCategoryDef 계층 탐색, 경로, 하위 카테고리 일치에는 ThingCategoryHierarchyUtility를 사용한다. 검색 UI, 체크 상태, 선택 집계는 호스트가 소유한다. 순환 부모 참조가 있는 모드 Def도 cycle-safe API를 통해 탐색한다.
- 수송 적재 목록에서 최대 선택 / 폰 수 제한 / 질량 용량 채우기는 TransferableSelectionUtility를 우선 사용한다. 우선순위 정렬과 질량 계산 콜백은 호스트가 제공하며, 이 유틸리티는 UI·Harmony 패치를 소유하지 않는다.
- 기존 StorytellerDef를 복제·편집하는 모드는 Lilly.Framework.Storytellers의 clone, component discovery/layout, scalar field override, Def registration API를 우선 사용한다. 편집 UI, 프로필·세이브 저장, Def 이름 정책, 추가 StorytellerTick, Incident 스케줄링은 호스트 책임이다. 레이아웃을 적용한 다음 scalar overrides를 적용해야 한다.
- 신규 제작 Bill 반복 기본값이 필요하면 Lilly.Framework.Bills의 IBillDefaultsProvider를 등록한다. 레시피 규칙 전체를 작업대 fallback보다 우선 처리하며, TargetCount 적용 불가 시 다음 규칙으로 넘어간다. 표준 BillUtility.MakeNewBill 생성물만 BillStack.AddBill 시 한 번 적용하며 clipboard clone / 기존 Bill은 수정하지 않는다. 프리셋 저장·Def 선택·규칙 순서는 호스트가 담당한다.
- 공통 프리셋은 이름과 설명을 저장한다. 프리셋 관리자의 검색은 두 필드를 함께 검색하므로 소비 모드의 기존 프리셋 설명은 `EquipmentPresetDefinition.Description`으로 마이그레이션한다.
- Clone 호스트는 EquipmentDefCloneService를 사용하거나 ApplyTargets를 직접 재정의한다. Clone 서비스는 새 ThingDef를 등록하고 updateExisting=true일 때 같은 ContentPack 소유의 generated Def만 갱신한다. 다른 소유자의 Def는 절대 덮어쓰지 않는다.
- Clone 서비스는 기존 implied RecipeDef 동기화를 시도하지만, 명시적 RecipeDef 생성/복제/삭제, 레시피 없는 원본에서 신규 레시피 생성 및 오래된 생성 Def 정리는 호스트의 explicitRecipeHandler / Clone 정책이다.
- 대상 필터는 호스트가 엄격히 지정한다. 프레임워크가 자동으로 모든 모드 Def를 수정하지 않는다.
- 기본 Modify 호스트는 이전 적용 집합에서 선택 해제된 Def를 원본 스냅샷으로 복원하고, 현재 선택된 대상에만 활성화된 기능을 적용한다.
- EquipmentSettingsFeatures에 없는 공통 기능은 편집기에서 제외되고 해당 설정도 Def에 적용하지 않는다. 프로필 값은 지우지 않으므로 기능을 다시 활성화하면 복원된다.
- TargetPicker를 켜면 EquipmentSettingsTabIds.TargetPicker 공통 탭을 표시하고, UI에서 선택한 대상만 ApplyTargets로 전달한다. 끄면 적용 대상 탭을 숨기고 호스트가 반환한 대상 전체를 사용한다. TargetPicker 탭에는 프로필 스냅샷 복사·붙여넣기 및 탭 템플릿 작업을 노출하지 않는다.
- 공통 설정 탭의 현재 탭 복사 / 현재 탭 붙여넣기 / 현재 탭 저장 / 현재 탭 불러오기는 탭별 본문에서 제거하고 공용 하단 도구 모음으로 이동한다. 도구 모음은 선택 대상에 현재 프리셋 지정 버튼 바로 왼쪽에 배치한다. 탭 상단에는 적용 포함 / 제외 버튼을 만들지 않는다. 탭을 우클릭하면 공통 탭 체크 목록 창을 열어 일괄 적용에 포함할 탭을 변경한다.
- 프리셋 호스트의 Apply 창에서는 선택 대상을 활성 프리셋에 일괄 연결한 뒤 적용할 수 있다.

## 4. 탭 확장 규약

EquipmentSettingsTab은 고유 ID, label, DrawContent, placement, anchorTabId, order, IsVisible을 가진다.

- First, Last: 공통 탭 전체 앞/뒤.
- Before, After: Common EquipmentSettingsTabIds의 ID를 앵커로 지정.
- 같은 앵커 위치는 Order 및 등록 순서로 정렬한다.
- 커스텀 탭 ID는 common tab ID와 겹치면 무시된다. Lilly.<PackageId>.<Feature> 형태를 권장한다.
- 앵커 공통 탭을 기능 플래그로 숨겨도 원래 공통 순서 인덱스를 기준으로 배치한다.
- 탭 콘텐츠 Draw 함수는 현재 UI 호출 중 RimWorld GUI API만 사용한다. 다른 창·스크롤 상태는 호스트가 관리한다.
- 기본 커스텀 탭은 Framework 스크롤 래퍼를 사용한다. 전체 영역형 대시보드는 EquipmentSettingsTab(useFrameworkScroll: false)로 표시하고 내부 스크롤을 호스트가 관리한다.
- 창에 종속된 임시 편집 상태는 IEquipmentSettingsWindowLifecycleHost의 열기/닫기 콜백에서 초기화·폐기한다.
- 사용자가 현재 탭만 적용을 누를 때 커스텀 탭 저장이 필요하면 EquipmentSettingsTab의 적용 콜백 오버로드를 사용한다. 탭 자체에 중복 Apply/Cancel 버튼을 만들지 말고 Framework 하단 도구 모음에 맡긴다.
- 스크롤 위치는 Framework 스크롤을 사용하는 탭에 한해 현재 창 내부에서 탭 ID별로 유지한다.

## 5. Def 적용 규약

- 장비 옵션의 Def 참조는 DefName으로 저장하고, 적용 시 GetNamedSilentFail로 재해결한다. 프리셋 대상 연결과 비교 Def는 PackageId와 DefName을 함께 사용해 모드 간 동명 Def를 구분한다.
- 누락 Def 참조는 저장 목록에서 임의로 제거하지 않는다.
- Replace에서 모든 선택이 누락된 경우 원본 목록을 유지한다. 의도적으로 빈 목록으로 비우려면 설정 목록 자체가 비어 있어야 한다.
- EquipmentStatMode는 KeepOriginal / SetValue / RemoveOriginal.
- EquipmentListMode는 KeepOriginal / Add / Replace / Remove.
- EquipmentRecipeUserMode는 KeepOriginal / Add / Replace / None.
- ClearOriginalStats는 관련 StatDef가 누락되지 않았을 때만 Base/Offset을 전체 초기화한다. Factor는 Framework Extension을 통해 별도로 관리한다.
- Apparel 설정은 ThingDef.IsApparel인 대상에만 적용한다.
- ApparelAppearance는 별도 feature flag다. RemoveCompColorable은 CompColorable만 제거하고, HideBaseBodyWhenWorn은 DefModExtension을 붙여 선택된 의상만 기본 몸체를 숨긴다. ingredient color override는 recipeMaker.useIngredientsForColor를 변경한다.
- Implied recipes는 Make_<defName>과 Bulk 변형을 찾아 재료, 결과 수량, 작업량, 작업대 및 ingredient color flag를 동기화한다.
- EquipmentRecipeUtilities는 기존 implied 레시피 또는 지정받은 기존 explicit RecipeDef의 recipeUsers를 Add / Replace 한다. recipeMaker == null Def에서 새 RecipeDef를 생성하지 않는다.
- Lilly-Bill-Presets의 Bill 반복 기본값 적용은 별도 후속 기능이다. 현재 API가 제공하지 않으며 recipeUsers 등록과 혼동하지 않는다.
- WorkGiverDef.fixedBillGiverDefs는 recipeUsers와 다른 자동 작업 연결이므로 호스트에서 별도 정의 / 패치한다.
- Clone 서비스의 standalone RecipeDef 처리 콜백은 호스트가 소유한다.
- Shared cache refresh는 ThingCategory child cache, StorageSettings, ApparelProperties, PawnApparelGenerator 및 WorkTable allRecipes cache를 갱신한다.

## 6. 저장 데이터 및 스냅샷

- 프로필은 Scribe로 호스트 모드가 저장한다. 프레임워크는 호스트 ModSettings를 자동 소유하지 않는다.
- EquipmentPresetLibrary, shared template library도 IExposable이며 호스트 설정에 포함해 저장한다.
- EquipmentSettingsBackupManager는 generic IExposable XML 백업을 Config/LillyFramework/<PackageId>/에 저장한다. 백업 파일은 호스트의 ModSettings / 프리셋을 대체하지 않고 내보내기·복원 수단이다.
- EquipmentSettingsProfile과 하위 모델은 IExposable이다.
- Def 참조 문자열과 비활성 탭 데이터는 저장 후 보존한다.
- Modify SnapshotManager는 process/runtime memory only이다. 세이브 로드 또는 게임 재시작 뒤 원본 복원 보장으로 설명하지 않는다.
- Snapshot 복원은 현재 프레임워크가 관리하는 확장(StatFactor, LayerDrawOrder)을 복사한다. 다른 모드 고유 extension 객체의 깊은 복제를 보장하지 않는다.
- 호스트가 EquipmentSettingsHostBase를 사용할 때 대상 범위와 원본 스냅샷 수명/초기화 타이밍을 확인한다.

## 7. 알려진 제한 및 검증 요구

- Clone 서비스는 생성 및 호스트 소유 generated Def 갱신의 기본 경로다. EDP 전용 explicit RecipeDef 전체 수명주기 정책을 자동 대체하지 않는다.
- ThingDef 복제에서 GraphicData 하위 구조를 새로 복제해야 하면 GraphicDataCloneUtility.Clone을 사용한다. 기본은 원본 cached Graphic 공유, 필요할 때 resolveAndShareGraphicCache=true로 원본 Graphic을 해석해 공유한다. Graphic/Material 리소스는 복제하지 않으며 Def 등록·ContentFinderRequester·ThingDef 캐시 갱신은 호스트 책임이다.
- RecipeMakerProperties 복제에는 RecipeMakerPropertiesCloneUtility.Clone을 우선 사용한다. ThingFilter만 독립 복제해야 하면 ThingFilterCloneUtility.Clone을 사용한다. 목록 컨테이너는 분리하지만 목록 속 Def 참조는 공유하고, SkillRequirement 객체는 별도 복제한다.
- EDP 및 Lilly-Clothes로의 실제 이전, 기존 설정 마이그레이션은 진행하지 않았다.
- 로컬 Windows RimWorld 설치 빌드, GitHub Actions 컴파일, 게임 로드, UI 테스트 결과는 작업 완료 시 별도로 기록한다.
- 현재 Harmony patch order는 다른 모드의 StatWorker patch와 상호작용할 수 있다.
- 대량 타깃 처리에서 DefDatabase 전체 카테고리 및 작업대 캐시를 갱신하므로 성능 검증이 필요하다.
- explicit RecipeDef가 없는 의류 및 recipeMaker 없이 자체 레시피가 연결되는 모드는 호스트 전용 적용기를 작성해야 한다.
- selector lists는 DefDatabase 기반이다. 대량 선택기의 가상화·검색 캐시 최적화는 후속 작업 후보이다.

## 8. 신규 Bill 반복 기본값 API 통합

신규 생산 Bill의 기본 반복 모드 API는 이미 구현되어 있다. 소비 모드는 Lilly.Framework.Bills의 IBillDefaultsProvider를 구현하고 BillDefaultsService.RegisterProvider로 등록한다. 자세한 절차는 [Bill defaults SKILL.md](Skills/bill-defaults/SKILL.md)를 기준으로 한다.

- 제공 규칙: RepeatCount / TargetCount / Forever.
- 모든 provider의 RecipeDef별 규칙이 ThingDef 작업대 fallback 규칙보다 먼저 평가된다.
- provider 등록 순서와 각 provider가 반환한 규칙의 열거 순서가 우선순위를 정한다.
- TargetCount를 지원하지 않는 레시피는 해당 규칙만 건너뛰고 다음 규칙을 평가한다.
- 표준 BillUtility.MakeNewBill 반환 객체만 추적해 BillStack.AddBill에서 한 번 적용한다. 기존 Bill 및 Clipboard clone은 자동 변경하지 않는다.
- 소비 모드는 프리셋 UI, 규칙 데이터와 정렬, Def 선택 및 저장을 소유한다. Def 식별에는 DefIdentity를 사용한다.
- EquipmentRecipeUtilities.recipeUsers 작업대 연결과 WorkGiverDef.fixedBillGiverDefs 자동 작업 연결은 별도 기능이다.

## 9. 사용자 확정 설계

- 프레임워크 이름: Lilly Framework.
- 공통 장비/의류 설정 UI 및 적용 알고리즘을 공용화한다.
- Lilly-Equipment-Def-Preset-Creator는 주요 기능 참고 대상, Lilly-Clothes는 Modify 적용 참고 대상이다.
- 사용하지 않는 공통 탭은 기능 플래그로 제거할 수 있다.
- 호스트는 공통 탭 앞/뒤에 자체 탭을 삽입할 수 있다.
- 각 호스트 모드는 자신의 Def 적용 대상과 고유 로직을 소유한다.
- 새 탭을 숨겨도 프로필 데이터는 삭제하지 않는다.

## 10. 작업 전 확인 사항

- Root README → 이 문서 → Base README 순으로 읽는다.
- 신규 기능 전 rimworld-reuse-catalog 및 Base docs/REUSABLE-CODE-CATALOG.md를 확인한다.
- C# 개발, UI, 빌드, 문서, 릴리스 변경에 해당하는 Base skill을 확인한다.
- 공통 API를 바꾸면 README.ko/en, AI_WORK_GUIDE, plan 및 Base reuse catalog의 일관성을 갱신한다.
- C# 프로젝트 파일 변경 후 Release 빌드와 생성 DLL 여부를 반드시 확인한다. GitHub Actions는 DLL이 변경된 경우 Assemblies/Lilly.Framework.dll을 커밋하고 같은 커밋에서 About patch 및 CHANGELOG를 다음 누적 커밋 번호로 갱신한다.
- 빌드, 게임 로드, UI 테스트는 실제 수행 여부를 구분해 보고한다.


## TargetPicker 선택 상태 저장 (2026-12-27)

- 공통 `EquipmentSettingsWindow`의 적용 대상 선택 집합은 창 인스턴스에서만 관리하지 않는다. `EquipmentSettingsTargetSelectionStorage`를 통해 `SaveGameDataStorage`에 PackageId별 세이브 저장한다.
- 최초 설정은 전체 선택이다. 사용자가 전체 해제하거나 일부를 선택하면 선택 목록과 이미 인식된 Def 키 목록을 함께 저장한다. 빈 선택도 유효한 저장 상태이며, 저장 후 재진입 시 전체 선택으로 초기화하지 않는다.
- 최초 저장 이후 새로 추가된 Def는 기본 전체 선택 규칙을 따르되, 이미 인식된 기존 Def의 사용자가 해제한 상태는 보존한다.
- 메인 메뉴에서 열린 경우는 활성 세이브가 없으므로 현재 애플리케이션 세션에서만 상태를 유지한다.
- 이 기능은 Framework 공통 UI 책임이다. 소비 모드에 별도 TargetPicker 저장 코드를 중복 구현하지 않는다.


## TargetPicker 전체 선택 / 해제 범위

- 상단 전체 선택 및 전체 해제 버튼은 검색문, 상태 필터, 선택 모드, 선택 카테고리와 관계없이 호스트의 전체 `GetTargets()` 집합을 변경한다.
- 상단 전체 해제는 현재 화면에 보이는 항목만 제거하지 않고 선택 집합 전체를 비운다. 그래서 검색/모드/카테고리 탐색 후에도 숨겨진 기존 선택이 남지 않는다.
- 모드 행, 카테고리 행, 커버 파츠 행, 개별 아이템 체크는 해당 그룹 또는 표시 아이템만 변경한다.
- 대상 항목 열의 상태 필터는 Framework 공통 `ModCategoryTreeDrawer.DrawSelectionStatusFilters` 렌더러를 재사용하고, 타일의 선택 체크박스는 왼쪽에 이름을 오른쪽에 배치한다.
- `IEquipmentSettingsTargetPickerRequiredSelectionProvider`를 구현한 호스트는 필수 선택 Def를 공급할 수 있다. 이 Def는 기존 저장값의 해제 상태, 전체 해제 및 그룹 해제와 관계없이 체크 상태를 유지한다.
- 커버 파츠 열은 공통 UI가 각 ThingDef의 `ApparelProperties.bodyPartGroups`를 읽어 구성한다. 무기처럼 그룹이 없는 대상은 별도 "커버 파츠 없음" 그룹에 표시한다.
- UI 텍스트와 툴팁에서 전체 범위와 부분 선택 범위를 구분한다.


## Separate TargetPicker candidates from settings Apply targets

- The common EquipmentSettingsWindow supports optional IEquipmentSettingsTargetPickerProvider. Use it when the Defs users assign to presets differ from the Defs edited by common settings tabs. GetTargetPickerTargets() supplies the Mod / ThingCategory / tile picker; IEquipmentSettingsHost.GetTargets() continues to supply EquipmentSettingsContext.SelectedTargets and the targets passed to Apply. The footer assignment action writes selected picker Defs through EquipmentPresetLibrary.AssignTarget and then calls WriteSettings(). Hosts can synchronize preset-managed Def components in that callback. Without the optional interface, TargetPicker retains its original behavior.


- IEquipmentSettingsTargetPickerProvider also exposes SelectAllTargetsByDefault. Hosts with broad, cross-mod candidate lists should return false to avoid selecting every Def on first open; new candidates follow this policy. Previously saved selections are preserved. Hosts without the provider keep the original select-all behavior.

## 소비 모드 API 사용 현황 및 공개 API 호환성 규칙

- 중앙 등록부는 이 저장소의 `Consumers/` 디렉터리입니다. 소비 모드마다 `Consumers/<모드명>.json` 파일을 하나씩 둡니다. 파일명은 GitHub 저장소의 모드명으로 하고, 정확한 식별자는 JSON의 `packageId`에 기록합니다.
- 신규 소비 모드가 Framework API를 실제 코드에서 사용하기 시작하면 통합 작업과 함께 등록 파일을 만듭니다. 통합 중이면 `status: in-progress`, 사용 코드 통합이 끝나면 `status: active`로 둡니다. 더 이상 Framework API를 사용하지 않으면 파일을 삭제하지 말고 `status: retired`로 보존합니다.
- `apis`에는 문서 예시나 검토만 한 API가 아니라 소비 모드 소스 코드가 실제 참조하는 공개 타입과 멤버만 기록합니다. 각 항목에 정확한 정규화 API 심볼, 호출 멤버, 소비 모드 내 호출 파일 경로, 실제 사용 목적을 기록합니다.
- Framework 버전, 빌드 검증, 게임 내 검증 상태를 구분해 기록합니다. 실행하지 않은 검증을 성공으로 표시하지 않습니다.
- 소비 모드에서 API 호출을 추가·변경·제거하면 해당 JSON도 같은 작업에서 갱신합니다. 활성 API가 하나도 남지 않으면 파일을 `retired`로 변경합니다.
- 공개 API의 시그니처, 상속 계약, 기본 동작 또는 의미를 변경하기 전에는 반드시 `Consumers/*.json`에서 영향받는 타입과 멤버를 검색합니다. 해당 모드의 실제 저장소와 `callSiteFiles`를 열어 등록 내역이 현재 코드와 일치하는지도 확인합니다.
- 등록부는 영향 분석을 위한 추적 자료이며 코드 참조를 자동 탐지하는 완전한 의존성 분석기가 아닙니다. 누락되거나 오래된 등록부만 믿고 사용자가 없는 API라고 판단하지 않습니다. 필요하면 GitHub 소스 검색으로 추가 소비자를 확인합니다.
- 활성 소비 모드가 사용하는 API를 깨뜨리는 변경은 기본적으로 금지합니다. 가능한 경우 기존 시그니처와 동작을 유지하는 호환 래퍼를 제공하고, 이전 API는 마이그레이션 기간 동안 Obsolete로 표시합니다.
- 호환 유지가 불가능한 경우에는 영향받는 모든 활성 소비 모드의 이전 작업과 빌드·동작 검증 계획을 먼저 확정하고, API 제거 및 마이그레이션 지침을 CHANGELOG와 문서에 명시합니다. 소비 모드를 확인하지 않은 상태에서 선행 삭제하지 않습니다.
- 등록 양식은 [Consumers/README.md](Consumers/README.md)와 [Consumers/_TEMPLATE.json](Consumers/_TEMPLATE.json)을 기준으로 합니다.


## 11. 타이틀 메뉴 버튼 확장 API

- 타이틀 메뉴 버튼은 `Lilly.Framework.UI.MainMenuButtonRegistry`로만 등록한다. LMM, Pawn Editor 등 소비 모드가 별도 `MainMenuDrawer` / `OptionListingUtility` 렌더러나 스크롤 영역을 중복 구현하지 않는다.
- Framework가 기본 옵션 목록 병합, 버튼 너비와 크기, 간격, 아래쪽 확장, 오른쪽 공식 링크 열 위치 및 스크롤을 소유한다. 기본값은 열 너비 230px, 바닐라 버튼 높이 배율 0.85, 등록 버튼 기준 높이 30px, 같은 0.85배 적용 후 실제 높이 약 25.5px, 간격 5px, 최대 아래쪽 확장 110px이다. 버튼을 지나치게 축소하지 말고 바닐라 버튼과 Framework 등록 버튼에 같은 배율을 적용한다. 타이틀 메뉴 기본 목록도 등록 버튼이 없어도 화면 가용 높이를 넘으면 공통 세로 스크롤로 감싼다.
- `Register`는 바닐라 기본 옵션 뒤에 추가하고, `RegisterBefore(targetButtonLabel, button)`은 대상 옵션 바로 앞에 삽입한다. `"Mods"`처럼 원본 번역 키를 전달하는 것을 권장한다. Framework가 실제 메뉴 목록을 병합하는 시점에 현재 언어로 번역해 비교하므로 등록 시점과 메뉴 생성 시점의 번역 준비 상태 차이 및 언어 변경에 안전하다. 이미 번역된 표시 문자열도 하위 호환으로 지원한다.
- 여러 등록 버튼이 같은 기본 옵션을 대상으로 하면 낮은 `order`부터 표시하고, 동률이면 등록 순서를 유지한다. 삽입 대상이 없으면 버튼을 버리지 않고 기본 목록 끝에 표시하며 경고를 한 번 기록한다.
- 등록 ID는 PackageId/모드 식별자를 접두사로 사용한다. 같은 ID 재등록은 기존 항목을 교체한다. `isVisible` / `isEnabled` 콜백은 GUI 중 반복 호출될 수 있으므로 빠르고 부작용 없이 작성한다.
- Framework는 바닐라 옵션 목록을 보존해 다른 모드가 기존 목록에 추가한 항목을 같은 스크롤 영역에서 표시한다. 자체 Prefix에서 새 목록을 구성해 직접 그리는 모드는 렌더링 직전에 `MainMenuButtonRegistry.InsertRegisteredButtons(options)`를 호출해야 등록 버튼을 합친다. 공유 목록을 폐기하고 연동 API도 호출하지 않는 타 모드의 내부 렌더링은 Framework가 자동으로 수정할 수 없다.
- Framework가 소유하지 않는 메인 메뉴 UI를 소비 모드가 직접 그리지 않는다. 폰 편집기와 모드 관리자처럼 자체 창을 여는 기능은 등록 버튼의 action에서 해당 기능만 호출한다.
- 구현 파일: `Source/UI/MainMenuButtonRegistry.cs`, `Source/Patches/MainMenuButtonPatches.cs`. 자세한 통합 예제와 검증 항목은 [Main-menu button skill](Skills/main-menu-buttons/SKILL.md)을 따른다.
- 실제 RimWorld 1.7에서 기본 버튼 순서, 다른 모드 추가 옵션 병합, 다중 등록 순서, 클릭, 스크롤 및 사용자 지정 렌더러 조합을 별도 검증한다. CI 컴파일 성공만으로 런타임 UI 호환성 완료라고 기록하지 않는다.


## 12. 게임 중 메뉴 버튼 확장 API

- 게임 플레이 중 메인 메뉴 버튼으로 열리는 저장 / 옵션 / 나가기 메뉴에 버튼을 추가할 때는 `Lilly.Framework.UI.InGameMenuButtonRegistry`를 사용한다. 타이틀 화면은 `MainMenuButtonRegistry`를 사용하며 두 등록부는 서로 독립적이다.
- Framework가 바닐라 in-game primary option list 삽입, 메뉴 열 너비, 등록 버튼 크기, 옵션 간격, 목록 내용 기반 높이 확장, 최대 표시 높이 및 초과 목록 스크롤을 관리한다. 기본 열 너비는 280px이며 표시 중인 등록 버튼 중 가장 긴 라벨을 측정해 최대 640px 또는 화면 가용 너비까지 메뉴 전체를 자동 확장한다. 확장은 왼쪽으로 이뤄지며 오른쪽 가장자리는 유지한다. 바닐라 및 등록 버튼은 45px 최소 높이에 0.85배를 적용하고 옵션 간격은 7px로 통일한다. 등록 버튼의 라벨 길이는 개별 버튼 높이를 바꾸지 않고 공유 메뉴 너비를 늘린다. 전체 옵션 높이가 화면 가용 공간 또는 `MaximumVisibleHeight`(기본 720px)를 넘으면 세로 스크롤을 사용한다. `ExpandUpwardForRegisteredButtons`는 기본 true이며 표시 중인 등록 행 높이만큼 메뉴 상단을 위로 이동해 기존 하단을 유지한다. 추가 버튼이 없는 바닐라 메뉴에도 기본 스크롤 처리를 적용한다. `TopExpansion`은 레이아웃에 영향을 주지 않는 폐기 예정 호환 속성이다.
- `Register`는 바닐라 옵션 뒤에 추가하고 `RegisterBefore` / `RegisterAfter`는 현재 언어의 표시 라벨 앞 / 뒤에 삽입한다. 등록 순서는 낮은 `order` 먼저, 다음은 등록 순서다. 같은 ID는 교체하며 `Unregister`로 제거한다. 대상이 없는 현재 게임 상태에서는 항목을 목록 끝에 보존하고 경고를 한 번 기록한다.
- `isVisible` / `isEnabled` 콜백은 GUI 중 반복 실행되므로 빠르고 부작용 없이 작성한다. 버튼 action에서 창을 열거나 작업을 예약하고, GUI 그리기 중 무거운 처리를 하지 않는다.
- 다른 모드가 `MainMenuDrawer` / `OptionListingUtility` 기본 렌더러를 교체한다면 최종 게임 중 메뉴 옵션 목록을 그리기 직전에 `InGameMenuButtonRegistry.InsertRegisteredButtons(options)`를 호출한다. 타이틀 메뉴, 설정 창, 언어 선택 목록에는 호출하지 않는다. 사용자 지정 렌더러는 공개 레이아웃 속성을 이용해 자체 너비·스크롤을 관리한다.
- 구현 파일: `Source/UI/InGameMenuButtonRegistry.cs`, `Source/Patches/MainMenuButtonPatches.cs`. 통합 예제와 RimWorld 1.7 검증 목록은 [In-game menu button skill](Skills/in-game-menu-buttons/SKILL.md)을 따른다.
- 실제 게임 중 메뉴가 열린 상태에서 바닐라 저장 / 옵션 / 나가기 버튼 보존, 여러 소비 모드 순서, 긴 라벨에 따른 메뉴 자동 너비 확장과 오른쪽 기준점 유지, 등록 버튼 높이·간격 일치, `ExpandUpwardForRegisteredButtons` 사용 시 상단 확장 및 하단 정렬, 기본 하향 확장/스크롤, 클릭, 가시성/활성 상태, 타 모드 메뉴 패치와의 상호작용을 확인한다. CI 성공만으로 UI 런타임 검증을 완료했다고 기록하지 않는다.



소비 모드는 자체 진입 버튼을 필요한 게임 중 메뉴 항목에 등록한다. 바닐라 `Options` 버튼 바로 다음에 배치하려면 `InGameMenuButtonRegistry.RegisterAfter("Options".Translate().ToString(), ...)`를 사용한다. 타깃 라벨은 현재 언어의 표시 문자열이어야 하며, 누락되면 버튼은 목록 끝에 안전하게 추가됩니다.

## 게임 중 메뉴 버튼 레이아웃 기본값 및 긴 라벨 처리

- 게임 중 메뉴의 기본 열 너비는 280px이며, 표시 중인 등록 버튼 중 가장 긴 라벨에 맞춰 최대 640px 또는 화면 가용 너비까지 자동 확장한다. 확장은 왼쪽으로 이뤄지고 오른쪽 끝을 유지한다.
- 바닐라와 Framework 등록 버튼은 모두 45px 최소 높이에 0.85배를 적용해 약 38.25px로 표시하고 옵션 간격은 7px로 통일한다. 등록 버튼은 라벨 길이 때문에 개별 높이가 달라지지 않는다. 라벨의 가로 폭이 부족하면 공유 메뉴 열을 확장한다.
- ExpandUpwardForRegisteredButtons 기본값은 true다. 등록 행 높이와 간격만큼 메뉴 상단을 올리고 기존 하단 위치를 유지한다. 필요 시 소비 모드가 false로 설정할 수 있다.
- 소비 모드에서 개별 버튼 폭/높이 또는 별도 메뉴 렌더러를 만들지 않는다. 긴 문구는 메뉴의 자동 너비 확장에 맡기고, 보충 설명은 Tooltip으로 제공한다.


## 바닐라 모드 옵션 메뉴 항목 등록

- 소비 모드가 게임 설정의 기존 Mod Options 버튼 바로 아래에 별도 진입 버튼을 추가할 때 `Lilly.Framework.UI.ModOptionsMenuEntryRegistry`를 사용한다.
- 기존 바닐라 버튼의 위치, 클릭 동작, `Dialog_ModSettings`는 교체하거나 수정하지 않는다.
- `ModOptionsMenuEntryRegistry.Register`는 모드 초기화 시 한 번 호출한다. 동일 ID는 교체되고 `Unregister`로 등록을 해제한다.
- 등록 항목은 낮은 `order`부터 표시한다. 라벨과 툴팁은 소비 모드의 번역 키를 사용한다.
- 표시/활성 콜백은 빠르고 부작용 없이 작성한다. 콜백 및 클릭 예외는 개별 항목 경계에서 격리한다.
- Framework는 `Dialog_Options.DoWindowContents` 안의 정확한 바닐라 `ModSettings` 버튼 다음에서만 항목을 표시한다. 다른 Listing_Standard 창에는 추가 항목을 그리지 않는다.
- 실제 소비 모드 통합 예제와 게임 내 검증 항목은 [Mod Options menu entries Skill](Skills/mod-options-menu-entries/SKILL.md)을 따른다.



## 공통 태그 관리 API 구현 파일

- `Source/Tags/FrameworkTagModels.cs`: 안정 ID 기반 태그 정의, 다중 대상 할당, 가상 미분류 태그, Any/All/Unassigned 판정.
- `Source/Tags/FrameworkTagFolderModels.cs`: 태그별 폴더 CRUD, 기본 폴더 정규화, 대상-태그-폴더 연결, 폴더 삭제 시 기본 폴더 이동 및 일괄 정리.
- `Source/Tags/FrameworkTagGrouping.cs`: 태그별 다중 그룹화, 미분류 그룹, 태그명 검색, 활성/보호/활성화 조건을 주입받는 상태 통계.
- `Source/UI/FrameworkTagFolderManagerWindow.cs` 및 `FrameworkTagFolderSelectionWindow.cs`: 폴더 관리와 다중 대상 폴더 이동 UI.
- 태그와 폴더 데이터는 소비 모드의 ModSettings 또는 GameComponent가 소유합니다. 폴더 기능을 사용할 때는 별도 `FrameworkTagFolderAssignments` 필드를 저장하고, 기존 태그 선택/관리 창의 폴더 모델 오버로드를 사용합니다.

## 소비 모드 소유 라벨 편집 API

- `Source/Tags/FrameworkLabelColorUtility.cs`: 공통 RGB 색상 검증, 팔레트 및 자동 전경색 대비 계산.
- `Source/UI/FrameworkLabelEditorWindow.cs`: 라벨 이름·배경색 편집 창. 공통 HSV 색상 선택창을 열며 중복 이름 검사와 저장은 소비 모드 콜백이 소유.\n- `Source/UI/FrameworkColorPickerWindow.cs`: RimWorld 기본 HSV 원반 휠과 밝기 조절, 프리셋 팔레트 및 RGB HEX 입력을 제공하는 독립 재사용 창.
- `Source/UI/FrameworkLabelWidgets.cs`: 배경색과 자동 대비 글자색을 사용하는 라벨 렌더러.
- 사용법과 호출 예제는 `Skills/label-editing/SKILL.md`를 참조.


## 모드 변경으로 제거된 Def 참조 방어

- 다른 모드의 업데이트·비활성화·삭제로 기존 `ApparelLayerDef` 참조가 해석되지 않으면, `ThingDef.apparel.layers` 안에 `null`이 남을 수 있다. Def 참조가 항상 존재한다고 가정하지 않는다.
- `PawnApparelTrackerSortLayerOrderPatch`의 Prefix는 착용 의류를 정렬하기 전에 각 의류의 레이어 목록을 검사하고, 해석되지 않은 null 항목만 제거한다. null 목록은 빈 목록으로 복구한다. 남은 레이어가 없을 때는 RimWorld의 `LastLayer` 기본값(Belt)을 그대로 사용한다.
- `ThingDef.apparel` 또는 착용 의류/ThingDef 자체가 비정상이라 바닐라 비교자를 안전하게 실행할 수 없으면 null-safe 정렬로 바닐라 메서드를 우회한다. Postfix와 모든 우선순위 조회도 `LastLayer` 직접 접근 대신 마지막 유효 레이어를 확인한다.
- 경고는 문제가 된 Def별로 제한한다. 삭제된 Def를 가짜로 재생성하거나 다른 모드의 DefDatabase를 수정하지 않는다. 이 복구는 현재 런타임 ThingDef의 손상된 참조만 정리하며, 원본 모드가 복구되면 Def 참조는 다음 게임 시작에서 다시 해석된다.

## 게임 중 메뉴 즐겨찾기 패널 API

- `Source/UI/FavoriteShortcutRegistry.cs`: 게임 중 메뉴 옵션 열 왼쪽의 빈 영역에 표시되는 즐겨찾기 패널 등록 API. 소비 모드는 `FavoriteShortcutRegistry.Register`로 ID·라벨·액션·툴팁·순서·표시/활성 조건을 등록하고, 클릭 시 등록한 액션이 그대로 실행된다.
- 패널은 `MainTabWindow_Menu` 내부에 그려지며, Framework가 창 너비를 패널 폭만큼 왼쪽으로 확장하고 옵션 열 그룹을 오른쪽으로 이동시켜 오른쪽 기준선과 바닐라 웹 링크 열을 보존한다. 표시 중인 즐겨찾기가 하나도 없으면 패널이 나타나지 않고 바닐라 메뉴와 동일하다.
- 사용자는 패널 헤더의 편집 버튼으로 관리 모드를 열어 항목별 체크박스를 토글할 수 있고, 선택은 Framework 모드 설정(`favoriteShortcutIds` / `hiddenFavoriteShortcutIds`)에 즉시 저장된다. 명시적 사용자 선택이 등록 시 기본값(`isFavoriteByDefault`)보다 항상 우선하며, 로드되지 않은 모드의 ID는 보존하고 자동 삭제하지 않는다.
- 패널 레이아웃과 스크롤, 관리 모드, 선택 저장은 Framework 책임이고, 항목의 액션·라벨·표시 조건은 소비 모드가 소유한다. `InGameMenuButtonRegistry`(옵션 목록 삽입)와 독립적이므로 같은 액션을 양쪽에 등록할 수 있다.
- 사용법과 호출 예제는 `Skills/favorite-shortcuts/SKILL.md`를 참조.
