---
name: lilly-framework-clone-and-safe-execution
description: RimWorld 1.7 모드에서 GraphicData, ThingFilter, RecipeMakerProperties의 변경 가능한 설정 그래프를 복제하거나 선택적 확장 코드의 예외를 격리할 때 사용합니다.
---

# Clone utilities and safe execution

## 사용 목적

복제본의 mutable 설정을 원본과 분리하면서 게임 Def, 렌더링 리소스 등 공유해야 할 참조는 유지해야 할 때 사용합니다.

네임스페이스: **Lilly.Framework.Core**

소스:
- Source/Core/GraphicDataCloneUtility.cs
- Source/Core/ThingFilterCloneUtility.cs
- Source/Core/RecipeMakerPropertiesCloneUtility.cs
- Source/Core/SafeExecutionUtility.cs

## 1. GraphicData

~~~csharp
GraphicData copy = GraphicDataCloneUtility.Clone(
    source.graphicData,
    resolveAndShareGraphicCache: true);
~~~

Clone은 GraphicData의 mutable 하위 구성을 새 객체로 만듭니다.

- shaderParameters, attachPoints 목록 및 항목을 분리.
- attachments의 GraphicData 노드를 재귀 복제하고 공유 참조 및 순환 참조를 보존.
- ShadowData, DamageGraphicData, scratch 목록 및 Material 목록을 분리.
- AsymmetricLinkData를 복제.
- Graphic/Material 자체 렌더링 리소스는 새로 만들지 않고 공유.

resolveAndShareGraphicCache 기본값은 false입니다. 기본적으로 MemberwiseClone이 복사한 기존 cached Graphic 참조를 유지합니다. true면 source.Graphic을 확인한 뒤 같은 Graphic 리소스를 복제본 및 하위 attached GraphicData에 할당합니다.

이 API는 전체 ThingDef 복제, DefDatabase 등록, 아이콘 초기화, ContentFinderRequester 변경, ThingDef 캐시 갱신을 수행하지 않습니다.

## 2. ThingFilter

~~~csharp
ThingFilter copy = ThingFilterCloneUtility.Clone(sourceFilter);
~~~

새 ThingFilter를 만들고 RimWorld의 CopyAllowancesFrom으로 허용 설정을 복사합니다. 원본의 settings-changed callback은 복제본에 공유되지 않습니다. 입력이 null이면 null을 반환합니다.

## 3. RecipeMakerProperties

~~~csharp
RecipeMakerProperties copy =
    RecipeMakerPropertiesCloneUtility.Clone(source.recipeMaker);
~~~

- defaultIngredientFilter는 ThingFilterCloneUtility를 통해 독립 복제.
- skillRequirements 목록 및 각 SkillRequirement를 분리 복제.
- recipeUsers, memePrerequisitesAny, researchPrerequisites, factionPrerequisiteTags 목록 컨테이너를 각각 분리.
- 목록 내부 ThingDef, MemeDef, ResearchProjectDef 등 Def 참조는 원본 Def를 계속 공유.
- scalar 값은 MemberwiseClone 결과를 유지.

복제본 목록에 항목을 추가·삭제해도 원본 목록 컨테이너는 변경되지 않지만 Def 객체 자체를 수정하면 공유 참조이므로 원본과 복제본 모두에 영향을 줍니다.

## 4. SafeExecutionUtility

~~~csharp
bool completed = SafeExecutionUtility.TryRun(
    "Optional compatibility callback",
    () => RunOptionalPatch(),
    subject: targetDef,
    logSource: "My Mod");

bool readOk = SafeExecutionUtility.TryRun(
    "Read optional data",
    () => ReadOptionalData(),
    out List<Def> values,
    fallback: new List<Def>(),
    subject: targetDef);
~~~

- Action 오버로드는 성공 여부 bool을 반환.
- Func<T> 오버로드는 성공 여부를 bool로 반환하고 실패 시 out result에 fallback을 지정.
- 기본 logOnce=true는 logSource, operation, subject, 예외 타입 조합으로 중복 로그를 억제.
- logOnce=false면 각 실패를 모두 기록.
- 실패는 Log.Error로 기록되고 예외는 다시 던지지 않음.
- action이 null이면 ArgumentNullException이 발생.

**반드시 반환 bool을 검사합니다.** 필수 상태 변경이나 성공하지 않으면 후속 단계가 무효가 되는 작업을 SafeExecutionUtility로 감싸고 반환값을 무시하면 실패를 성공으로 위장하게 됩니다. 독립적으로 생략해도 되는 UI 섹션, 선택형 호환 콜백, 개별 부가 데이터 읽기 같은 경계에 사용합니다.

## 통합 체크리스트

- [ ] 어떤 객체가 독립 복제되고 어떤 참조가 공유되는지 확인.
- [ ] Graphic/Material 렌더 리소스가 별도 복제된다고 가정하지 않음.
- [ ] ThingFilter callback을 복제본에 자동 공유하지 않음.
- [ ] RecipeMakerProperties 내부 Def 참조는 공유된다는 점을 고려.
- [ ] SafeExecutionUtility 실패 반환값을 분기 처리.
- [ ] Clone 유틸리티 호출과 Def 등록/캐시 갱신을 별도 단계로 유지.
