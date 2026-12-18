---
title: Modifiers
description: The seven modifier operations and the fixed order they run in.
---

A modifier applies one operation to one stat:

```csharp
new StatModifier<int>
{
    Source = "sword",          // who added it
    Stat = atk,                // which stat
    Op = EStatOperation.Flat,  // operation (defaults to Flat)
    Amount = 15                // value to apply
}
```

## The order

Operations always run in the same order, regardless of when each modifier was added.

![Seven stages in a row: Base 5, Flat 40 (Strength +20, sword +15), Percent 60 (ring +25%, war-cry +25%), Multiply 72 (berserk ×1.2), Diminishing and Override skipped, and Min · Max 72.](../../../assets/diagram-pipeline.svg)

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

`using static` simply shortens the enum names; `Op = EStatOperation.Percent` works the same way.

## The seven operations

| Op | `Amount` means | Multiple inputs | Example |
| --- | --- | --- | --- |
| `Flat` | flat points | summed | `15` → +15 |
| `Percent` | percentage | summed, then applied once | `25` and `25` → ×1.50 |
| `Multiply` | percentage | each factor multiplied | `20` and `30` → ×1.2 × 1.3 |
| `Diminishing` | `k` in hundredths | summed | `40` → `k = 0.4` |
| `Override` | replacement value | last applied wins | `1` → 1 |
| `Min` | lower bound | highest wins | `10` → at least 10 |
| `Max` | upper bound | lowest wins | `50` → at most 50 |

Use negative amounts to reduce a stat: `Flat −3`, `Percent −20` (×0.8), `Multiply −50` (×0.5). Only `Diminishing` rejects them.

An `int` registry truncates toward zero after each of the `Percent`, `Multiply` and `Diminishing` stages. Floating-point registries retain fractions. A `Multiply` amount of `30` in code corresponds to a factor of `1.3` in the graph.

## Percent or Multiply?

Use `Percent` for bonuses that should add together, and `Multiply` for bonuses that should compound.

```text
Percent  +50, +50   →  100 × (1 + 0.5 + 0.5)  = 200
Multiply +50, +50   →  100 × 1.5 × 1.5        = 225
```

## Diminishing

`Diminishing` multiplies the current value by `1 − e⁻ᵏ`, where `k` is the sum of the amounts divided by 100. Each extra point adds less than the one before it, and the result never passes the value entering this stage. It fits stats with a soft cap, such as dodge chance.

```csharp
StatKey agi = registry.Register(
    new StatDef<int> { Id = "agi", Name = "Agility" });
StatKey dodge = registry.Register(
    new StatDef<int> { Id = "dodge", Name = "Dodge %", DefaultValue = 75 });
// Each point of Agility adds 0.02 to k.
registry.AddScaling(agi, dodge, per: 1, amount: 2, EStatOperation.Diminishing);
```

![A curve of Dodge % against Agility that flattens toward 75. Agility 10 gives 13, 25 gives 29, 50 gives 47, 100 gives 64, and 200 gives 73.](../../../assets/diagram-diminishing.svg)

:::caution
If there is no diminishing input at all, this stage is skipped and the value passes through unchanged. In the example above, Agility **0** produces 75, not 0. Either supply at least one diminishing input or handle zero yourself.
:::

## Override, Min, Max

```csharp
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "weaken", Stat = atk, Op = Max, Amount = 50 },
]);
hero.Get(atk); // 50 (72 is capped)

hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "polymorph", Stat = atk, Op = Override, Amount = 1 },
]);
hero.Get(atk); // 1 (ignores everything before Override)
```

- `Override` is still clamped by `Min` and `Max`.
- `Min` and `Max` cannot widen the bounds set on `StatDef<int>`. If `Min` and `Max` conflict, `Max` wins.
- When multiple `Override` modifiers are active, the last one applied wins. To rank them by source instead, pass a comparison delegate to `StatRegistry<int>` so the higher-ranking source wins.

```csharp
string[] rank = ["curse", "blessing"]; // later = higher priority
var registry = new StatRegistry<int>(
    (a, b) => Array.IndexOf(rank, a).CompareTo(Array.IndexOf(rank, b)));
```
