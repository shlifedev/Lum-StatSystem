---
title: 스탯과 연동
description: StatDef로 스탯을 등록하고 AddScaling으로 연동한 뒤 레지스트리를 동결하는 방법입니다.
---

`StatRegistry`에는 스탯 정의와 스탯 사이의 연동 규칙이 들어갑니다. 이어지는 가이드는 모두 아래 레지스트리를 그대로 씁니다.

```csharp
var registry = new StatRegistry();
StatKey str = registry.Register(
    new StatDef { Id = "str", Name = "Strength", DefaultValue = 10 });
StatKey atk = registry.Register(
    new StatDef { Id = "atk", Name = "Attack", DefaultValue = 5 });
StatKey vit = registry.Register(
    new StatDef { Id = "vit", Name = "Vitality", DefaultValue = 10 });
StatKey hp = registry.Register(
    new StatDef { Id = "hp", Name = "Max HP", DefaultValue = 50, MinValue = 1 });
StatKey regen = registry.Register(
    new StatDef { Id = "regen", Name = "HP Regen", DefaultValue = 1 });

// Attack: Strength 1마다 +2
registry.AddScaling(str, atk, per: 1, amount: 2, EStatOperation.Flat);
// Max HP: Strength 5마다 +5%, Vitality 1마다 +10
registry.AddScaling(str, hp, per: 5, amount: 5, EStatOperation.Percent);
registry.AddScaling(vit, hp, per: 1, amount: 10, EStatOperation.Flat);
// HP Regen: Max HP 50마다 +1
registry.AddScaling(hp, regen, per: 50, amount: 1, EStatOperation.Flat);
// 의존 관계를 위상 정렬해 계산 순서를 고정하고 읽기 전용으로 잠급니다.
registry.Freeze();
```

기본값 그대로 `StatCollection`을 만들면 아래처럼 계산됩니다.

![스탯 노드 다섯 개를 보여 주는 다이어그램입니다. Strength 10이 Attack(+2 per 1, 최종값 25)과 Max HP(+5% per 5)로 이어집니다. Vitality 10이 Max HP(+10 per 1, 최종값 165)로 이어집니다. Max HP가 HP Regen(+1 per 50, 최종값 4)으로 이어지며, 번호 배지는 계산 순서 1~5를 나타냅니다.](../../../../assets/diagram-scaling.svg)

## StatDef

| 필드 | 기본값 | 의미 |
| --- | --- | --- |
| `Id` | 필수 | 고유 키입니다. 세이브 파일과 데이터 테이블에 이 값을 씁니다. |
| `Name` | 필수 | 화면에 표시할 이름입니다. |
| `DefaultValue` | `0` | 새 `StatCollection`이 시작할 때의 기본값입니다. |
| `MinValue` | `0` | 최종값의 하한입니다. |
| `MaxValue` | `null` | 최종값의 상한입니다. `null`이면 상한이 없습니다. |
| `Category` | `""` | UI에서 스탯을 묶을 때 쓰는 문자열입니다. |
| `Order` | `0` | `registry.OrderedKeys`의 정렬 순서입니다. 같으면 `Id` 순으로 정렬됩니다. |

:::caution[주의]
`MinValue` 기본값이 **0**이라서 최종값은 음수가 되지 않습니다. 약점으로 뒤집힐 수 있는 속성 저항처럼 음수가 나와야 하는 스탯은 `MinValue`를 음수로 넣어 주세요.
:::

## AddScaling

```csharp
registry.AddScaling(source, target, per, amount, op);
```

`source`가 `per`만큼 채워질 때마다 `target`에 `amount`를 적용합니다.

```text
기여량 = amount × (source ÷ per)      // 정수 나눗셈, 나머지는 버림
```

- `source`는 수정자까지 모두 반영된 `source` 스탯의 **최종값**입니다.
- `op`는 기여량을 적용하는 방식입니다(`Flat`은 고정값, `Percent`는 퍼센트). [연산 7종](../modifiers/)을 모두 쓸 수 있습니다.
- `per`에 못 미치는 나머지는 버립니다. `per: 5`일 때 Strength가 14여도 2단계(`14 ÷ 5 = 2`)만 적용됩니다.

```csharp
var hero = new StatCollection(registry);
hero.Get(hp);          // 165 = (50 + 100) × 1.10
hero.Get(regen);       // 4 = 1 + 165 ÷ 50

hero.SetBase(str, 14);
hero.Get(atk);         // 33
hero.Get(hp);          // 165 (14 ÷ 5는 여전히 2)

hero.SetBase(vit, 15);
hero.Get(hp);          // 220 = (50 + 150) × 1.10
hero.Get(regen);       // 5 (hp가 바뀌어서 regen도 따라 바뀝니다)
```

## Freeze

`Freeze()`는 레지스트리를 읽기 전용으로 잠그고, 영향을 주는 스탯이 대상 스탯보다 먼저 계산되도록 모든 연동 규칙을 한 번에 위상 정렬합니다. 위 그림의 번호가 이때 정한 계산 순서입니다. 최초 계산 이후에는 `vit`의 최종값이 바뀌어야 `hp`를 다시 계산합니다. 이때 `hp`의 최종값이 그대로면 변경 전파가 멈추고 `regen`은 캐시된 값을 유지합니다.

- `Freeze` 전에는 `Register`와 `AddScaling`을 부를 수 있고, `new StatCollection(registry)`를 부르면 예외가 납니다.
- `Freeze` 후에는 읽기 전용이 되어 여러 컬렉션에서 같이 쓸 수 있습니다.

연동 규칙이 서로 물려 순환을 만들면 계산 순서를 정할 수 없습니다. 이때 `Freeze`가 예외를 내고 순환 경로를 찍어 줍니다.

```csharp
registry.AddScaling(a, b, 1, 1, EStatOperation.Flat);
registry.AddScaling(b, a, 1, 1, EStatOperation.Flat);
registry.Freeze();
// InvalidDataException: Scaling rules form a cycle (a → b → a).
```

## 키

`StatKey`는 해당 레지스트리 안에서만 통하는 인덱스입니다. `Register`가 돌려준 키를 들고 있거나, 필요할 때 ID로 꺼내 씁니다.

```csharp
StatKey atk = registry.GetKey("atk");              // 없는 ID이면 예외
if (registry.TryGetKey("luck", out StatKey luck))  // 없는 ID이면 false
{
    hero.Get(luck);
}
```

다른 레지스트리에서 만든 키를 넘기면 예외가 납니다.
