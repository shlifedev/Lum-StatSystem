---
title: 수정자
description: 수정자 연산 7종의 계산 방식과 항상 같은 적용 순서입니다.
---

수정자 하나는 스탯 하나에 연산 한 가지를 적용합니다.

```csharp
new StatModifier<int>
{
    Source = "sword",          // 출처(장비·버프 이름 등)
    Stat = atk,                // 대상 스탯
    Op = EStatOperation.Flat,  // 연산 방식 (생략 시 Flat)
    Amount = 15                // 적용할 수치
}
```

## 적용 순서

수정자를 언제 추가했든 연산은 항상 정해진 순서대로 실행됩니다.

![계산 단계 일곱 개가 순서대로 이어집니다. Base 5, Flat 40(Strength +20, sword +15), Percent 60(ring +25%, war-cry +25%), Multiply 72(berserk ×1.2), Diminishing과 Override는 건너뛰고, Min · Max 72로 마무리됩니다.](../../../../assets/diagram-pipeline.svg)

```csharp
using static Lumera.Stats.EStatOperation;

var hero = new StatCollection<int>(registry); // atk = 5 + str 10 × 2 = 25
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "sword", Stat = atk, Amount = 15 },
    new StatModifier<int> { Source = "ring", Stat = atk, Op = Percent, Amount = 25 },
    new StatModifier<int> { Source = "war-cry", Stat = atk, Op = Percent, Amount = 25 },
    new StatModifier<int> { Source = "berserk", Stat = atk, Op = Multiply, Amount = 20 },
]);

hero.Get(atk); // 72 = (5 + 20 + 15) × 1.50 × 1.2
```

`using static`은 줄을 짧게 쓰려고 넣었을 뿐이고, `Op = EStatOperation.Percent`와 같습니다.

## 연산 7종

| 연산(`Op`) | `Amount`의 의미 | 여러 개일 때 | 예 |
| --- | --- | --- | --- |
| `Flat` | 고정값 | 모두 합산 | `15` → +15 |
| `Percent` | 퍼센트 | 모두 합산해 한 번에 곱함 | `25`, `25` → ×1.50 |
| `Multiply` | 퍼센트 | 각 배율을 차례로 곱함 | `20`, `30` → ×1.2 × 1.3 |
| `Diminishing` | 계수 `k` (1/100 단위) | 모두 합산 | `40` → `k = 0.4` |
| `Override` | 대체할 값 | 마지막 적용 값이 우선 | `1` → 1 |
| `Min` | 하한 | 가장 높은 값이 우선 | `10` → 최소 10 |
| `Max` | 상한 | 가장 낮은 값이 우선 | `50` → 최대 50 |

스탯을 깎을 때는 음수를 넣습니다. `Flat −3`, `Percent −20`(×0.8), `Multiply −50`(×0.5)처럼 씁니다. `Diminishing`만 음수를 받지 않습니다.

정수는 `Percent`, `Multiply`, `Diminishing`의 각 단계가 끝날 때 0 방향으로 소수부를 버립니다. `float`와 `double`은 소수부를 유지합니다. 코드에서 `Multiply`의 `Amount = 30`은 그래프의 배율 `1.3`과 같습니다.

## Percent와 Multiply의 차이

보너스끼리 더해야 하면 `Percent`, 복리로 곱해야 하면 `Multiply`를 씁니다.

```text
Percent  +50, +50   →  100 × (1 + 0.5 + 0.5)  = 200
Multiply +50, +50   →  100 × 1.5 × 1.5        = 225
```

## Diminishing

`Diminishing`(감쇠)은 이전 단계에서 넘어온 값에 `1 − e⁻ᵏ`를 곱합니다. 여기서 `k`는 들어온 수치의 합을 100으로 나눈 값입니다. 수치가 커질수록 1점당 오르는 폭이 줄어들고, 결과는 이 단계에 들어온 값을 넘지 않습니다. 회피율처럼 상한에 천천히 다가가야 하는 스탯에 씁니다.

```csharp
StatKey agi = registry.Register(
    new StatDef<int> { Id = "agi", Name = "Agility" });
StatKey dodge = registry.Register(
    new StatDef<int> { Id = "dodge", Name = "Dodge %", DefaultValue = 75 });
// Agility 1마다 k에 0.02를 더합니다.
registry.AddScaling(agi, dodge, per: 1, amount: 2, EStatOperation.Diminishing);
```

![Agility가 커질수록 Dodge % 곡선이 75를 향해 완만해집니다. Agility 10일 때 13, 25일 때 29, 50일 때 47, 100일 때 64, 200일 때 73입니다.](../../../../assets/diagram-diminishing.svg)

:::caution[주의]
감쇠 입력이 하나도 없으면 이 단계를 건너뛰어서 값이 그대로 통과합니다. 위 예제에서 Agility가 **0**이면 0이 아니라 75가 나옵니다. 이런 스탯은 감쇠 입력을 최소 하나 넣어 주거나, 0일 때를 따로 처리해 주세요.
:::

## Override, Min, Max

```csharp
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "weaken", Stat = atk, Op = Max, Amount = 50 },
]);
hero.Get(atk); // 50 (72가 상한에 걸립니다)

hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "polymorph", Stat = atk, Op = Override, Amount = 1 },
]);
hero.Get(atk); // 1 (앞 단계 결과를 모두 무시합니다)
```

- `Override`로 덮어쓴 값도 `Min`과 `Max` 제한을 받습니다.
- `Min`과 `Max`는 `StatDef<int>`에 잡은 범위보다 넓힐 수 없습니다. 둘이 충돌하면 `Max`가 우선합니다.
- `Override`가 여러 개면 마지막에 적용한 값이 이깁니다. 출처끼리 우선순위를 정하고 싶으면 `StatRegistry<int>` 생성자에 비교 함수를 넘기세요. 비교 결과가 큰 출처가 이깁니다.

```csharp
string[] rank = ["curse", "blessing"]; // 뒤에 있을수록 우선순위가 높습니다
var registry = new StatRegistry<int>(
    (a, b) => Array.IndexOf(rank, a).CompareTo(Array.IndexOf(rank, b)));
```
