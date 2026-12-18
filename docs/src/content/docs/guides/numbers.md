---
title: Choose a numeric type
description: Choose integer, floating-point or custom arithmetic for a registry.
---

Scale Strength 7.5 by 1.5 and add weapon damage 12. A `double` registry gives **23.25**.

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

Use the same type for definitions, links, modifiers, formulas and collections in a registry. A `StatKey` has no type parameter and belongs to the registry that issued it.

| Storage | Intermediate arithmetic | 55 with +15% |
| --- | --- | ---: |
| `int` | `Int128`, with `BigInteger` fallback | 63 |
| `float` | `double`, rounded to `float` for storage | 63.25 |
| `double` | `double` | 63.25 |

- Integer arithmetic truncates toward zero after each percent, multiply and diminishing stage. Formula lambdas follow normal C# arithmetic for their input type.
- `AddScaling` counts complete steps. A bonus of 2 per 5 Strength gives 2 at 7.5 Strength. Use `AddFormula` for proportional scaling. Floating-point quotients within one representable step below the next integer snap to that boundary, so `0.3 / 0.1` counts as three steps.
- Use finite numbers for base values, bounds, links, modifiers and formula results. Set a negative `MinValue` to allow negative results.
- A `Multiply` amount of 30 in code means +30%. Enter `1.3` in the [Stat Graph](../stat-graph/) factor field.

## Add 15% to movement speed

Use `float` in formulas and modifiers when you store speed as a `float`. This example prints **63.25**.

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

## Migrate an existing project

For integer projects, use `StatRegistry<int>`, `StatCollection<int>`, `StatDef<int>` and `StatModifier<int>`. Validate modifiers with the registry’s `IsValidModifier` and `IsNeutralModifier`. Keep the graph source signature `StatGraphData Load()` and return `new StatGraphData<int>`. Existing integer save values can stay as they are. When switching to floating point, migrate saved bases and modifier amounts as well.

## Plug in a custom type

Pass a struct implementing `IStatMath<TValue>` to `StatRegistry<TValue>.Create<TMath>()`. Your value type must implement `IComparable<TValue>` and `IFormattable` with zero as its default value. Each calculation creates a fresh product accumulator. This example applies +20% to a `decimal` and prints **1.5**. Only the exponential in the diminishing stage uses `double`.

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

Types such as `BigDouble` need an adapter for the chosen library. Stat Graph targets `int`, `float` and `double`.
