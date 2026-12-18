---
title: 숫자 타입 선택
description: 한 레지스트리에서 정수, 실수 또는 사용자 정의 숫자 타입으로 스탯을 계산합니다.
---

근력 7.5에 1.5를 곱하고 무기 공격력 12를 더해 보세요. `double`을 선택하면 **23.25**가 나옵니다.

```csharp
using Lumera.Stats;

var registry = new StatRegistry<double>();
StatKey strength = registry.Register(new StatDef<double>
    { Id = "str", Name = "Strength", DefaultValue = 7.5 });
StatKey weapon = registry.Register(new StatDef<double>
    { Id = "weapon", Name = "Weapon", DefaultValue = 12 });
StatKey attack = registry.Register(new StatDef<double>
    { Id = "atk", Name = "Attack" });

registry.AddFormula(attack, (strength, weapon),
    static (str, damage) => str * 1.5 + damage);
registry.Freeze();

var hero = new StatCollection<double>(registry);
System.Console.WriteLine(hero.Get(attack));
```

한 레지스트리의 정의, 연동, 수정자, 수식, 컬렉션에는 모두 같은 타입을 사용합니다. `StatKey`는 타입 인자가 없으며 발급한 레지스트리 안에서만 유효합니다.

| 저장 타입 | 중간 계산 | 기본값 55에 +15% 적용 |
| --- | --- | ---: |
| `int` | `Int128`, 필요할 때 `BigInteger` | 63 |
| `float` | `double`로 계산하고 최종값을 `float`로 저장 | 63.25 |
| `double` | `double` | 63.25 |

- 정수형은 백분율·곱연산·점감 단계가 끝날 때 0 방향으로 소수부를 버립니다. 직접 작성하는 수식은 해당 타입의 C# 연산 규칙을 따릅니다.
- `AddScaling`은 온전한 단위만 셉니다. 근력 7.5에 5당 2를 더하면 2가 적용됩니다. 비례식에는 `AddFormula`를 사용하세요. 실수의 몫이 다음 정수보다 한 표현 간격 이내로 작으면 경계로 올려 계산합니다. 예를 들어 `0.3 / 0.1`은 세 단위입니다.
- 기본값, 상하한, 연동, 수정자 및 수식 결과에는 유한한 수만 넣습니다. 음수 결과가 필요하면 `MinValue`도 지정하세요.
- 코드에서 `Multiply`의 수치 30은 +30%입니다. [Stat Graph](../stat-graph/)의 배율 입력칸에는 `1.3`을 넣습니다.

## 이동 속도에 15% 더하기

속도를 `float`로 저장하려면 수식과 수정자에도 `float`를 사용하세요. 이 예제의 결과는 **63.25**입니다.

```csharp
using Lumera.Stats;

var registry = new StatRegistry<float>();
StatKey speed = registry.Register(new StatDef<float>
    { Id = "speed", Name = "Speed", DefaultValue = 55f });
registry.Freeze();
var hero = new StatCollection<float>(registry);
hero.ApplyModifiers([
    new StatModifier<float> { Source = "boots", Stat = speed,
        Op = EStatOperation.Percent, Amount = 15f }
]);
System.Console.WriteLine(hero.Get(speed));
```

## 기존 프로젝트 이전

기존 정수 프로젝트는 `StatRegistry<int>`, `StatCollection<int>`, `StatDef<int>`, `StatModifier<int>`로 변경합니다. 수정자 검증은 레지스트리의 `IsValidModifier`와 `IsNeutralModifier`를 사용합니다. 그래프 공급자는 `StatGraphData Load()`에서 `new StatGraphData<int>`를 반환합니다. 기존 정수 저장 데이터는 그대로 읽을 수 있습니다. 실수형으로 전환할 때는 기본값과 수정자의 저장 형식도 함께 변경합니다.

## 외부 타입 연결

`StatRegistry<TValue>.Create<TMath>()`에 `IStatMath<TValue>`를 구현한 구조체를 지정합니다. 값 타입은 `IComparable<TValue>`와 `IFormattable`을 구현하고 기본값이 0이어야 합니다. 곱연산 누산기는 스탯을 계산할 때마다 새로 만듭니다. 아래 예제는 `decimal`에 20%를 적용해 **1.5**를 얻습니다. 점감의 지수 함수만 `double`로 계산합니다.

```csharp
using System;
using Lumera.Stats;

var registry = StatRegistry<decimal>.Create<DecimalMath>();
StatKey rate = registry.Register(new StatDef<decimal>
    { Id = "rate", Name = "Rate", DefaultValue = 1.25m });
registry.Freeze();
var values = new StatCollection<decimal>(registry);
values.ApplyModifiers([
    new StatModifier<decimal> { Source = "buff", Stat = rate,
        Op = EStatOperation.Multiply, Amount = 20m }
]);
Console.WriteLine(values.Get(rate));

public struct DecimalMath : IStatMath<decimal>
{
    private decimal _product;
    public DecimalMath() => _product = 1m;
    public static decimal UpperLimit => decimal.MaxValue;
    public static bool IsFinite(decimal value) => true;
    public static decimal Widen(decimal value) => value;
    public static decimal Narrow(decimal value, decimal min, decimal? max) =>
        Math.Clamp(value, min, max ?? UpperLimit);
    public static decimal Add(decimal left, decimal right) => left + right;
    public static decimal ApplyPercent(decimal value, decimal percent) =>
        value * (1 + percent / 100);
    public static decimal Diminish(decimal value, decimal coefficient) =>
        value * (decimal)(1 - Math.Exp(-(double)coefficient / 100));

    public static bool TryScale(decimal source, decimal per, decimal amount,
        EStatOperation op, out decimal result)
    {
        decimal steps = decimal.Truncate(source / per);
        result = steps * amount;
        return steps != 0 && (op != EStatOperation.Diminishing || steps > 0);
    }

    public void Accumulate(decimal percent) => _product *= 1 + percent / 100;
    public readonly decimal ApplyProduct(decimal value) => value * _product;
}
```

`BigDouble` 같은 외부 타입은 해당 라이브러리에 맞게 연산을 직접 제공합니다. Stat Graph는 `int`, `float`, `double`용입니다.
