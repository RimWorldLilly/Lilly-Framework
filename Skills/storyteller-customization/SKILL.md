---
name: lilly-framework-storyteller-customization
description: RimWorld 1.7 StorytellerDef를 독립 복제하고 StorytellerCompProperties 목록·순서와 지원 스칼라 필드를 편집한 뒤 런타임 DefDatabase에 등록할 때 사용합니다.
---

# Storyteller 사용자 정의

## 사용 목적

StorytellerDef의 복제본을 만들고, 컴포넌트 구성 및 제한된 스칼라 필드를 수정하고, 게임 런타임 DefDatabase에 등록하는 공통 API입니다.

네임스페이스: **Lilly.Framework.Storytellers**

소스:
- Source/Storytellers/StorytellerDefCloneUtility.cs
- Source/Storytellers/StorytellerComponentUtility.cs
- Source/Storytellers/StorytellerComponentLayoutUtility.cs
- Source/Storytellers/StorytellerFieldOverrideUtility.cs
- Source/Storytellers/StorytellerDefRegistrationUtility.cs

Framework는 편집 UI나 사용자 프로필 저장을 제공하지 않습니다.

## 1. StorytellerDef 복제

~~~csharp
List<string> cloneWarnings = new List<string>();
StorytellerDef clone = StorytellerDefCloneUtility.Clone(
    source,
    warning => cloneWarnings.Add(warning));
~~~

clone은 mutable 설정 객체 그래프를 재귀 복제하고 공유 참조 및 순환 참조를 추적합니다. 중첩된 Def 참조, ModContentPack, Type, delegate, UnityEngine.Object 및 값 형식은 공유/값 유지 대상입니다. 필드 복제에 실패하면 callback으로 경고하고 MemberwiseClone 값은 유지됩니다.

원본 StorytellerDef가 수정되지 않았는지 테스트합니다.

## 2. 컴포넌트 타입 검색·생성

~~~csharp
IReadOnlyList<Type> types =
    StorytellerComponentUtility.GetAvailablePropertiesTypes();

if (StorytellerComponentUtility.TryCreateProperties(
    selectedType,
    out StorytellerCompProperties properties,
    out string error))
{
    // properties를 layout API에 추가
}
~~~

검색되는 타입은 구체 StorytellerCompProperties이며 public parameterless constructor가 있어야 합니다. properties.compClass도 구체 StorytellerComp 하위 타입이고 public parameterless constructor가 있어야 유효합니다.

- GetAvailablePropertiesTypes(refresh: true): 현재 로드된 모든 Assembly를 재검색.
- InvalidateCache(): 추가 Assembly 로드 후 캐시 무효화.
- TryResolvePropertiesType(typeName): 저장된 Assembly-qualified 이름 또는 타입 전체 이름으로 복원.
- GetPersistentTypeName(type): 저장용 Assembly-qualified 이름 반환.
- GetDisplayName(type): 표시용 클래스 이름 생성.

동적으로 추가 Assembly가 로드되었으면 refresh 또는 InvalidateCache를 호출합니다.

## 3. 컴포넌트 레이아웃

호스트 프로필은 StorytellerComponentLayoutEntry 목록과 사용자 정의 레이아웃 여부 플래그를 저장합니다.

~~~csharp
List<StorytellerComponentLayoutEntry> layout =
    StorytellerComponentLayoutUtility.CreateDefaultLayout(clone);

// 원본 인덱스를 기반으로 저장한 구성을 clone에 반영
StorytellerComponentLayoutUtility.TryApplyLayout(
    clone, layout, out IReadOnlyList<string> layoutWarnings);
~~~

- sourceIndex >= 0: 레이아웃을 처음 적용하기 전 원본 clone.comps 인덱스를 참조.
- sourceIndex == -1: typeName에서 StorytellerCompProperties 타입을 resolve하고 새 인스턴스를 생성.
- CreateDefaultLayout: 현재 comps 전체를 원래 인덱스 순서로 기록.
- TryApplyLayout: 저장된 순서대로 comps를 재구성. 사라진 인덱스나 resolve 불가 타입은 경고로 건너뜀.
- TryAddComponent: 현재 layout.Count와 def.comps.Count가 일치해야 새 구성요소를 추가.
- TryRemoveComponent / TryMoveComponent: 컴포넌트 목록과 layout 항목을 같이 수정하고 comp:index:field override 경로의 인덱스도 재배치.

레이아웃 편집이 처음 시작되면 CreateDefaultLayout 결과를 저장하고 호스트의 “사용자 지정 레이아웃 있음” 플래그를 true로 설정합니다. 이후 복제본을 편집할 때는 **clone → 저장 레이아웃 적용 → 필드 override 적용** 순서를 지킵니다.

## 4. 스칼라 필드 override

StorytellerFieldOverrideUtility는 다음 타입만 지원합니다.

- bool, int, long, float, double, string
- enum
- Def 참조

static, readonly, NonSerialized, Unsaved, pointer, compClass 필드는 제외됩니다. List, SimpleCurve, FloatRange, nested object 등 복합 객체 편집 기능은 아닙니다.

필드 경로 형식:
- StorytellerDef 필드: def:FieldName
- 컴포넌트 필드: comp:ComponentIndex:FieldName

~~~csharp
IReadOnlyList<StorytellerEditableField> fields =
    StorytellerFieldOverrideUtility.GetEditableFields(clone);

StorytellerFieldOverrideUtility.SaveOverride(
    savedOverrides, "comp:0:minDaysPassed", "12");

IReadOnlyList<string> warnings =
    StorytellerFieldOverrideUtility.ApplyOverrides(clone, savedOverrides);
~~~

FormatValue와 TryParseValue는 문화권 독립 형식으로 값을 변환합니다. Def 값은 DefName으로 저장하며 로드 시 해당 Def 타입의 DefDatabase에서 GetNamedSilentFail로 확인합니다. TryApplyOverride는 개별 적용 성공 여부와 오류를 반환합니다. ApplyOverrides는 실패 항목마다 경고를 반환합니다.

컴포넌트 순서를 추가·삭제·이동하면 필드 경로의 컴포넌트 인덱스가 달라질 수 있습니다. 레이아웃 유틸리티의 TryRemoveComponent / TryMoveComponent를 사용하면 override 인덱스도 함께 보정됩니다.

## 5. 런타임 등록과 해제

~~~csharp
bool registered = StorytellerDefRegistrationUtility.TryRegisterClone(
    clone,
    customDefName,
    label,
    description,
    visible: true,
    listOrder: 500,
    out string error);
~~~

등록 전 모든 컴포넌트와 필드 편집을 끝내고 고유 DefName을 정합니다. TryRegisterClone은 충돌이 있으면 거부하고, 메타데이터 적용, DefName hash 계산, DefDatabase.Add, ResolveReferences를 수행합니다. 등록 또는 참조 해결이 실패하면 가능한 경우 추가한 Def를 정리합니다.

TryUnregisterClone은 Def 객체 또는 customDefName으로 런타임 복제본을 제거합니다. DefDatabase의 Remove 메서드를 찾을 수 없는 경우 false와 오류를 반환할 수 있습니다.

이미 등록된 Def의 표시 메타데이터만 바꿀 때는 ApplyMetadata를 사용합니다.

## 호스트 책임 및 제한

- 프로필 저장/로드와 레이아웃 버전 마이그레이션.
- UI, 이름 생성, 우선순위/정렬, 활성 storyteller 선택.
- 세이브·월드 데이터 정책 및 게임 lifecycle에 맞는 등록/해제 시점.
- 추가 StorytellerTick, Incident 스케줄링, 월드/난이도 runtime 전환.
- 복제된 storyteller가 실제 게임에서 올바르게 동작하는지 검증.

## 통합 체크리스트

- [ ] 원본 StorytellerDef는 직접 편집하지 않고 Clone 사용.
- [ ] 첫 편집 시 CreateDefaultLayout과 사용자 정의 플래그 저장.
- [ ] 복제 직후 저장 레이아웃을 적용하고 이후 scalar override 적용.
- [ ] 필드 편집기에서 지원되지 않는 복합 타입을 노출하지 않음.
- [ ] 타입 검색 캐시는 추가 Assembly 로드 상황에서 갱신.
- [ ] DefName 충돌과 등록 실패 cleanup 확인.
- [ ] 런타임 등록/해제, 세이브 및 실제 storyteller 선택을 게임 내 검증.
