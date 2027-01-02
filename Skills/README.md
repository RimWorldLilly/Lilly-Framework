# Lilly Framework API Skills

이 디렉터리는 RimWorld 1.7 소비 모드의 AI 개발자가 Lilly Framework 공통 API를 빠르게 찾아 통합할 수 있도록 작성한 기능별 사용 설명서입니다.

## 먼저 읽을 문서

1. [소비 모드 통합 가이드](INTEGRATION_GUIDE.md): 저장소 확인, 참조·의존성 설정, 통합 순서와 검증 기준.
2. [소비 모드 API 사용 현황](../Consumers/README.md): 모드별 실제 API 사용 등록과 Framework 업데이트 영향 확인 기준.
3. 아래 기능별 SKILL.md: 필요한 기능만 골라 읽습니다.
4. 실제 구현 파일: 문서와 현재 소스가 다르면 현재 main의 소스 코드를 기준으로 판단하고 문서를 함께 수정합니다.

## 기능별 문서

| 필요한 작업 | 스킬 문서 | 주요 API |
|---|---|---|
| Def 저장 키, 모드별 검색·선택기, 전체/일부 선택 표시 | [Def identity and selection](def-identity-selection/SKILL.md) | DefIdentity, DefSelectionUtility |
| 레시피를 생산·수술·기타로 나누고 제품 카테고리 트리 표시 | [Recipe classification](recipe-classification/SKILL.md) | RecipeProductCategoryUtility, ThingCategoryHierarchyUtility |
| GraphicData/ThingFilter/RecipeMakerProperties 복제, 예외 격리 | [Clone and safe execution](clone-and-safe-execution/SKILL.md) | GraphicDataCloneUtility, ThingFilterCloneUtility, RecipeMakerPropertiesCloneUtility, SafeExecutionUtility |
| 수송 적재 Transferable 일괄 선택·폰 수 제한·질량 자동 채우기 | [Transferable selection](transferable-selection/SKILL.md) | TransferableSelectionUtility |
| 새 생산 Bill의 반복 모드 기본값 | [Bill defaults](bill-defaults/SKILL.md) | IBillDefaultsProvider, BillDefaultRule, BillDefaultsService |
| StorytellerDef 복제, 컴포넌트 레이아웃·스칼라 필드 편집, 런타임 등록 | [Storyteller customization](storyteller-customization/SKILL.md) | Lilly.Framework.Storytellers |
| 임의의 독립 창·탭에서 Def/Recipe/Stat을 계층 탐색·선택하는 UI | [Category tree picker](category-tree-picker/SKILL.md) | ModCategoryTreeDrawer, ModCategoryTreeState, ModCategoryTreeNode, ModCategoryTreeItem<T> |
| 타이틀 메뉴에 소비 모드 버튼 등록 및 크기/스크롤 레이아웃 사용 | [Main-menu buttons](main-menu-buttons/SKILL.md) | MainMenuButton, MainMenuButtonRegistry |
| 게임 중 메뉴에 소비 모드 버튼 등록 및 메뉴 확장/스크롤 사용 | [In-game menu buttons](in-game-menu-buttons/SKILL.md) | InGameMenuButton, InGameMenuButtonRegistry |
| 게임 중 메뉴 왼쪽 패널에 즐겨찾기 바로가기 등록 (사용자 편집·저장 포함) | [Favorite shortcuts](favorite-shortcuts/SKILL.md) | FavoriteShortcut, FavoriteShortcutRegistry |
| 바닐라 설정의 모드 옵션 버튼 아래 소비 모드 진입 항목 등록 | [Mod Options menu entries](mod-options-menu-entries/SKILL.md) | ModOptionsMenuEntry, ModOptionsMenuEntryRegistry |
| 태그 정의·대상별 연결·관리/선택 UI·색상 칩·AND/OR 필터 | [Tag management](tag-management/SKILL.md) | FrameworkTagLibrary, FrameworkTagAssignments, FrameworkTagFolderAssignments, FrameworkTagManagementUtility, FrameworkTagGrouping, FrameworkTagStatistics, FrameworkTagManagerWindow, FrameworkTagSelectionWindow, FrameworkTagFolderManagerWindow, FrameworkTagFolderSelectionWindow, FrameworkTagWidgets, FrameworkTagFilter |
| 소비 모드 자체 카테고리·그룹·태그의 이름/배경색 편집 | [Label editing](label-editing/SKILL.md) | FrameworkLabelEditorWindow, FrameworkColorPickerWindow, FrameworkLabelWidgets, FrameworkLabelColorUtility |
| 커스텀 *_Overhead / *_EyeCover 레이어의 머리 렌더 노드 연결 | [Head-attached apparel layers](head-attached-apparel-layers/SKILL.md) | EquipmentApparelLayerUtility.IsHeadAttachedLayer(ApparelLayerDef) |
| 공통 장비/의류 설정 창, 목록별 전체/활성/비활성 필터, Modify/Clone 호스트 | [Equipment settings host](equipment-settings-host/SKILL.md) | IEquipmentSettingsHost, EquipmentDefCloneService |
| 대상 Def가 없는 탭·전역 프리셋 저장, 전체 설정 백업, 대상별 프리셋 | [Preset storage](preset-storage/SKILL.md) | PresetStorageUtility, EquipmentSettingsBackupManager, EquipmentPresetLibrary |

## 공통 통합 규칙

- 지원 버전은 RimWorld 1.7입니다. 다른 버전용 API라고 추정해 사용하지 않습니다.
- 소비 모드가 UI, 사용자 데이터, 적용 시점, 대상 Def 범위를 소유합니다. Framework가 담당하는 공통 알고리즘만 재사용합니다.
- 대상 Def가 없는 설정 상태도 유효합니다. 프리셋 편집, 탭별 선택값, 전역 옵션을 무조건 현재 ThingDef에 종속시키지 않습니다.
- 모드 사이에 공유되는 Def 키는 DefName만 사용하지 말고 PackageId|DefName을 사용합니다.
- API 이름이나 시그니처가 불분명하면 문서만으로 추정하지 말고 해당 Source 파일을 확인합니다.
- 빌드 성공은 게임 내 동작 검증을 의미하지 않습니다. 컴파일, 게임 로드, UI 상호작용, 세이브 호환 검증을 구분해 기록합니다.
- Framework API를 실제 소비 모드 코드에서 사용하기 시작하면 [소비 모드 API 사용 현황](../Consumers/README.md)에 해당 모드의 실제 API 참조를 등록하고, API 사용 변경 시 등록 내용도 갱신합니다.

문서 점검 기준 소스: Lilly-Framework main. 빌드 및 게임 내 검증 상태는 plan.md를 확인합니다.
