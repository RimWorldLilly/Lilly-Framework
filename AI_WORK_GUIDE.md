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
- 목적: 장비·의류 공통 설정 모델, 편집 UI, Def 적용 및 선택적 호스트 탭 확장 제공
- 상태: 초기 구현. RimWorld 실제 실행 및 사용자 모드 통합 미검증.

작업 시작 시 루트 README.md 전체, 이 파일, [RimWorldModBase 공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)을 읽는다. C# 재사용·포팅, 신규 모드, 빌드, UI, 문서 및 릴리스 작업에는 Base가 안내하는 관련 SKILL.md도 읽는다.

## 2. 실제 소스 구조

| 경로 | 역할 |
|---|---|
| Source/Settings/EquipmentSettingsModels.cs | IExposable 공통 설정 모델 및 탭 단위 설정 스냅샷 |
| Source/Core/EquipmentSettingsFeatures.cs | 공통 기능 플래그 및 공통 탭 ID |
| Source/Integration/EquipmentSettingsHost.cs | 호스트 계약과 기본 Modify 통합 |
| Source/UI/EquipmentSettingsTabRegistry.cs | 공통 탭 구성 및 호스트 탭 위치 해석 |
| Source/UI/EquipmentSettingsWindow.cs | 적용 대상 선택, 탭 렌더링, 공통 템플릿 조작, 적용 UI |
| Source/UI/EquipmentSettingsCommonTabDrawer.cs | 공통 설정 탭 UI |
| Source/Application/EquipmentSettingsApplier.cs | 기존 ThingDef에 공통 설정 적용, implied RecipeDef 및 캐시 갱신 |
| Source/Application/EquipmentDefSnapshotManager.cs | Modify 방식의 원본 Def 런타임 스냅샷/복원 |
| Source/Application/EquipmentApparelLayerManager.cs | 커스텀 ApparelLayerDef 생성·갱신 |
| Source/Defs/EquipmentStatFactorsExtension.cs | 장비 StatFactor DefModExtension |
| Source/Defs/EquipmentApparelLayerDrawOrderExtension.cs | ThingDef별 ApparelLayer drawOrder 오버라이드 |
| Source/Patches/StatWorker_EquipmentFactorsPatch.cs | 착용 의류 및 주 무기 StatFactor 계산 |
| Source/Patches/PawnApparelTrackerSortLayerOrderPatch.cs | 착용 의류의 ThingDef별 레이어 정렬 |
| Source/Initialization/FrameworkBootstrap.cs | Framework Harmony 패치 등록 |
| Languages/ | 영어 및 한국어 UI 문자열 |
| About/About.xml | PackageId, 모드 메타데이터 및 의존성 |

## 3. 호스트 통합 정책

- 호스트는 EquipmentSettingsProfile을 자체 ModSettings 또는 프리셋 안에 보관한다.
- 호스트는 IEquipmentSettingsHost를 구현하고 EquipmentSettingsWindow를 연다.
- 기본 EquipmentSettingsHostBase는 Modify 전용 편의 구현이다. 대상 ThingDef의 원본을 런타임에 한 번 캡처하고 적용할 때마다 원본 복원 후 공통 설정을 적용한다.
- Clone 호스트는 ApplyTargets를 재정의한다. 원본 복제, DefDatabase 등록, 소유권/충돌 정책, shortHash, GraphicData 캐시, explicit RecipeDef 생성·갱신과 오래된 복제 Def 처리는 호스트가 소유한다.
- 공통 적용기는 현재 기존 ThingDef와 Implied RecipeDef 동기화를 담당한다. 일반적인 explicit RecipeDef 복제 엔진으로 표현하지 않는다.
- 대상 필터는 호스트가 엄격히 지정한다. 프레임워크가 자동으로 모든 모드 Def를 수정하지 않는다.
- 기본 Modify 호스트는 이전 적용 집합에서 선택 해제된 Def를 원본 스냅샷으로 복원하고, 현재 선택된 대상에만 활성화된 기능을 적용한다.
- EquipmentSettingsFeatures에 없는 공통 기능은 편집기에서 제외되고 해당 설정도 Def에 적용하지 않는다. 프로필 값은 지우지 않으므로 기능을 다시 활성화하면 복원된다.
- TargetPicker를 켜면 UI에서 선택한 대상만 ApplyTargets로 전달한다. 끄면 호스트가 반환한 대상 전체를 사용한다.

## 4. 탭 확장 규약

EquipmentSettingsTab은 고유 ID, label, DrawContent, placement, anchorTabId, order, IsVisible을 가진다.

- First, Last: 공통 탭 전체 앞/뒤.
- Before, After: Common EquipmentSettingsTabIds의 ID를 앵커로 지정.
- 같은 앵커 위치는 Order 및 등록 순서로 정렬한다.
- 커스텀 탭 ID는 common tab ID와 겹치면 무시된다. Lilly.<PackageId>.<Feature> 형태를 권장한다.
- 앵커 공통 탭을 기능 플래그로 숨겨도 원래 공통 순서 인덱스를 기준으로 배치한다.
- 탭 콘텐츠 Draw 함수는 현재 UI 호출 중 RimWorld GUI API만 사용한다. 다른 창·스크롤 상태는 호스트가 관리한다.
- 스크롤 위치는 현재 창 내부에서 탭 ID별로 유지한다.

## 5. Def 적용 규약

- 모든 Def 참조는 DefName으로 저장하고, 적용 시 GetNamedSilentFail로 재해결한다.
- 누락 Def 참조는 저장 목록에서 임의로 제거하지 않는다.
- Replace에서 모든 선택이 누락된 경우 원본 목록을 유지한다. 의도적으로 빈 목록으로 비우려면 설정 목록 자체가 비어 있어야 한다.
- EquipmentStatMode는 KeepOriginal / SetValue / RemoveOriginal.
- EquipmentListMode는 KeepOriginal / Add / Replace / Remove.
- EquipmentRecipeUserMode는 KeepOriginal / Add / Replace / None.
- ClearOriginalStats는 관련 StatDef가 누락되지 않았을 때만 Base/Offset을 전체 초기화한다. Factor는 Framework Extension을 통해 별도로 관리한다.
- Apparel 설정은 ThingDef.IsApparel인 대상에만 적용한다.
- Implied recipes는 Make_<defName>과 Bulk 변형을 찾아 재료, 결과 수량, 작업량, 작업대 및 ingredient color flag를 동기화한다.
- explicit RecipeDef나 recipeMaker == null 작업 흐름은 호스트에서 처리한다.
- Shared cache refresh는 ThingCategory child cache, StorageSettings, ApparelProperties, PawnApparelGenerator 및 WorkTable allRecipes cache를 갱신한다.

## 6. 저장 데이터 및 스냅샷

- 프로필은 Scribe로 호스트 모드가 저장한다. 프레임워크는 호스트 ModSettings를 자동 소유하지 않는다.
- EquipmentSettingsProfile과 하위 모델은 IExposable이다.
- Def 참조 문자열과 비활성 탭 데이터는 저장 후 보존한다.
- Modify SnapshotManager는 process/runtime memory only이다. 세이브 로드 또는 게임 재시작 뒤 원본 복원 보장으로 설명하지 않는다.
- Snapshot 복원은 현재 프레임워크가 관리하는 확장(StatFactor, LayerDrawOrder)을 복사한다. 다른 모드 고유 extension 객체의 깊은 복제를 보장하지 않는다.
- 호스트가 EquipmentSettingsHostBase를 사용할 때 대상 범위와 원본 스냅샷 수명/초기화 타이밍을 확인한다.

## 7. 알려진 제한 및 검증 요구

- 초기 구현은 Clone ThingDef generator를 포함하지 않는다.
- EDP 및 Lilly-Clothes로의 실제 이전, 기존 설정 마이그레이션은 진행하지 않았다.
- 로컬 Windows RimWorld 설치 빌드, GitHub Actions 컴파일, 게임 로드, UI 테스트 결과는 작업 완료 시 별도로 기록한다.
- 현재 Harmony patch order는 다른 모드의 StatWorker patch와 상호작용할 수 있다.
- 대량 타깃 처리에서 DefDatabase 전체 카테고리 및 작업대 캐시를 갱신하므로 성능 검증이 필요하다.
- explicit RecipeDef가 없는 의류 및 recipeMaker 없이 자체 레시피가 연결되는 모드는 호스트 전용 적용기를 작성해야 한다.
- selector lists는 DefDatabase 기반이다. 대량 선택기의 가상화·검색 캐시 최적화는 후속 작업 후보이다.

## 8. 사용자 확정 설계

- 프레임워크 이름: Lilly Framework.
- 공통 장비/의류 설정 UI 및 적용 알고리즘을 공용화한다.
- Lilly-Equipment-Def-Preset-Creator는 주요 기능 참고 대상, Lilly-Clothes는 Modify 적용 참고 대상이다.
- 사용하지 않는 공통 탭은 기능 플래그로 제거할 수 있다.
- 호스트는 공통 탭 앞/뒤에 자체 탭을 삽입할 수 있다.
- 각 호스트 모드는 자신의 Def 적용 대상과 고유 로직을 소유한다.
- 새 탭을 숨겨도 프로필 데이터는 삭제하지 않는다.

## 9. 작업 전 확인 사항

- Root README → 이 문서 → Base README 순으로 읽는다.
- 신규 기능 전 rimworld-reuse-catalog 및 Base docs/REUSABLE-CODE-CATALOG.md를 확인한다.
- C# 개발, UI, 빌드, 문서, 릴리스 변경에 해당하는 Base skill을 확인한다.
- 공통 API를 바꾸면 README.ko/en, AI_WORK_GUIDE, plan 및 Base reuse catalog의 일관성을 갱신한다.
- C# 프로젝트 파일 변경 후 Release 빌드와 생성 DLL 여부를 반드시 확인한다.
- 빌드, 게임 로드, UI 테스트는 실제 수행 여부를 구분해 보고한다.
