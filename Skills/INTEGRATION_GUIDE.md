# 소비 모드 통합 가이드

이 문서는 다른 AI가 소비 모드 저장소에서 Lilly Framework API를 통합할 때 따를 작업 절차입니다. Framework 내부 API를 추가·변경하는 작업이 아니라 이미 공개된 API를 소비 모드에서 사용하는 작업을 대상으로 합니다.

## 1. 작업 시작 전

1. 소비 모드의 현재 브랜치와 작업 트리 상태를 확인합니다.
2. 소비 모드의 README, AI 작업 지침, 프로젝트 파일, Build.bat, About.xml, 기존 설정 모델과 적용 경로를 읽습니다.
3. RimWorld 1.7 전용인지 확인합니다.
4. [기능별 스킬 색인](README.md)에서 요청과 일치하는 문서를 읽습니다.
5. 문서에서 호출할 것으로 예상되는 API의 실제 소스 파일과 공개 시그니처를 확인합니다.

작업 요청에 특정 소비 모드가 명시되어 있으면 해당 저장소를 수정합니다. Lilly Framework 저장소는 API가 실제로 없거나 결함이 있고 사용자가 Framework 수정도 허용한 경우에만 변경합니다.

## 2. 참조 및 의존성

- 소비 모드 프로젝트에서 배포할 Lilly.Framework.dll을 참조합니다.
- About.xml에 PackageId **Lilly.Framework**의 필수 모드 의존성을 선언합니다. DLL을 복사하는 것만으로 게임 로드 순서와 모드 의존성이 선언되지는 않습니다.
- 프레임워크가 요구하는 Harmony 3.0 의존성과 소비 모드의 기존 참조 설정을 함께 확인합니다.
- 프로젝트 참조 경로는 소비 모드의 기존 Build.bat/csproj 패턴을 따릅니다. 사용자별 드라이브 경로를 하드코딩하지 않습니다.
- 배포 DLL이 현재 Framework 소스보다 오래되었을 수 있으므로 API 사용 전에 DLL 버전과 Framework main의 구현 시점을 확인합니다.

## 3. 필요한 API만 선택

| 작업 | 우선 검토할 API |
|---|---|
| 여러 모드 Def를 저장·복원 | DefIdentity |
| 모드/카테고리별 Def 목록 검색·선택 | DefSelectionUtility |
| 레시피 선택기 분류 | RecipeProductCategoryUtility |
| ThingCategory 계층 탐색 | ThingCategoryHierarchyUtility |
| 독립 복제할 설정 그래프 | GraphicDataCloneUtility / ThingFilterCloneUtility / RecipeMakerPropertiesCloneUtility |
| 선택적 콜백 예외 격리 | SafeExecutionUtility |
| 운송·수송 적재 선택 | TransferableSelectionUtility |
| 새 생산 Bill 반복 기본값 | BillDefaultsService |
| Storyteller 편집·등록 | Lilly.Framework.Storytellers |\n| 바닐라 설정의 Mod Options 버튼 아래 추가 항목 | ModOptionsMenuEntryRegistry |
| 장비·의류 공통 편집 UI | EquipmentSettingsHostBase 또는 EquipmentSettingsPresetHostBase |
| 커스텀 *_Overhead / *_EyeCover 머리 부착 레이어 | EquipmentApparelLayerUtility.IsHeadAttachedLayer(ApparelLayerDef) |
| 개별 프리셋 파일 저장 | PresetStorageUtility |
| 호스트 설정 전체 백업 | EquipmentSettingsBackupManager |

같은 문제를 이미 해결하는 Framework API가 있으면 소비 모드에 두 번째 구현을 만들지 않습니다. 반대로 API가 소유하지 않는 UI나 게임별 적용 정책을 Framework가 제공한다고 가정하지 않습니다.

## 4. 소비 모드가 계속 소유해야 하는 것

- ModSettings와 세이브 데이터의 최상위 소유권, 버전 마이그레이션, 설정 저장 호출.
- UI 창, 버튼, 검색 입력, 정렬 기준, 선택 상태, 필터와 사용자 피드백.
- 어떤 Def를 대상으로 할지 정하는 엄격한 대상 필터.
- 언제 적용·복원할지, 언제 캐시를 갱신할지 결정하는 도메인 정책.
- 개별 모드의 생성 Def 이름, stale clone/recipe 정리 및 외부 모드 호환성.
- Bill 프리셋 목록, 규칙 저장·정렬·대상 매칭 UI.
- Storyteller 프로필, 편집 UI, Def 이름 정책, 추가 StorytellerTick이나 Incident 스케줄링.

공통 알고리즘을 호출하는 것과 기능의 전체 수명주기를 Framework에 넘기는 것은 다릅니다.

## 5. 대상 Def 없이 존재하는 설정 상태

프리셋 편집, 탭 템플릿, 전역 선택값은 ThingDef 선택 전에도 편집할 수 있어야 합니다.

- 저장 모델은 대상 객체 자체보다 설정 값의 스냅샷을 저장합니다.
- EquipmentSettingsProfile 탭 프리셋은 CreateTabSnapshot(tabId)로 분리하고 CopyTabFrom(source, tabId)로 현재 프로필에 반영할 수 있습니다.
- 임의의 IExposable 객체는 PresetStorageUtility에 저장할 수 있습니다.
- 적용 단계에서만 실제 대상 Def와 설정 프로필을 연결합니다.

대상 Def가 아직 없다는 이유만으로 프리셋 UI나 저장 API를 비활성화하지 않습니다.

## 6. 안전한 통합 순서

1. 기존 모델을 유지할지 새 모델을 만들지 결정합니다. 기존 저장 데이터를 삭제하거나 필드 이름을 바꾸지 않습니다.
2. Framework API로 대체할 부분을 최소 단위로 지정합니다.
3. 저장된 Def 식별자는 가능한 한 PackageId|DefName으로 마이그레이션하고, 누락된 모드 Def의 저장값은 보존합니다.
4. 데이터 변환과 실제 Def 변경을 분리합니다.
5. 예외 격리는 선택적·독립적인 작업 경계에서만 사용합니다. 필수 변경을 실패한 뒤 성공처럼 진행하지 않습니다.
6. 적용 대상 축소, 중복 등록, 모드 비활성화, 기존 세이브 로드 경로를 확인합니다.
7. Build.bat 또는 CI로 컴파일을 검증합니다.
8. 게임 로드, UI 상호작용, 실제 Def 적용, 재시작 후 데이터 보존은 별도로 검증합니다.

## 7. 결과 보고

완료 보고에는 최소한 다음을 구분해서 기록합니다.

- 변경한 소비 모드 저장소 및 커밋.
- 사용한 Framework API와 실제 통합 지점.
- 저장 데이터 마이그레이션 여부.
- 빌드 결과와 경고/오류 수.
- 실제 RimWorld 1.7 게임 로드 여부.
- UI 및 세이브/로드 테스트 여부.
- Framework API를 소비 모드에서 실제 사용한 것과 문서상 예시로만 검토한 것을 구별합니다.

## 8. 소스 경로

- Framework 공개 API: Source/Core, Source/Application, Source/Integration, Source/Settings, Source/Bills, Source/Storytellers, Source/Transport.
- 공통 장비 설정 UI: Source/UI.
- 전체 API 설명: [Skills 색인](README.md), [AI 작업 가이드](../AI_WORK_GUIDE.md), [한국어 README](../README.ko.md), [English README](../README.en.md).

## 9. 소비 모드 API 사용 등록 및 변경 영향 추적

Framework API를 실제 코드에 통합하기 시작하면 Framework 저장소의 `Consumers/`에 소비 모드별 파일을 등록합니다.

- 파일 경로: `Consumers/<모드명>.json`. 한 모드당 파일 하나를 사용합니다.
- 등록 양식: [Consumers/_TEMPLATE.json](../Consumers/_TEMPLATE.json). 필드와 상태 기준은 [Consumers/README.md](../Consumers/README.md)를 따릅니다.
- 필수 기록: 모드 표시명, 정확한 PackageId, GitHub 저장소 URL, 통합 상태, 마지막으로 검증한 Framework 버전, 실제 참조하는 정규화 API 심볼과 멤버, 소비 모드 소스 내 호출 파일 경로, 실제 사용 목적, 빌드 및 런타임 검증 상태.
- API를 실제 사용하지 않고 문서만 읽거나 예제만 검토한 경우에는 등록하지 않습니다. 구현 중 API 참조를 추가했다면 우선 `in-progress`로 등록하고 통합 완료 시 `active`로 변경합니다.
- 소비 모드의 Framework API 사용을 바꾸는 작업은 소비 모드 코드와 등록 JSON을 같은 변경에서 함께 갱신합니다. Framework API를 더 이상 사용하지 않으면 `retired`로 보존합니다.
- Framework 자체의 공개 API를 변경하기 전에는 이 등록부에서 영향을 받는 소비 모드를 찾고, 각 저장소의 실제 호출부를 확인합니다. 등록 내역과 코드가 다르면 실제 코드를 기준으로 등록부를 바로잡습니다.
- 활성 소비 모드가 사용하는 공개 API의 호환성을 깨뜨리지 않는 것이 기본 원칙입니다. 기존 API 유지 또는 호환 래퍼를 우선하며, 제거가 불가피하면 소비 모드 이전과 검증 계획을 먼저 세우고 CHANGELOG에 마이그레이션 내용을 기록합니다.
- 등록부가 비어 있거나 해당 API가 등록되지 않았다는 이유만으로 소비자가 없다고 단정하지 않습니다. 필요하면 GitHub에서 전체 소비 모드 소스 참조를 추가 검색합니다.
