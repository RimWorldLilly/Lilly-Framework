---
name: lilly-framework-def-identity-selection
description: RimWorld 1.7 모드에서 Def의 안정적인 PackageId 키, 레거시 선택값 마이그레이션, 검색·필터·모드 그룹·그룹별 전체/부분 선택 상태를 통합할 때 사용합니다.
---

# Def identity and selection

## 언제 사용할지

여러 모드가 제공하는 Def를 설정에 저장하거나, 대규모 Def 목록에서 검색·선택·일괄 선택하는 UI를 만들 때 사용합니다.

네임스페이스: **Lilly.Framework.Core**

소스:
- Source/Core/DefIdentity.cs
- Source/Core/DefSelectionUtility.cs

## 1. Def 식별 키

DefName은 모드 사이에서 중복될 수 있습니다. 저장 키는 DefIdentity.GetKey(def)가 반환하는 **소문자 PackageId|DefName**을 사용합니다. ContentPack이 없는 Def는 PackageId 대신 core를 사용합니다.

~~~csharp
string key = DefIdentity.GetKey(def);
bool isSelected = DefIdentity.Matches(savedKeys, def);
~~~

| API | 사용 목적 |
|---|---|
| GetKey(def) | 신규 저장값 생성 |
| Matches(savedKeys, def) | canonical 키와 기존 DefName 단독 키 모두 인식 |
| Resolve<TDef>(defs, key) | 정확히 하나로 식별될 때만 반환 |
| ResolveAll<TDef>(defs, key) | 모든 일치 항목 반환 |
| MigrateLegacyKeys(selectedKeys, loadedDefs) | 레거시 이름을 canonical 키로 변경 |

### 중복·누락 처리

- canonical PackageId|DefName은 정확히 일치하는 Def를 찾습니다.
- 레거시 DefName만 있는 키는 여러 모드 Def와 일치할 수 있습니다. Resolve는 일치 항목이 하나일 때만 반환하고, 2개 이상이면 임의 선택하지 않고 null을 반환합니다.
- ResolveAll은 레거시 이름과 일치하는 모든 Def를 반환합니다.
- MigrateLegacyKeys는 현재 로드된 동일 이름 Def가 여러 개면 각각의 canonical 키로 확장합니다.
- 현재 로드되지 않은 Def의 레거시 키는 삭제하지 않고 남깁니다.

여러 모드의 Def를 저장할 때 Resolve를 사용해 모호한 DefName을 조용히 첫 번째 항목으로 처리하지 않습니다.

## 2. Def 목록 검색·정렬·그룹

DefSelectionUtility.FilterAndSort는 기본 검색 필드로 label, LabelCap, defName, 모드 이름, PackageId를 검색하고, 선택 상태 필터와 안정적인 정렬을 적용합니다. 도메인별 추가 검색 값은 콜백으로 전달합니다.

~~~csharp
List<ThingDef> visible = DefSelectionUtility.FilterAndSort(
    candidates,
    searchText,
    selectedKeys,
    DefSelectionFilter.Unselected,
    def => def.thingCategories?.Select(category => category.LabelCap.ToString()));
~~~

DefSelectionFilter는 All, Selected, Unselected입니다. selectedKeys는 canonical 키와 legacy DefName을 모두 인식합니다.

GroupByMod는 DefSelectionGroup<TDef> 목록을 반환합니다. 각 그룹에는 Key, Label, Definitions가 있습니다. 그룹 키는 소문자 PackageId이고 Core Def는 core입니다.

## 3. 그룹별 체크 상태

GetSelectionSummary는 모드나 카테고리에 포함된 Def 전체를 기준으로 선택 상태를 집계합니다. 현재 UI에서 그 그룹이 활성 필터인지는 계산하지 않습니다.

~~~csharp
DefSelectionSummary summary =
    DefSelectionUtility.GetSelectionSummary(group.Definitions, selectedKeys);

switch (summary.State)
{
    case DefSelectionState.None:
        // 체크 해제
        break;
    case DefSelectionState.Partial:
        // 일부 선택 / mixed 상태
        break;
    case DefSelectionState.All:
        // 전체 선택
        break;
}

int selectedCount = summary.SelectedCount;
int totalCount = summary.TotalCount;
~~~

빈 그룹은 None이며 AllSelected는 TotalCount가 0보다 클 때만 true입니다. 입력 선택 컬렉션은 변경하지 않습니다.

## 4. 현재 표시된 항목만 일괄 선택

**중요:** 모드/카테고리/검색/선택 상태 필터가 적용된 최종 표시 목록만 선택·해제하되, 레거시 키 마이그레이션을 위해 전체 Def 원본 목록도 같이 전달합니다.

~~~csharp
int changed = DefSelectionUtility.SetSelectionForVisible(
    allDefinitions,       // UI 필터 적용 전의 전체 대상
    visibleDefinitions,   // 모든 UI 필터 적용 후 화면에 표시된 대상
    selectedKeys,
    selected: true);
~~~

visibleDefinitions 대신 allDefinitions를 두 번째 인자로 전달하면 숨겨진 항목까지 선택되어 “현재 표시 항목만” 동작이 깨집니다. 반대로 전체 원본을 첫 번째 인자로 전달하지 않으면 숨겨진 동명 Def의 legacy 키 마이그레이션이 누락될 수 있습니다.

## 5. 실제 작업대 필터

GetWorkTables와 IsWorkTable은 ThingDef.IsWorkTable 플래그를 실제로 확인합니다. AllRecipes가 존재한다는 이유만으로 비작업대를 작업대로 취급하지 않습니다.

~~~csharp
List<ThingDef> worktables = DefSelectionUtility.GetWorkTables(
    DefDatabase<ThingDef>.AllDefsListForReading,
    requireAtLeastOneRecipe: true);
~~~

requireAtLeastOneRecipe가 true면 AllRecipes가 1개 이상인 작업대만 반환합니다. false면 레시피가 아직 없는 작업대도 포함될 수 있습니다.

## 통합 체크리스트

- [ ] 신규 저장 키에 DefIdentity.GetKey 사용.
- [ ] 기존 DefName-only 저장값은 Matches / MigrateLegacyKeys를 통해 호환.
- [ ] Resolve가 null을 반환할 수 있음을 처리.
- [ ] 그룹 체크 상태는 GetSelectionSummary 결과로 표시하고 활성 필터 상태와 혼합하지 않음.
- [ ] SetSelectionForVisible에는 전체 목록과 최종 표시 목록을 올바른 순서로 전달.
- [ ] 검색/정렬/체크박스/선택 상태 저장 UI는 소비 모드가 소유.
