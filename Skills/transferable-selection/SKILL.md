---
name: lilly-framework-transferable-selection
description: RimWorld 1.7 운송·수송 선택 창에서 TransferableOneWay의 최대 선택, 폰 수 제한 선택, 질량 예약량을 고려한 자동 적재를 구현할 때 사용합니다.
---

# Transferable selection

## 사용 목적

Dialog_LoadTransporters 등 TransferableOneWay 목록을 사용하는 UI에 일괄 선택 명령을 추가할 때 사용합니다.

네임스페이스: **Lilly.Framework.Transport**

소스: Source/Transport/TransferableSelectionUtility.cs

Framework는 선택 알고리즘만 제공합니다. UI 버튼, Harmony 패치, 선택 목록 정렬, 실제 질량 계산은 소비 모드가 소유합니다.

## 1. 최대 수량 선택

~~~csharp
TransferableSelectionUtility.SelectMaximum(
    transferables,
    TransferableSelectionKind.All);

// 폰만
TransferableSelectionUtility.SelectMaximum(
    transferables,
    TransferableSelectionKind.Pawns);

// 폰이 아닌 모든 물품
TransferableSelectionUtility.SelectMaximum(
    transferables,
    TransferableSelectionKind.Items);
~~~

선택 수량은 각 TransferableOneWay.GetMaximumToTransfer()까지 증가합니다. 잘못된 enum 값은 ArgumentOutOfRangeException을 발생시킵니다.

## 2. 폰 수 제한

~~~csharp
TransferableSelectionUtility.SelectPawnCount(
    sortedTransferables,
    requestedPawnCount);
~~~

전달된 목록 순서대로 폰을 최대 수량까지 선택하고 요청 수량에 도달하면 이후 폰 행을 0으로 설정합니다. 비폰 행은 변경하지 않습니다. 요청 수가 음수면 0으로 처리합니다.

우선순위가 중요하면 호출하기 전에 목록을 정렬합니다. 이 메서드는 선호도나 폰 상태로 자동 정렬하지 않습니다.

## 3. 질량 용량까지 아이템 채우기

~~~csharp
TransferableSelectionUtility.FillItemsToMassCapacity(
    sortedTransferables,
    maxMass,
    reserveMass,
    () => CalculateCurrentCargoMass());
~~~

동작 방식:

- 전달 목록의 순서대로 비폰 Transferable만 처리.
- 이미 선택된 수량은 감소시키지 않음.
- 현재 선택 수량부터 GetMaximumToTransfer() 사이에서 이진 탐색.
- massUsage 콜백이 계산한 전체 적재 질량이 maxMass - reserveMass 이하인 최대 수량을 선택.
- 폰 Transferable은 건드리지 않음.
- 한 행의 탐색 중 예외가 발생하면 현재 행을 원래 수량으로 복원하고 예외를 다시 전달.

maxMass가 NaN 또는 0 이하, 예약량이 maxMass 이상이면 아무 것도 증가시키지 않습니다. 음수/NaN reserveMass는 0으로 간주합니다.

### 질량 콜백 계약

massUsage는 각 시험 수량이 적용된 상태에서 전체 화물의 총 질량을 반환해야 합니다. 처리 순서에 따라 선택 수량이 늘어날수록 총 질량이 감소하지 않는 단조 함수여야 이진 탐색 결과가 유효합니다. 콜백이 현재 행 이외의 상태를 변경하면 안 됩니다.

## 통합 체크리스트

- [ ] 전달 목록을 우선순위에 맞게 호출 전에 정렬.
- [ ] UI에서 현재 선택 수량을 업데이트한 후 질량 콜백이 전체 질량을 읽도록 연결.
- [ ] 폰과 아이템 명령을 분리.
- [ ] reserveMass를 UI 설정과 일치시킴.
- [ ] 콜백의 총 질량이 단조 증가하는지 확인.
- [ ] 예외는 호출자에서 필요한 범위로 처리. 이 유틸리티는 질량 계산 예외를 삼키지 않음.
