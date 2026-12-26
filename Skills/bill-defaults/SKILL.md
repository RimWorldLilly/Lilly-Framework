---
name: lilly-framework-bill-defaults
description: RimWorld 1.7에서 새로 생성된 생산 Bill에 레시피별 또는 작업대별 RepeatCount, TargetCount, Forever 기본값을 적용할 때 사용합니다.
---

# 신규 생산 Bill 기본값

## 사용 목적

새로 생성되는 생산 Bill에 반복 모드와 수량 기본값을 적용합니다. 레시피별 규칙과 작업대별 fallback 규칙을 제공합니다.

네임스페이스: **Lilly.Framework.Bills**

소스:
- Source/Bills/BillDefaultRule.cs
- Source/Bills/IBillDefaultsProvider.cs
- Source/Bills/BillDefaultsService.cs
- Source/Patches/BillDefaultsPatches.cs

## 1. 호스트 공급자 구현

호스트는 설정·프리셋·Def 선택을 소유하고 IBillDefaultsProvider에서 현재 적용할 규칙을 반환합니다.

~~~csharp
public sealed class MyBillDefaultsProvider : IBillDefaultsProvider
{
    private readonly ISet<string> recipeKeys;
    private readonly ISet<string> workbenchKeys;

    public MyBillDefaultsProvider(
        ISet<string> recipeKeys,
        ISet<string> workbenchKeys)
    {
        this.recipeKeys = recipeKeys;
        this.workbenchKeys = workbenchKeys;
    }

    public IEnumerable<BillDefaultRule> GetRecipeRules(RecipeDef recipe)
    {
        if (DefIdentity.Matches(recipeKeys, recipe))
            yield return new BillDefaultRule(BillDefaultMode.TargetCount, 20);
    }

    public IEnumerable<BillDefaultRule> GetWorkbenchRules(ThingDef workbench)
    {
        if (DefIdentity.Matches(workbenchKeys, workbench))
            yield return new BillDefaultRule(BillDefaultMode.RepeatCount, 5);
    }
}
~~~

recipeKeys/workbenchKeys는 호스트가 저장·마이그레이션하는 값입니다. 실제 구현에서는 사용자의 프리셋 순서와 활성 상태를 반영해 규칙을 반환합니다.

## 2. 반복 모드

| 모드 | 생성자 | 적용값 |
|---|---|---|
| RepeatCount | new BillDefaultRule(BillDefaultMode.RepeatCount, count) | repeatMode=RepeatCount, repeatCount=count |
| TargetCount | new BillDefaultRule(BillDefaultMode.TargetCount, count) | repeatMode=TargetCount, targetCount=count |
| Forever | new BillDefaultRule(BillDefaultMode.Forever) | repeatMode=Forever |

Amount는 1부터 999999 범위로 제한됩니다. TargetCount는 recipe.WorkerCounter가 존재하고 CanCountProducts(bill)가 true일 때만 적용됩니다. 불가능하면 false를 반환하고 Bill을 변경하지 않으므로 다음 후보를 평가할 수 있습니다. 적용 가능한 경우 unpauseWhenYouHave도 targetCount - 1을 넘지 않게 보정합니다.

## 3. 공급자 등록과 우선순위

~~~csharp
BillDefaultsService.RegisterProvider(provider);

// 필요 시 등록한 동일 인스턴스 해제
BillDefaultsService.UnregisterProvider(provider);
~~~

- 동일 provider 인스턴스는 중복 등록되지 않습니다.
- 공급자는 등록 순서대로 평가됩니다.
- 모든 provider의 GetRecipeRules 결과를 먼저 평가합니다.
- 어떤 레시피 규칙도 성공하지 못했을 때에만 GetWorkbenchRules를 평가합니다.
- 각 provider가 반환한 규칙의 열거 순서가 해당 provider 안의 우선순위입니다.
- 가장 먼저 성공적으로 적용된 규칙에서 종료.
- 규칙을 읽는 중 한 provider가 예외를 던지면 해당 provider의 그 규칙 목록만 빈 목록으로 처리하고 다음 provider로 진행.

provider 등록은 일반적으로 호스트 모드 초기화 때 한 번 수행합니다. 재초기화나 교체가 있다면 기존 provider 인스턴스를 해제한 다음 새 인스턴스를 등록합니다.

## 4. 어느 Bill에 적용되는가

Framework Harmony 패치는 다음 경로를 사용합니다.

1. BillUtility.MakeNewBill의 반환 객체에 pending 표식을 남김.
2. BillStack.AddBill에서 해당 객체의 표식을 한 번 소비.
3. Bill_Production인 경우에만 작업대 ThingDef와 recipe를 기준으로 규칙 적용.

따라서 표준 생성 경로를 통과하지 않은 기존 Bill이나 Clipboard 복제 Bill은 자동으로 변경되지 않습니다. 표준 경로 밖에서 새 Bill을 직접 만들었다면 호스트가 다음 API를 직접 호출할 수 있습니다.

~~~csharp
bool applied = BillDefaultsService.ApplyToNewBill(workbenchDef, productionBill);
~~~

ApplyToNewBill은 현재 등록된 provider를 사용해 레시피 우선, 작업대 fallback 순서로 판정합니다.

## 주의 사항

- API가 바꾸는 것은 Bill 반복 모드와 해당 수량 값입니다. UI, 저장, 프리셋 편집, 규칙 우선순위 데이터는 호스트 책임입니다.
- EquipmentRecipeUtilities의 recipeUsers 작업대 연결과는 다른 기능입니다.
- WorkGiverDef.fixedBillGiverDefs는 폰의 자동 작업 연결이며 recipeUsers와 별개입니다.
- 이 서비스는 작업대마다 Bill을 자동 생성하지 않습니다.
- 기존 Bill이나 clipboard Bill까지 강제로 수정하는 별도 패치를 추가하지 않습니다.

## 통합 체크리스트

- [ ] provider는 레시피 규칙과 작업대 fallback 규칙을 별도로 반환.
- [ ] RecipeDef / ThingDef 매칭에 DefIdentity 사용.
- [ ] 프리셋 순서를 provider 규칙 열거 순서에 반영.
- [ ] TargetCount를 지원하지 않는 레시피에서 다음 규칙으로 넘어감.
- [ ] 초기화 시 provider를 중복 등록하지 않음.
- [ ] 기존 Bill 및 clipboard clone이 변경되지 않는지 게임 내 검증.
