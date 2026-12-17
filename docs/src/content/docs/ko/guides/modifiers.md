---
title: 수정자
description: 모터 업그레이드를 미리 보고 적용한 뒤 계산 내역을 확인하고 출처별로 제거한다.
sidebar:
  order: 1
---

## 업그레이드 미리보기

[빠른 시작](../../)에서 만든 `motor`는 전지 4개(+40)와 기본값 50을 합쳐 출력이 **90**이다. 출력에 20% 곱연산을 더하는 코일 업그레이드를 적용하기 전에 `CreatePreview`로 결과를 먼저 확인해 본다.

```csharp
StatModifier[] coil =
[
    new StatModifier
    {
        Source = "coil",
        Stat = power,
        Op = EStatOperation.Multiply,
        Amount = 20
    }
];

int projected = motor.CreatePreview(coil).Get(power); // 108
int current = motor.Get(power); // 90
```

Lumera StatSystem은 `Flat`, `Percent`, `Multiply`, `Diminishing`, `Override`, `Min`·`Max` 순서로 계산한다. 고정값 연동(+40)이 곱연산(×1.2)보다 먼저 적용되므로 `(50 + 40) × 1.2`는 **108**이 된다. `CreatePreview`는 기본값과 수정자를 별도 `StatCollection`으로 복사해 계산하므로 원본 `motor`는 **90** 그대로 남는다.

## 적용하고 계산 내역 확인하기

업그레이드를 실제로 적용한 뒤 `GetBreakdown`으로 단계별 결과와 기여 출처를 확인한다.

```csharp
motor.ApplyModifiers(coil);
StatBreakdown detail = motor.GetBreakdown(power);
// detail.BaseValue는 50, detail.AfterFlat은 90, detail.FinalValue는 108
```

`detail.Contributions`에는 `"cells"` 연동(+40)과 `"coil"` 수정자(×1.2)가 함께 담긴다. `GetBreakdown`은 필요하면 전체 캐시를 갱신한 뒤 요청한 스탯의 계산 내역을 기록한다. 이후 수치가 바뀌어도 이 내역은 그대로 남는다.

## 출처별로 교체하거나 제거하기

같은 `(Source, Stat, Op)` 조합은 하나의 수정자 슬롯을 차지한다. `removeSource`를 넘기면 해당 출처의 수정자를 모두 지운 뒤 새 수정자를 한 번에 적용하며, 빈 스팬을 넘기면 제거만 수행한다.

```csharp
motor.ApplyModifiers(System.ReadOnlySpan<StatModifier>.Empty, "coil");
int restored = motor.Get(power); // 90
int? active = motor.GetModifier("coil", power, EStatOperation.Multiply); // null
```

`"coil"`을 제거하면 `motor` 출력은 **90**으로 돌아오고 `GetModifier`는 `null`을 반환한다. `Flat`, `Percent`, `Multiply`, `Diminishing`은 `Amount`를 `0`으로 설정해도 해당 수정자가 제거되며, `Override`, `Min`, `Max`는 `0`도 유효한 값으로 유지된다.
