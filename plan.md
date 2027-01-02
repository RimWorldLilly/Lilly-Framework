# Lilly Framework 개발 계획

## 계획서 관리

| 항목 | 값 |
|---|---|
| 계획 상태 | [~] 프레임워크 공통 기능 구현 및 CI 검증 대기, 실제 게임·호스트 통합 미검증 |
| 최종 갱신일 | 2026-12-29 |
| 모드 이름 | Lilly Framework |
| GitHub 저장소 | https://github.com/RimWorldLilly/Lilly-Framework |
| PackageId | Lilly.Framework |
| 기본 브랜치 | main |
| 대상 게임 | RimWorld 1.7 |
| 빌드 환경 | .NET SDK 10 |
| 현재 단계 | 프리셋 라이브러리·템플릿·백업, Modify/Clone, 레시피·ApparelAppearance 공용 API 구현 |

상태: [ ] 미착수 · [~] 진행 중 · [?] 조사/결정 필요 · [x] 구현 및 필수 검증 완료 · [!] 차단

## 1. 목적과 범위

장비·의류 관련 모드마다 반복해서 작성하는 Stats, Crafting, Apparel, Categories 등의 UI와 Def 적용 코드를 공통 라이브러리로 분리한다.

참고:
- [Lilly-Equipment-Def-Preset-Creator](https://github.com/RimWorldLilly/Lilly-Equipment-Def-Preset-Creator): 공통 UI와 Clone Def 처리 구조의 주 참고 대상.
- [Lilly-Clothes](https://github.com/RimWorldLilly/Lilly-Clothes): 기존 Def를 직접 수정할 때 원본 스냅샷을 복원하는 Modify 처리 참고 대상.

원본 EDP 저장소에서 LICENSE 파일을 찾지 못했으므로 소스 코드를 그대로 복제하지 않고 구조·동작을 참고해 독립 구현한다.

## 2. 사용자 확정 요구사항

| ID | 요구사항 | 수용 기준 | 상태 |
|---|---|---|---|
| REQ-01 | 공통 설정 데이터 제공 | Stat, 제작, ThingCategory, Trade Tags, Apparel Tags, BodyPart, ApparelLayer, Weapon 모델 제공 | [~] |
| REQ-02 | 공통 설정 UI 제공 | 모드 그룹·검색·체크·수치 편집 및 탭 단위 복사/템플릿 제공 | [~] |
| REQ-03 | 공통 탭 제외 | 호스트 기능 플래그에 없는 탭은 표시하지 않고 프로필 데이터는 보존 | [~] |
| REQ-04 | 자체 탭 삽입 | First/Before/After/Last 위치 및 가시성 콜백 지원 | [~] |
| REQ-05 | Modify 적용 | 최초 원본 스냅샷 후 매 적용마다 복원하고 설정 재적용 | [~] |
| REQ-06 | Clone 호스트 확장 | 호스트가 Clone/RecipeDef 생성을 재정의하고 공통 적용기를 재사용 가능 | [~] |
| REQ-07 | 세이브 설정 호환 | 프로필 IExposable, DefName 참조 보존, 미등록 Def 안전 처리 | [~] |
| REQ-08 | 캐시/스탯 공통 처리 | Implied Recipe, ThingCategory, Worktable cache 및 StatFactor 처리 | [~] |
| REQ-09 | 프리셋 라이브러리 | 카테고리, 다중 프리셋, 기본 프리셋, PackageId+DefName 대상 연결 | [~] |
| REQ-10 | 공유 템플릿 및 백업 | 전역 탭·목록·비용·공통 스탯 템플릿과 generic XML backup | [~] |
| REQ-11 | 비교 및 선택 UI | 비교 Def, ThingCategory 계층 기반 재료 탐색 | [~] |
| REQ-12 | Clone 및 레시피 유틸리티 | owned generated Def 갱신, implied/explicit existing recipe worktable registration | [~] |
| REQ-13 | ApparelAppearance | CompColorable, body render, ingredient color 전달 옵션 | [~] |
| REQ-14 | General UI 확장 | label suffix 및 활성 대상 일괄 프리셋 지정 | [~] |
| REQ-15 | 작업대·레시피별 새 Bill 기본값 | Lilly-Bill-Presets의 우선순위·반복 모드·신규 Bill 추적·선택 UI를 공통 API로 제공 | [x] |
| REQ-16 | 공통 Def 식별 | PackageId|DefName 키 생성, 레거시 defName 검사·마이그레이션 및 미등록 값 보존 | [x] |
| REQ-17 | 공통 Def 선택 로직 | 기본 검색 필드, 선택 상태 필터, 안정 정렬, PackageId 모드 그룹 및 추가 검색 필드 지원 | [x] |
| REQ-18 | 실패 격리 실행 | 작업 경계별 예외 처리, fallback 반환 및 중복 오류 로그 억제 | [x] |
| REQ-19 | 레시피 제품 카테고리 계층 | 제품 ThingCategoryDef 및 상위 카테고리별 레시피 그룹, 미분류 레시피 그룹 제공 | [x] |
| REQ-20 | 수송 적재 선택 알고리즘 | Transferable 최대 선택, 폰 수 제한 선택, 질량 용량 자동 채우기 공통 API | [x] |
| REQ-21 | GraphicData 복제 | GraphicData 하위 mutable 구성의 독립 복제와 렌더링 리소스 캐시 공유 정책 | [x] |
| REQ-22 | 공통 Def 식별 해석 | PackageId 키의 정확한 로드 Def 해석 및 중복 레거시 DefName의 모호성 처리 | [x] |
| REQ-23 | RecipeMakerProperties 복제 | ThingFilter 및 RecipeMakerProperties 내부 변경 가능 컬렉션을 독립 복제하는 API | [x] |
| REQ-24 | ThingCategoryDef 계층 유틸리티 | 조상 확장, 지역화된 경로, 하위 카테고리 판별 및 순환 참조 방지 | [x] |
| REQ-25 | Storyteller 공통 설정 | StorytellerDef 복제·컴포넌트 레이아웃·스칼라 override·런타임 Def 등록 공통 API | [x] |
| REQ-26 | 탭별 독립 적용 | 탭별 포함 상태 저장, 현재 탭 단독 적용 시 기존 적용 탭 보존, 활성 탭 일괄 적용 시 제외 탭 원본 복원 | [~] |
| REQ-27 | 외부 모드 소유 Def 전용 Focused Host | 소비 모드가 소유한 단일/소수 ThingDef만 대상으로 TargetPicker 없이 지정 공통 탭(예: RecipeWorktables)을 열고, 소비 모드 ModSettings에 프로필을 저장하며 PackageId 소유권을 검증 | [ ] |
| REQ-28 | 독립 창용 범용 계층 카테고리 선택 UI | 모드/카테고리/항목 탐색을 임의 창과 탭에서 재사용하고, 창별 접힘 상태·검색 조상 경로·2열 모드를 제공 | [~] |
| REQ-29 | 타이틀 메뉴 버튼 레이아웃 및 확장 API | 버튼 열 확장, 바닐라·등록 버튼 공통 45px 최소 높이 및 0.85배 배율, 라벨 줄바꿈 높이 반영, 바닐라 기본 7px 간격, 아래쪽 확장 및 세로 스크롤 제공 | [~] |
| REQ-30 | 게임 중 메뉴 버튼 등록 및 레이아웃 확장 API | 긴 등록 라벨에 맞춰 메뉴 열 자동 확장, 오른쪽 기준점 유지, 바닐라·등록 버튼 공통 45px 최소 높이 및 0.85배 배율, 7px 간격, 목록 높이 확장과 세로 스크롤 | [~] |
| REQ-31 | Framework 체크박스 위치 설정 | `Widgets.CheckboxLabeled`의 체크박스를 라벨 왼쪽에 배치하는 모드 옵션 제공, 기본값 켜짐, 설정 저장 및 끄면 바닐라 배치 복원 | [~] |\n| REQ-32 | 모드 변경으로 제거된 의류 레이어 Def 참조 방어 | 로드 중 착용 의류의 null ApparelLayerDef 참조 제거, null 레이어 목록 복구, 비정상 ApparelProperties의 안전 정렬 및 Def별 경고 제한 | [~] |

## 3. 초기 구현 산출물

| 작업 ID | 구현 내용 | 상태 |
|---|---|---|
| TASK-01 | Source 프로젝트와 RimWorld 1.7 참조 설정 | [x] |
| TASK-02 | 공통 EquipmentSettingsProfile 및 IExposable 모델 | [~] |
| TASK-03 | 공통 탭 기능 플래그와 호스트 계약 | [~] |
| TASK-04 | 탭 레지스트리와 자체 탭 위치 API | [~] |
| TASK-05 | 공통 Window, 선택기 및 템플릿 UI | [~] |
| TASK-06 | ThingDef Modify 적용기 및 원본 스냅샷 | [~] |
| TASK-07 | Recipe/Storage/Apparel 캐시 동기화 | [~] |
| TASK-08 | StatFactor, ApparelLayer drawOrder 공통 Harmony 처리 | [~] |
| TASK-09 | 한국어/영어 번역, About, README, AI_WORK_GUIDE | [x] |
| TASK-10 | Build.bat 및 GitHub Actions 구성 | [x] |
| TASK-11 | RimWorld 1.7 참조 DLL 기반 Release 빌드 및 artifact 생성 | [x] |
| TASK-12 | 실제 게임 로드·UI·Def 적용 테스트 | [ ] |
| TASK-13 | EDP 및 Lilly-Clothes 통합/마이그레이션 | [ ] |
| TASK-14 | 프리셋 라이브러리·대상 할당 UI | [~] |
| TASK-15 | 전역 템플릿·백업 API 및 UI | [~] |
| TASK-16 | 비교 Def·계층형 재료 선택 | [~] |
| TASK-17 | Clone ThingDef service 및 explicit recipe callback 계약 | [~] |
| TASK-18 | 일괄 RecipeDef 작업대 연결 유틸리티 | [~] |
| TASK-19 | ApparelAppearance 및 label suffix | [~] |
| TASK-20 | 번역, 문서, About, CI DLL 배포 동기화 | [~] |
| TASK-21 | Lilly-Bill-Presets 분석 및 Bill 기본값 프레임워크 이관 | [x] |
| TASK-22 | 공통 DefIdentity API와 기존 프리셋 대상 키 생성 로직 통합 | [x] |
| TASK-23 | DefSelectionUtility 검색·정렬·선택 필터·그룹화 API와 Framework 대상 UI 재사용 | [x] |
| TASK-24 | SafeExecutionUtility 예외 격리 API와 Clone callback 공통 처리 | [x] |
| TASK-25 | RecipeProductCategoryUtility와 계층·미분류 레시피 그룹 빌더 구현 | [x] |
| TASK-26 | TransferableSelectionUtility 선택 및 질량 용량 알고리즘 구현 | [x] |
| TASK-27 | GraphicDataCloneUtility 구현 및 EquipmentDefCloneService 공통 복제 API 사용 | [x] |
| TASK-28 | DefIdentity Resolve / ResolveAll로 패키지 한정 해석과 중복 DefName 안전 처리 | [x] |
| TASK-29 | ThingFilterCloneUtility / RecipeMakerPropertiesCloneUtility 구현 및 Clone service 적용 | [x] |
| TASK-30 | ThingCategoryHierarchyUtility 구현 및 RecipeProductCategoryUtility 계층 순회 통합 | [x] |
| TASK-31 | Storyteller 공통 clone/component/layout/field-override/registration API 구현 | [x] |
| TASK-32 | DefSelectionUtility에 실제 제작대 필터 및 최종 표시 목록 선택/해제 공통 API 추가 | [x] |
| TASK-33 | DefSelectionUtility에 모드·카테고리별 전체/일부/미선택 상태 요약 API 추가 | [x] |
| TASK-34 | RecipeProductCategoryUtility에 생산/수술/기타 유형 분류와 생산물 하위 카테고리 트리 추가 | [x] |
| TASK-35 | 대상 ThingDef 독립형 IExposable 개별 프리셋 파일 저장/불러오기 API 추가 | [x] |
| TASK-36 | 소비 모드 AI를 위한 기능별 SKILL.md, API 색인 및 통합 가이드 작성; 오래된 Bill API 미구현 안내 교정 | [x] |
| TASK-37 | 공통 선택 탭의 목록별 활성/비활성 필터와 모드·카테고리·항목 열 통합 | [x] |
| TASK-38 | EDP 제작 재료 탭의 카테고리 계층 UI를 공통 ModCategoryTreeDrawer API로 분리하고 Framework 공통 탭에서 재사용 | [~] |
| TASK-39 | 외부 모드가 자체 Def를 직접 편집하도록 단일/소수 대상용 EquipmentSettingsFocusedHost API 설계·구현 및 선택적 통합 가이드 추가 | [ ] |
| TASK-41 | 타이틀 메뉴용 MainMenuButtonRegistry, 바닐라 목록 자체를 포함한 화면 높이 제한/세로 스크롤 OptionListing Harmony 통합 및 문서화 | [~] |
| TASK-40 | ModCategoryTreeDrawer에 바닐라 스타일 Reveal/Collapse 접기 상태, 검색 중 조상 경로 임시 확장, 2열 재사용 사용법 추가 및 독립 SKILL 문서 작성 | [x] |
| TASK-42 | InGameMenuButtonRegistry, 게임 중 바닐라 목록 자체를 포함한 아래쪽 확장/화면 높이 제한/세로 스크롤 Harmony 연동 및 문서화 | [~] |

## 4. 설계

- EquipmentSettingsProfile: 호스트가 저장하는 공통 IExposable 데이터.
- EquipmentSettingsFeatures: 사용할 공통 탭을 선언하는 플래그. 플래그에서 제외된 값은 삭제하지 않는다.
- IEquipmentSettingsHost: 제목, ModContentPack, Profile, Features, target provider, custom tabs, apply, settings write를 선언.
- EquipmentSettingsHostBase: Modify용 구현. 원본 Def 캡처/복원 후 공통 적용기를 실행.
- EquipmentSettingsTabRegistry: 공통 탭과 호스트 탭의 표시 순서를 구성.
- EquipmentPresetLibrary: 분류·프리셋·기본값·PackageId+DefName 대상 연결·전역 템플릿.
- EquipmentSettingsBackupManager: 호스트 PackageId별 전체 ModSettings / 프리셋 라이브러리 generic IExposable XML backup.
- PresetStorageUtility: PackageId + collection별 named IExposable XML preset CRUD. 저장·불러오기는 target ThingDef에 의존하지 않으므로 전역·탭 설정에도 사용할 수 있다.
- DefIdentity: PackageId|DefName 안정 키 생성, 레거시 defName 선택값 호환 및 중복 DefName별 키 마이그레이션.
- DefSelectionUtility: Def 기본 검색 필드, 선택 상태 필터, 모드별 안정 정렬 및 PackageId 그룹화. 작업대 선택은 ThingDef.IsWorkTable을 필수로 확인하고 AllRecipes 요구 여부를 별도 지정한다. 표시 목록 일괄 선택/해제는 전체 Def 목록으로 레거시 키를 마이그레이션한 뒤 최종 UI 표시 목록만 변경한다. 모드·카테고리 선택 요약은 None/Partial/All 3상태 및 개수를 제공하며, 실제 상태 인디케이터 렌더링은 호스트 UI 책임이다.
- ModCategoryTreeDrawer: 창별 상태 객체를 입력받아 모드 / 계층 카테고리 / 항목 3열 UI를 렌더링한다. ThingCategoryDef 부모 경로 자동 생성, 부모 선택 시 후손 항목 포함, 검색·활성 상태 필터, 그룹별 선택 수 및 표시 항목만 일괄 선택/해제를 공통 처리한다. 가지가 있는 노드는 바닐라 Reveal/Collapse로 접을 수 있고 검색 중 일치하는 조상 경로는 임시 확장한다. `showModColumn: false`로 카테고리 / 항목 2열을 구성할 수 있으며 선택·접힘 상태는 창별 `ModCategoryTreeState`에 보관한다. 실제 ThingFilter 편집 UI가 아니라 일반 선택 UI다.
- SafeExecutionUtility: 선택적/독립 작업의 예외를 격리하고 fallback 및 중복 로그 정책을 제공한다. 호출자는 반환 bool을 확인해야 하며 필수 작업에는 무조건 적용하지 않는다.
- RecipeProductCategoryUtility: BuildGroups는 기존 생산물 ThingCategoryDef 계층을 유지한다. BuildGroupsByType는 RecipeDef.IsSurgery를 우선 판정하고 products 또는 specialProducts가 있는 레시피를 생산으로 분류하며 그 외 레시피를 기타로 분류한다. 생산 루트 아래에 직접/상위 ThingCategoryDef 계층과 생산물 카테고리 없음 그룹을 중첩한다. 커스텀 RecipeWorker 분류는 classifyRecipe callback으로 재정의한다.
- TransferableSelectionUtility: 정렬된 Transferable 목록에서 폰/비폰 선택 수량을 조정하며, 질량 사용량 콜백을 통해 예약 질량을 제외한 용량까지 비폰 적재량을 증가시킨다.
- EquipmentSettingsApplier: 기존 ThingDef와 Implied RecipeDef 공통 적용.
- EquipmentDefCloneService: 신규 Clone 생성 및 같은 호스트가 소유한 generated ThingDef 갱신.
- EquipmentRecipeUtilities: 기존 implied / explicit RecipeDef의 작업대 사용자 일괄 등록.
- 후속 예정 Bill 기본값 API: 새 Bill에만 RepeatCount / TargetCount / Forever 기본값 적용. recipeUsers 연결과는 별도 기능이며 현재 미구현.
- ApparelAppearance: 별도 기능 플래그 아래 CompColorable / body render / ingredient color 옵션.



### 외부 모드 소유 Def 전용 Focused Host 설계 (REQ-27)

목표는 소비 모드의 자체 Mod Options에서 Lilly Framework 공통 설정 창을 열되, 다른 모드의 장비/의류 전체를 편집하는 프리셋 창과 분리해 **소비 모드가 소유한 단일 또는 소수 ThingDef만** 대상으로 다루는 것이다.

- 호스트는 소비 모드의 ModSettings 안에 EquipmentSettingsProfile을 저장한다. Framework는 소비 모드의 프로필 소유권이나 저장 경로를 가져오지 않는다.
- 호스트의 GetTargets()는 허용한 Def만 반환한다. DefName 단독이 아니라 PackageId + DefName을 확인해 다른 모드의 동명 Def가 대상에 포함되지 않게 한다.
- TargetPicker를 기본적으로 비활성화한다. 대상 선택 UI 없이 GetTargets()에서 반환한 Def 전체를 곧바로 설정 창의 적용 대상으로 사용한다.
- EnabledFeatures는 필요한 탭만 켠다. 제작 작업대 선택만 필요한 경우 EquipmentSettingsFeatures.RecipeWorktables만 사용한다. 추가로 CraftingMaterials / CraftingOptions 등이 필요할 때만 해당 기능을 명시적으로 추가한다.
- RecipeWorktables 적용은 대상 ThingDef.recipeMaker.recipeUsers를 선택한 작업대 Def 목록으로 변경하고, 기존 implied RecipeDef 및 관련 캐시를 동기화한다.
- **작업대 선택과 배치된 작업대의 BillStack 편집은 별개다.** 이 탭은 해당 레시피를 어느 작업대 종류에서 제작할 수 있는지 결정한다. 맵에 설치된 모든 작업대에 Bill을 자동 생성·삭제하거나 재등록하지 않는다. Bill 자동 추가는 별도 요구가 명확할 때만 소비 모드 소유 정책으로 구현한다.
- 전용 작업대가 기본값인 소비 모드는 XML의 recipeUsers에 자기 작업대를 유지한다. Framework 설정 창을 열지 않거나 Framework가 설치되지 않은 환경에서도 기본 제작 기능이 동작해야 한다. 선택적 Framework UI가 추가되더라도 기본 레시피 경로를 대체하지 않는다.
- Focused Host는 기존 EquipmentSettingsHostBase의 Modify 스냅샷/복원, EquipmentSettingsApplier, EquipmentSettingsWindow를 재사용한다. 반복되는 delegate/target 검증 코드를 줄이는 EquipmentSettingsFocusedHost 또는 동등한 공개 진입점을 공통 API로 제공한다.
- 이 기능은 Framework 공통 API 설계만 담당한다. 특정 소비 모드의 DefName, UI 버튼, 선택적 어셈블리 로딩 및 설정 마이그레이션은 소비 모드 통합 범위로 남긴다.

현재 구현된 IEquipmentSettingsHost + EquipmentSettingsHostBase 조합으로도 같은 형태의 호스트를 직접 작성할 수 있다. REQ-27의 추가 산출물은 이를 더 간단하고 일관되게 제공하는 공통 Focused Host API와 그 계약/검증이다. 이 설계 단계에서는 기존 API나 소비 모드 코드를 변경하지 않는다.

### 탭 배치 규칙
- First: 모든 공통 탭 앞.
- Before/After: 공통 탭 ID를 기준으로 삽입.
- Last: 모든 공통 탭 뒤.
- 커스텀 탭은 호스트 고유 ID를 사용한다.
- 숨긴 공통 탭도 앵커 기준 순서에는 포함되므로 다른 탭의 배치는 안정적이다.

## 5. 테스트 계획

| 테스트 ID | 대상 | 절차 | 기대 결과 | 상태 |
|---|---|---|---|---|


| TEST-01 | 컴파일 | GitHub Actions Release 빌드 | Assemblies/Lilly.Framework.dll 생성 및 artifact 업로드 | [x] 2026-12-25 UTC, source commit `a306b1e0e4b8bba0a599fc386d32f506200850c0`, run `51807154678` 성공 (0 warnings / 0 errors) |
| TEST-02 | 탭 제외 | 서로 다른 Features 조합으로 Window 생성 | 제외 기능 탭 미표시, 저장값 유지 | [ ] |
| TEST-03 | 자체 탭 | First/Before/After/Last 등록 | 지정한 공통 탭 상대 위치에 표시 | [ ] |
| TEST-04 | Modify 복원 | 값 A 적용 → 값 B 적용 → 원본과 비교 | 누적 없이 현재 설정만 반영 | [ ] |
| TEST-05 | 누락 Def | 선택 Def 제공 모드 임시 비활성화 | 저장값은 유지하고 유효한 참조만 적용 | [ ] |
| TEST-06 | Recipe | maker 재료/수량/작업량/사용대 수정 | implied recipe와 작업대 목록 동기화 | [ ] |
| TEST-07 | StatFactor | 착용 의류와 주 무기에서 스탯 계산 | Extension 값이 곱셈 계수로 적용 | [ ] |
| TEST-08 | Apparel layer | 같은 LastLayer를 사용하는 의상 정렬 | 프레임워크별 drawOrder가 정렬에 반영 | [ ] |
| TEST-09 | UI | 실제 게임 내 해상도, 긴 검색 결과, 템플릿 | 잘림·예외·선택 초기화 없이 사용 가능 | [ ] |
| TEST-10 | 통합 | EDP Clone 및 Clothes Modify 호스트 | 기존 모드 기능과 설정이 보존/마이그레이션 | [ ] |
| TEST-11 | 프리셋 | 기본 / 활성 / 대상별 할당과 동일 DefName 타 모드 충돌 | 대상별 profile이 올바르게 resolve | [ ] |
| TEST-12 | 백업 | 모든 preset, assignment, templates를 저장 후 복원 | 데이터 전체와 누락 DefName 보존 | [ ] |
| TEST-13 | Clone | 신규 생성 및 동일 ContentPack의 generated Def 갱신 | 외부 Def 충돌은 거부, 기존 clone identity 보존 | [ ] |
| TEST-14 | ApparelAppearance | CompColorable 제거, ingredient color, body hide / restore | 옵션별 적용 및 Modify 복원 | [ ] |
| TEST-15 | Recipe utilities | implied 및 explicit RecipeDef의 Add / Replace 등록 | recipeUsers 및 worktable caches 동기화 | [ ] |
| TEST-16 | Bill defaults | 표준 신규 Bill, Clipboard 복제 Bill, 기존 Bill을 각각 추가·보존하고 recipe/workbench 우선순위 및 TargetCount 폴백 확인 | 새 Bill만 첫 유효 프리셋 적용, 기존·복사 Bill 불변 | [ ] |
| TEST-17 | Def identity | 동일 DefName 다중 모드, canonical/legacy Resolve, ResolveAll 모호성, 레거시 키 마이그레이션, 미등록 키 보존 | 고유 키는 정확히 해석되고 중복 레거시는 모호성을 보존하며, 미등록 값은 유지 | [ ] |
| TEST-18 | Def selection | 기본 검색 필드, 추가 검색, All/Selected/Unselected, 레거시 키 호환, 그룹 순서 확인 | 필터 결과·정렬·PackageId 그룹이 입력과 일치 | [ ] |
| TEST-19 | Safe execution | 성공/실패 Action 및 Func, fallback, 중복 억제, logOnce=false 확인 | 성공 bool·fallback·로그 억제 동작이 명세와 일치 | [ ] |
| TEST-20 | Recipe category groups | 여러 제품 카테고리, 상위 카테고리, 미분류 레시피, 모드 고립 카테고리, 순환 부모 검사 | 레시피가 각 조상 그룹에 중복 없이 연결되고 그룹 계층·미분류가 보존 | [ ] |
| TEST-21 | Transferable selection | 최대 선택 범위, 폰 수 제한 및 목록 순서, 기존 선택 유지, 질량 reserve와 이진 탐색 확인 | 폰/비폰 필터와 수량 변경이 주어진 최대치·용량을 넘지 않음 | [ ] |
| TEST-22 | GraphicData cloning | 공유 첨부 노드, 순환 참조, 하위 mutable 목록 분리, cached Graphic 유지/해석 정책 확인 | 복제 구성은 독립이고 Graphic·Material 렌더 자원은 명시한 정책대로 공유 | [ ] |
| TEST-23 | Def identity resolver | canonical key, 대소문자 차이 PackageId, unique legacy DefName, ambiguous legacy DefName, missing key 확인 | canonical key와 단일 legacy는 단일 Def로 해석되고 중복 legacy는 Resolve=null 및 ResolveAll=전체 matches | [ ] |
| TEST-24 | Bill defaults | BillUtility 신규 생산 Bill, non-production Bill, clipboard Clone, 기존 Bill, recipe-first priority, workbench fallback, TargetCount unsupported fallback | 표준 신규 Bill만 한 번 적용하고 기존·복제 Bill 불변; fallback 순서 준수 | [ ] |
| TEST-25 | RecipeMaker clone | null 필터/목록, 허용 설정 복제, SkillRequirement 개체 분리, 모든 목록 컨테이너 분리, Def 참조 공유 확인 | 원본·복제본 목록 편집이 서로 간섭하지 않고 필터 설정이 보존 | [ ] |
| TEST-26 | ThingCategory hierarchy | GetAncestors includeSelf/stopBefore, ExpandHierarchy 중복 제거·정렬, GetPath root 옵션, 하위 일치, 순환 부모 참조 확인 | 조상 경로가 정확하고 순환 구조에서도 중복·무한 순회 없이 결과 반환 | [ ] |
| TEST-27 | Storyteller shared APIs | Def clone graph/cycles/reference retention, component type scan/create/restore, layout reordering and override index rebasing, scalar parse/Def resolution, register/unregister collision cleanup | Original storyteller remains unchanged; component layout and overrides restore predictably; duplicate DefName registration is rejected | [ ] |
| TEST-28 | Def selection worktables / visible selection | 일반 ThingDef 중 IsWorkTable=false 및 AllRecipes가 있는 항목 제외, 레시피 보유 옵션 on/off, 전체 목록 중 검색·모드·선택 필터를 적용한 표시 목록만 선택/해제, 중복 DefName 레거시 키 마이그레이션 | 비작업대는 제외되고 표시된 Def만 변경되며 숨겨진 동명 Def 선택 상태는 유지 | [ ] |
| TEST-29 | Def group selection summary | 선택 0개, 일부, 전체, 빈 그룹, PackageId 키 및 legacy DefName 입력으로 모드/카테고리 그룹 요약 확인 | None/Partial/All 상태 및 선택 수가 실제 그룹 구성원과 일치하고 입력 컬렉션은 변경되지 않음 | [ ] |
| TEST-30 | Recipe type/category grouping | Pawn recipe users -> Surgery, products -> Production, specialProducts (Butchery/Smelted/StoneBlocks) -> Production, no outputs -> Other, products without ThingCategory -> Production > no-category, custom classifier override | Recipe types are separated and product category hierarchy appears only under Production without dropping special-output recipes | [ ] |
| TEST-31 | Generic preset storage | Save/Load of profile and tab snapshot without target Def, package/collection isolation, duplicate save protection, explicit overwrite, list ordering, rename, delete, missing/invalid files, interrupted temp-save cleanup | Only the requested host collection changes; loaded snapshot restores tab values without a target Def dependency | [ ] |
| TEST-32 | AI usage documentation | 기능별 SKILL.md의 클래스·메서드·책임 경계를 Source와 대조하고 README/AI_WORK_GUIDE 링크 및 Bill API 상태 확인 | 문서 링크와 API 사용 절차가 현재 main 구현과 일치 | [x] 2026-12-26, 문서 및 소스 대조 완료 |
| TEST-34 | Reusable mod/category tree UI | 중첩 ThingCategoryDef와 사용자 정의 ParentKey, 다중 카테고리 항목, 모드 필터, 카테고리 검색 및 부모/자식 선택, All/Enabled/Disabled, 미분류/누락 항목, 표시 목록 전체 선택/해제, 카테고리 없는 2열 표시 | 각 창의 상태가 서로 간섭하지 않고 부모 선택은 모든 후손 항목을 포함하며 선택 변경은 전달받은 집합/콜백에만 반영 | [~] Release CI 성공; 실제 RimWorld UI 검증 대기 |
| TEST-35 | Collapsible category tree UI | 부모·자식 접기/펼치기, 부모 접힘 중 후손 선택 유지, 숨겨진 자식 선택 상태에서 부모 접을 때 활성 필터 부모로 이동, 다른 형제 가지를 자손으로 오인하지 않음, 검색 중 매칭 조상 자동 표시, 검색 해제 후 접힘 상태 복원, 창별 접힘 상태 격리, 접기 후 스크롤 범위 | 접힘은 표시 행만 변경하고 선택 데이터는 보존하며 검색/다중 창 상태가 서로 간섭하지 않음 | [~] Release CI 성공; 실제 RimWorld UI 검증 대기 |
| TEST-36 | Main menu button layout and API | 기본 버튼 열 너비/정렬, 바닐라·등록 버튼 공통 45px 최소 높이 및 0.85배 배율, 라벨 줄바꿈 높이, 동일 7px 간격, 등록 버튼 액션·툴팁·표시/활성 조건·Order·중복 ID 교체·Unregister, 스크롤 및 타 모드 조합 | 기본/등록 버튼의 높이와 간격이 일치하고 버튼 열·공식 링크 열 정렬, 클릭 및 스크롤이 정상 | [~] Release CI 통과; 실제 RimWorld UI 테스트 대기 |
| TEST-37 | CheckboxLabeled layout setting | 첫 실행 기본 켜짐, 모드 옵션에서 즉시 전환, 재시작 후 설정 유지, 꺼짐 시 바닐라 배치, disabled/texture/paintable/placeCheckboxNearText 및 클릭 영역 | [~] Release CI 대기; 게임 내 UI 검증 대기 |
| TEST-38 | In-game menu button dimensions and responsive width | 여러 소비 모드의 짧은/긴 등록 라벨, 자동 열 너비 확장, 화면 너비 상한, 오른쪽 기준점 유지, 모든 등록 버튼 동일한 45px×0.85 높이, 동일 7px 간격, 상향/하향 확장 및 스크롤, 타 모드 옵션 병합 | 등록 버튼 높이와 간격이 문구 길이와 무관하게 일치하고 긴 라벨이 메뉴 영역 안에 표시되며 화면 경계·스크롤·클릭이 정상 | [~] Release CI 대기; 실제 RimWorld UI 검증 대기 |\n| TEST-39 | Removed ApparelLayerDef cross-reference during load | Worn apparel layer list contains a null item, all layers resolve to null, layer list is null, ApparelProperties is missing, Apparel item/ThingDef is null, two or more apparel sort, and no missing reference; confirm warning deduplication and valid custom priority handling | Invalid references are removed or safely bypassed without a comparator exception; valid apparel ordering remains unchanged | [~] Release CI pending; in-game save-load verification pending |
| TEST-33 | Common list navigation and active-state filters | 각 공통 목록에서 All/Enabled/Disabled 전환, 모드 필터, 카테고리 계층(ThingCategoryDef / StatCategoryDef), 항목 체크, 제작 재료 수량, 태그 카테고리 병합, 누락 저장 항목 보존, TargetPicker 필터를 확인 | 목록별 필터 상태가 서로 독립적이고 보기 필터가 프로필 값에 영향을 주지 않으며, 선택·수량 편집 및 누락값 보존이 정상 | [~] GitHub Actions Release 빌드 성공(0 warning / 0 error); 실제 RimWorld UI·세이브 검증 대기 |
### 탭별 독립 적용 검증 (2026-12-27)

- [x] `EquipmentSettingsProfile.DisabledTabIds`: 이전 프로필은 빈 목록으로 처리해 모든 탭 적용 포함.
- [x] 현재 탭 단독 적용: 대상별 이전 적용 기능 마스크와 현재 탭을 결합해 다른 탭의 적용 결과 보존.
- [x] 활성 탭 일괄 적용: 대상별 프로필의 적용 포함 상태를 기준으로 원본 스냅샷에서 재계산하고 제외된 탭은 복원.
- [x] 기존 소비 호스트의 가상 `ApplyTargets` 재정의 경로를 통해 새 기능을 호출.
- [ ] Release CI 및 DLL 갱신 확인.
- [ ] 게임 내 검증: 탭 A 적용 후 탭 B 단독 적용 시 A 유지.
- [ ] 게임 내 검증: 탭 A 적용 포함 해제 후 활성 탭 일괄 적용 시 A만 원본으로 복원되고 B 유지.
- [ ] 게임 내 검증: 프리셋별 서로 다른 적용 포함 상태와 대상 할당.

## 6. 빌드 검증 결과

- GitHub Actions run `51782660304`에서 .NET SDK 10으로 Release 컴파일 성공.
- 최신 범용 카테고리 트리 구현: GitHub Actions run `52114808775` (source commit `89cfe1975c974395c30b7c508f33474baaadba32`) 성공. Release 빌드 `0 Warning(s) / 0 Error(s)`, `Assemblies/Lilly.Framework.dll` artifact 업로드 및 저장소 DLL 갱신 완료. About 버전 `1.1.182` 반영.
- `Assemblies/Lilly.Framework.dll` 생성 확인 후 `Lilly.Framework` artifact 업로드 성공.
- 타이틀 메뉴 버튼 API: source commit `d7401186a0596965fc21f89b4231bdabdcf7309b`, GitHub Actions run `52234864506` 성공. Release 빌드 `0 Warning(s) / 0 Error(s)`, artifact 업로드 완료, DLL 저장소 반영 및 About 버전 `1.1.194` 갱신 완료(build commit `6369a0157f418fe5ea723912e9d561dfac9b5262`).
- 컴파일 참조는 `RimWorldModBase/dll`의 RimWorld 1.7 `Assembly-CSharp.dll`, `UnityStubs.dll`, Harmony 3.0이다.
- 로컬 사용자 설치 경로의 `Build.bat` 실행은 이 작업 환경에서 수행하지 않았다.

## 7. 현재 미검증 사항 및 제한

- Clone 서비스는 기존 generated ThingDef의 소유권 확인 및 갱신을 제공하지만, explicit RecipeDef 생성 / 삭제와 EDP 전용 stale recipe lifecycle은 호스트 callback 정책이다.
- 게임 내 DefDatabase runtime 추가, Graphic/UI 아이콘 초기화, clone recipes의 실제 작업대 표시 여부를 검증하지 않았다.
- Modify 스냅샷은 런타임 메모리 전용이며 세이브 간 영구 백업이 아니다.
- 다른 모드 Def를 변경하는 호스트는 대상 필터와 원본 복원 정책을 엄격히 관리해야 한다.
- Harmony patch order, 대량 타깃 적용 성능, 실제 UI 상태는 게임 내 검증 필요.
- 1차 CI 컴파일 실패는 탭 레지스트리의 IEquipmentSettingsHost namespace using 누락이며 다음 커밋에서 수정한다.
- EDP 및 Lilly-Clothes의 기존 데이터 이관은 별도 작업이다.

## 8. 완료 조건

- [ ] 이번 변경의 GitHub Actions Release 빌드 및 DLL 커밋 확인.
- [ ] RimWorld 1.7 게임 로드.
- [ ] 공통 탭 제외/자체 탭 전후 삽입 테스트.
- [ ] Modify 스냅샷 반복 적용 테스트.
- [ ] Clone 호스트 통합 테스트.
- [ ] README/AI_WORK_GUIDE/CHANGELOG/About 버전 일치.
- [ ] 후속 Bill 기본값 기능을 구현할 때는 새 Bill에만 적용하고 Clipboard 복사·기존 Bill 보호를 테스트.
- [ ] 빌드, 게임 로드, UI 테스트를 실제 결과에 맞춰 구분 보고.


## Storyteller API scope
- Shared: StorytellerDef clone, StorytellerCompProperties discovery/creation, component layout editing, scalar field overrides, and runtime DefDatabase registration.
- Host-only: editor UI, profile storage, custom naming, extra storyteller ticking, incident scheduling, and world/difficulty runtime switching.


## TargetPicker 전체 선택 / 해제 범위

- [x] 상단 전체 선택 / 해제는 검색·모드·카테고리 필터와 무관하게 전체 GetTargets에 적용.
- [x] 그룹 행 및 아이템 타일은 기존처럼 해당 범위에 한정.
- [x] 한글·영문 버튼명과 툴팁으로 전체 범위를 명확히 표시.
- [ ] Release CI 컴파일 및 DLL 갱신 확인.
- [ ] 게임 내 확인: 모드 또는 카테고리 필터를 지정한 상태에서 전체 해제 후 필터를 바꿔도 선택된 대상이 남지 않는지 확인.
- [ ] 게임 내 확인: 전체 선택 후 필터를 바꿔도 모든 호스트 대상이 선택되어 있는지 확인.


## 타이틀 메뉴 버튼 확장 (REQ-29, 2026-12-29)

- `MainMenuButtonRegistry`는 소비 모드가 초기화 시 버튼을 등록하고 필요 시 ID로 해제하는 공개 UI API다. 같은 ID 등록은 항목 교체로 처리한다.
- 등록 버튼은 바닐라 기본 버튼 목록에 병합되며, `order`는 Framework 등록 버튼 사이에서만 적용된다.
- 기본 버튼 열 너비는 230px이고, 오른쪽 공식 링크 열은 열 너비에 맞춰 이동한다. 메뉴 영역은 아래로 확장하고 초과 목록은 공통 스크롤 뷰에서 처리한다.
- 바닐라 `ListableOption.minHeight`는 45px이다. 등록 버튼도 동일한 45px 최소 높이와 라벨 줄바꿈 높이를 사용하고, 양쪽 모두 0.85배를 적용한다. 한 줄 버튼의 실제 높이는 약 38.25px이다.
- 옵션 간격 기본값은 바닐라 `OptionListingUtility`와 같은 7px로 설정해 기본 버튼과 등록 버튼 모두 같은 간격을 사용한다.
- 구현: `Source/UI/MainMenuButtonRegistry.cs`, `Source/Patches/MainMenuButtonPatches.cs`, `Skills/main-menu-buttons/SKILL.md`.
- [ ] Release CI 빌드 및 DLL 갱신 확인. [ ] 실제 RimWorld 게임 내 높이·간격·줄바꿈·스크롤 검증.

## CheckboxLabeled 체크박스 위치 옵션 (REQ-31, 2026-12-29)

- `LillyFrameworkMod`가 Framework 전용 모드 옵션 카테고리와 `ModSettings` 저장을 제공한다.
- `CheckboxBeforeLabel`은 `Widgets.CheckboxLabeled` 호출의 체크박스를 라벨 앞(왼쪽)에 그린다. 기본값과 누락된 설정의 마이그레이션 기본값은 `true`다.
- 옵션을 끄면 원본 `Widgets.CheckboxLabeled` 구현을 그대로 실행한다.
- 활성화된 경로는 vanilla의 disabled, 텍스처, `ToggleInvisibleDraggable`, `paintable`, `placeCheckboxNearText` 동작을 보존한다.
- 구현: `Source/Settings/LillyFrameworkMod.cs`, `Source/Patches/CheckboxLabeledPatch.cs`.
- [ ] Release CI 빌드 및 DLL 갱신 확인. [ ] 실제 RimWorld 모드 옵션·다양한 모드 UI 상호작용 확인.


## Removed ApparelLayerDef reference safety

RimWorld's vanilla worn-apparel comparer directly reads `a.def.apparel.LastLayer.drawOrder`. A mod update, removal, or renamed Def can leave a null entry in `ApparelProperties.layers`, causing a save-load exception during `ResolveAllCrossReferences`. The Framework Prefix removes unresolved null entries before the vanilla comparer runs. If the apparel object or its `ApparelProperties` is malformed beyond repair, it skips the vanilla comparer and uses a null-safe stable sort. The Def is never recreated and no other mod's DefDatabase entries are overwritten.

Required verification: Release build, save-load with a removed ApparelLayerDef reference, empty/null layer collections, and valid custom draw-order overrides. In-game verification remains separate from compilation.


## 게임 중 메뉴 즐겨찾기 공용 API (2027-01-02)

- Framework 소유 API: `Lilly.Framework.UI.FavoriteShortcut`, `FavoriteShortcutRegistry`, `FavoriteShortcutPanelDrawer`.
- 소비 모드는 ID, 번역 키, 액션, 표시/활성 콜백, 순서 및 기본 선택 여부만 등록한다. 패널 UI·즐겨찾기 편집·Framework ModSettings 저장은 공통 Framework 기능으로 유지한다.
- 즐겨찾기가 0개여도 관리 버튼을 열 수 있도록 가시 등록 항목이 있는 동안 패널을 노출한다. `isFavoriteByDefault=false`인 항목도 관리 목록에서 선택할 수 있다.
- 사용자 선택값은 Scribe_Collections의 Value 목록에 저장한다. 중복과 빈 ID는 PostLoadInit에서 정규화하고, 현재 로드되지 않은 소비 모드의 ID는 제거하지 않는다.
- 같은 ID 재등록은 액션·라벨·순서·표시/활성 정책을 갱신한다. 최신 기본값은 갱신하되 저장된 명시적 사용자 선택이 우선한다.
- 동적 InGameMenuButtonRegistry 열 너비와 즐겨찾기 패널 폭을 함께 계산해 부모 메뉴 폭을 예약한다. 여유 너비가 부족하면 패널을 숨겨 메뉴 항목과 링크 열을 덮지 않는다.
- [x] GitHub Actions Release 빌드 및 DLL 갱신 확인: run `53248988813`, source commit `e9f874bf18ed48fa02161fc21d2045f27eb1f2e0`, build commit `078b0484d0b2da2f16052c760c02c69ae82758c1`, About version `1.1.363`. .NET SDK 10 / RimWorld 1.7 references, 0 warnings, 0 errors, `Assemblies/Lilly.Framework.dll` committed.
- [ ] 게임 내 검증: 기본값 true / false, 전체 false에서 첫 항목 선택, 체크 해제/복원, 재시작 후 저장.
- [ ] 게임 내 검증: 같은 ID 재등록 및 기본값 변경, 미로드 소비 모드 ID 보존, Unregister 후 재등록.
- [ ] 게임 내 검증: 긴 메뉴 버튼에 따른 옵션 열 확장과 패널 폭 동기화, 협소 화면, vanilla Save/Options/종료 및 링크 클릭.
- [ ] 게임 내 검증: 제목 비표시 + 관리 버튼 표시, 관리 버튼 비표시 처리, 콜백 예외 격리 및 로그 중복 억제.
