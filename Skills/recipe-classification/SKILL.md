---
name: lilly-framework-recipe-classification
description: RimWorld 1.7 RecipeDef 선택기를 생산·수술·기타로 구분하고 products의 ThingCategoryDef 계층으로 그룹화하거나 일반 카테고리 계층을 탐색할 때 사용합니다.
---

# Recipe classification and category hierarchy

## 사용 목적

RecipeDef 선택 창에서 생산 레시피만 나열하거나, 수술 및 생산물 없는 작업을 분리하거나, 생산물 카테고리 계층을 트리로 표시할 때 사용합니다.

네임스페이스: **Lilly.Framework.Core**

소스:
- Source/Core/RecipeProductCategoryUtility.cs
- Source/Core/ThingCategoryHierarchyUtility.cs

## 1. 레시피 기능 분류

RecipeProductCategoryUtility.Classify의 우선순위는 다음과 같습니다.

1. RecipeDef.IsSurgery가 true면 Surgery.
2. 유효한 products 항목이 있거나 specialProducts가 하나 이상 있으면 Production.
3. 나머지는 Other.

수술 분류는 products보다 우선합니다. 도축·제련·석재 블록 등 specialProducts 기반 레시피도 Production으로 분류됩니다.

~~~csharp
RecipeCategoryKind kind = RecipeProductCategoryUtility.Classify(recipe);
~~~

커스텀 RecipeWorker가 products와 specialProducts 바깥에서 결과를 생성하면 기본 분류만으로 탐지할 수 없습니다. 이 경우 BuildGroupsByType의 classifyRecipe 콜백으로 분류를 재정의합니다.

## 2. 유형 + 제품 카테고리 트리

~~~csharp
IReadOnlyList<RecipeTypeCategoryGroup> groups =
    RecipeProductCategoryUtility.BuildGroupsByType(
        recipes,
        includeRecipe: recipe => IsAllowedForThisPicker(recipe),
        classifyRecipe: null,
        productionLabel: "Production",
        surgeryLabel: "Surgery",
        otherLabel: "Other",
        uncategorizedProductLabel: "No product category");
~~~

각 RecipeTypeCategoryGroup의 주요 속성:

- Key / Label: UI 식별자와 표시 이름.
- Kind: Production, Surgery, Other.
- Depth: 계층 깊이. 유형 루트는 0, 제품 카테고리 자식은 1 이상.
- ProductCategory: 제품 카테고리 Def. 유형 루트 및 미분류 노드는 null.
- IsTypeGroup: Production/Surgery/Other 유형 루트인지 여부.
- IsUncategorized: 생산물 카테고리가 없는 생산 레시피 그룹인지 여부.
- Recipes: 해당 노드에 포함되는 레시피 목록.

제품 ThingCategoryDef 트리는 **Production 아래에만** 배치됩니다. 레시피가 여러 제품 카테고리에 걸치면 각 해당 카테고리 및 조상 그룹에 나타날 수 있습니다. 특수 생산물이나 ThingCategory가 없는 제품은 “No product category” 그룹에 포함될 수 있습니다.

기존 BuildGroups는 유형 구분이 필요 없는 생산물 카테고리 그룹만 빌드합니다. 기존 호출을 유지해야 하면 BuildGroups를 사용하고, 수술/기타 레시피가 섞인 선택기는 BuildGroupsByType을 사용합니다.

## 3. 일반 ThingCategoryDef 계층

ThingCategoryHierarchyUtility는 레시피와 독립적으로 사용할 수 있는 공통 계층 탐색기입니다.

~~~csharp
IReadOnlyList<ThingCategoryDef> ancestors =
    ThingCategoryHierarchyUtility.GetAncestors(
        selectedCategory,
        includeSelf: true,
        stopBefore: ThingCategoryDefOf.Root);

IReadOnlyList<ThingCategoryDef> allNodes =
    ThingCategoryHierarchyUtility.ExpandHierarchy(directCategories);

string path = ThingCategoryHierarchyUtility.GetPath(selectedCategory);
bool included = ThingCategoryHierarchyUtility.IsInOrUnderCategory(
    candidateCategory, selectedCategory);
bool thingMatches = ThingCategoryHierarchyUtility.ThingDefHasCategory(
    thingDef, selectedCategory);
~~~

- GetAncestors: 자기 자신 및 부모 체인을 반환. includeSelf=false면 부모부터 시작.
- stopBefore: 해당 노드에 도달하기 전에 순회를 종료하며 결과에 포함하지 않음.
- ExpandHierarchy: 여러 직접 카테고리의 조상 노드를 합치고 중복 제거 후 경로 순으로 정렬.
- GetPath: 지역화된 카테고리 경로를 생성. Root는 기본적으로 숨김.
- IsInOrUnderCategory: candidate가 선택한 카테고리 자신이거나 자손인지 판정.
- ThingDefHasCategory: ThingDef의 카테고리 중 하나가 선택 카테고리 또는 자손인지 판정.

부모 참조 순환이 있는 잘못된 모드 Def도 방문 집합으로 중단하므로 무한 루프를 만들지 않습니다.

## 필터링 책임

Framework는 분류와 계층 데이터만 제공합니다. 어떤 레시피를 포함할지, UI 그룹을 접고 펼칠지, 현재 선택값을 어떻게 표시할지, 검색 및 다중 선택 상태를 저장할지는 호스트가 결정합니다.

## 통합 체크리스트

- [ ] 수술 레시피를 제품 존재 여부만으로 생산 분류하지 않음.
- [ ] specialProducts를 생산 분류에 포함.
- [ ] 커스텀 RecipeWorker 결과는 classifyRecipe 콜백 필요 여부 검토.
- [ ] 레시피 포함 조건을 includeRecipe에 명시.
- [ ] 미분류 생산물 그룹을 숨기지 말고 필요한 경우 별도 표시.
- [ ] ThingCategory 순회는 cycle-safe 공통 API 사용.
