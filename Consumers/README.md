# 소비 모드 API 사용 현황

이 디렉터리는 **Lilly Framework의 공개 API를 실제로 사용하는 다른 모드와 사용 지점**을 기록하는 중앙 등록부입니다. 목적은 Framework 업데이트 전에 영향받는 소비 모드를 찾아 API 호환성 파손을 예방하는 것입니다.

## 현재 확인된 소비 모드

아래 표에는 API 사용이 확인된 활성 소비자와 현재 통합을 진행 중인 소비자를 함께 표시합니다. 활성 소비자는 GitHub main 브랜치의 프로젝트 참조, About 의존성 선언 및 C# 호출부를 확인했습니다. 통합 중인 항목은 해당 소비자 저장소의 진행 중인 PR과 API 호출 경로를 기준으로 기록합니다.

| 모드 | PackageId | 실제 사용 API |
|---|---|---|
| [Lilly-Clothes](https://github.com/RimWorldLilly/Lilly-Clothes) | `Lilly.Clothes` | EquipmentSettingsPresetHostBase, EquipmentSettingsWindow, EquipmentPresetLibrary 및 프로필·템플릿 모델, EquipmentSettingsApplier, EquipmentApparelLayerUtility |
| [Lilly-Random-Apparel](https://github.com/RimWorldLilly/Lilly-Random-Apparel) | `Lilly.RandomApparel` | EquipmentSettingsPresetHostBase, 창 생명주기·작업대·TargetPicker 확장 인터페이스, 사용자 정의 탭, EquipmentPresetLibrary 및 스탯·작업대 모델 |
| [Lilly Mod Manager](https://github.com/RimWorldLilly/Lilly-Mod-Manager) | `Lilly.ModManager` | MainMenuButtonRegistry |
| [Lilly Pawn Editor](https://github.com/RimWorldLilly/Pawn-Editor-Forked) | `Lilly.PawnEditor` | MainMenuButtonRegistry (in progress) |
| [Colony Manager Redux](https://github.com/RimWorldLilly/colony-manager-redux) | `Lilly.ColonyManagerRedux` | ModCategoryTreeDrawer, ModCategoryTreeFactory, ModCategoryTreeState, DefIdentity, DefSelectionUtility |
| [Lilly Mod Options Organizer](https://github.com/RimWorldLilly/Lilly-Mod-Options-Organizer) | `Lilly.ModOptionsOrganizer` | FrameworkLabelEditorWindow, FrameworkLabelWidgets |

표의 활성 소비자들은 프로젝트에서 `Lilly.Framework.dll`을 참조하고 `About/About.xml`에서 `Lilly.Framework`를 필수 의존성으로 선언합니다. Lilly Mod Manager는 main에 병합된 상태로 타이틀 메뉴 버튼 등록 API를 사용합니다. Lilly Pawn Editor는 별도 타이틀 메뉴 렌더러를 제거하고 동일한 등록 API의 활성 소비 모드로 통합했습니다. 두 모드의 버튼은 같은 기본 옵션 목록에서 정렬됩니다. 세부 API 멤버와 호출 소스 경로는 각각의 JSON 파일을 확인합니다. Colony Manager Redux는 생산 예약 리소스와 개별 작업 재료 예약 선택창에서 Framework의 모드 / 계층 카테고리 / 항목 탐색기를 사용합니다. 커스텀 _Overhead / _EyeCover 전역 렌더링 규칙은 Framework 자체 렌더 패치이므로 소비 모드가 Harmony 패치를 중복 구현할 필요가 없으며, 직접 분류 코드를 공개 유틸리티로 호출할 때 API 사용 목록에 등록합니다. Lilly Mod Options Organizer는 카테고리 E 편집창에서 FrameworkLabelEditorWindow를 호출하고 카테고리 라벨 표시에 FrameworkLabelWidgets.DrawLabel을 사용합니다.

이 점검에서는 `Lilly-Bill-Presets`, `Lilly-Equipment-Def-Preset-Creator`, `Lilly-Custom-Storyteller`, `Lilly-Multi-Storyteller`, `Lilly-Apparel-Layer-Manager`, 수송·포장 관련 저장소 등도 확인했습니다. 현재 확인한 프로젝트 파일과 소스에서는 직접 Framework API 참조를 확인하지 못해 등록하지 않았습니다. 이후 Framework 참조가 추가되면 즉시 별도 JSON을 등록해야 합니다.

기록 파일의 빌드·런타임 검증 상태는 각 소비 모드의 최근 실제 검증 결과를 따릅니다. 빌드나 런타임을 확인하지 않은 경우 각각 `not-run`으로 둡니다.

## 파일 규칙

- 모드마다 JSON 파일 하나를 만듭니다: `Consumers/<모드명>.json`.
- 파일명은 GitHub 저장소의 모드명으로 구분하기 쉽게 작성합니다. 정확한 식별자는 파일 안의 `packageId`를 사용합니다.
- 새 파일을 만들 때는 [`_TEMPLATE.json`](_TEMPLATE.json)을 복사하고 필요 값을 모두 실제 값으로 교체합니다.
- 등록 양식은 [`consumer.schema.json`](consumer.schema.json)을 기준으로 합니다.
- 이 디렉터리가 Framework 호환성 확인을 위한 기준 등록부입니다. 같은 내용을 소비 모드 저장소에 별도 복제해 중복 관리하지 않습니다.

## 기록할 내용

각 파일에는 모드 이름, PackageId, 저장소 URL, 통합 상태, 마지막으로 확인한 Framework 버전, 실제 사용 API, 실제 호출 멤버, 소비 모드 소스 내 호출 파일, 사용 목적, 빌드·런타임 검증 상태를 기록합니다.

`apis`에는 실제 소비 모드 코드가 호출하거나 구현하는 API만 추가합니다. README 예제나 검토 단계에서만 언급한 API는 등록하지 않습니다. API 멤버를 특정할 수 있으면 메서드·속성·인터페이스 멤버를 정확히 기록합니다. API 타입만 직접 참조하는 경우 `members`는 빈 배열로 둘 수 있습니다.

## 상태 및 검증 값

- `in-progress`: 소비 모드 소스에 Framework API 통합이 진행 중입니다. 미완료 상태도 영향 분석에서 제외하지 않습니다.
- `active`: 해당 모드가 Framework API를 실제로 사용 중입니다.
- `retired`: 해당 모드가 더 이상 Framework API를 사용하지 않습니다. 이전 내역 추적을 위해 파일은 보존합니다.
- `verification.build`: `passed`, `failed`, `not-run` 중 하나입니다.
- `verification.runtime`: RimWorld 게임 내 검증 결과이며 `passed`, `failed`, `not-run` 중 하나입니다. 빌드 결과와 혼동하지 않습니다.

`lastVerifiedVersion`과 `lastChecked`는 실제 확인한 값만 기록합니다. 확인하지 않은 버전이나 날짜를 추정해 넣지 않습니다.

## API 변경 전 필수 절차

1. Framework 공개 API의 시그니처, 상속 계약, 호출 의미, 기본값 또는 부작용을 변경하기 전에 모든 JSON에서 변경 대상 심볼과 멤버를 검색합니다.
2. 일치하는 각 소비 모드 저장소를 열고 등록 파일의 `callSiteFiles` 및 실제 C# 호출부를 확인합니다. 등록 내용이 오래되었으면 실제 코드 기준으로 먼저 갱신합니다.
3. 변경을 추가·호환·행동 변경·소스/바이너리 호환성 파괴로 분류합니다. 단순히 컴파일되는지뿐 아니라 기존 동작 결과와 저장 데이터도 확인합니다.
4. 활성 소비 모드의 사용 API는 기존 시그니처와 동작을 유지하거나 호환 래퍼를 제공합니다. 불가피한 제거는 소비 모드 이전 및 검증 계획을 먼저 확정하고 CHANGELOG에 마이그레이션 절차를 남깁니다.
5. 등록부에 기록이 없다는 이유만으로 외부 사용자가 없다고 결론 내리지 않습니다. 등록 누락 가능성이 있으면 GitHub 소스 검색으로 추가 참조를 확인합니다.

이 등록부는 수동으로 유지되는 영향 추적 자료이며, 실제 코드 참조를 자동 수집하는 도구는 아닙니다. 따라서 소비 모드 통합과 API 사용 변경 작업에서는 등록 파일을 같은 작업 단위로 함께 갱신해야 합니다.
