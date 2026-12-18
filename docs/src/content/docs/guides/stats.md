---
title: Stats and scaling
description: Define stats with StatDef, link them with AddScaling, and freeze the registry.
---

A `StatRegistry<int>` holds your stat definitions and the scaling rules between them. The rest of the guides reuse the registry below.

```csharp
var registry = new StatRegistry<int>();
StatKey str = registry.Register(
    new StatDef<int> { Id = "str", Name = "Strength", DefaultValue = 10 });
StatKey atk = registry.Register(
    new StatDef<int> { Id = "atk", Name = "Attack", DefaultValue = 5 });
StatKey vit = registry.Register(
    new StatDef<int> { Id = "vit", Name = "Vitality", DefaultValue = 10 });
StatKey hp = registry.Register(
    new StatDef<int> { Id = "hp", Name = "Max HP", DefaultValue = 50, MinValue = 1 });
StatKey regen = registry.Register(
    new StatDef<int> { Id = "regen", Name = "HP Regen", DefaultValue = 1 });

// Attack: +2 per point of Strength.
registry.AddScaling(str, atk, per: 1, amount: 2, EStatOperation.Flat);
// Max HP: +5% per 5 points of Strength, +10 per point of Vitality.
registry.AddScaling(str, hp, per: 5, amount: 5, EStatOperation.Percent);
registry.AddScaling(vit, hp, per: 1, amount: 10, EStatOperation.Flat);
// HP Regen: +1 per 50 points of Max HP.
registry.AddScaling(hp, regen, per: 50, amount: 1, EStatOperation.Flat);
// Fix the evaluation order, check for cycles, and lock the registry.
registry.Freeze();
```

With default values, a new `StatCollection<int>` evaluates to this:

![Five stat nodes. Strength 10 feeds Attack (+2 per 1, final 25) and Max HP (+5% per 5). Vitality 10 feeds Max HP (+10 per 1, final 165). Max HP feeds HP Regen (+1 per 50, final 4). Numbered badges show the evaluation order from 1 to 5.](../../../assets/diagram-scaling.svg)

## StatDef

| Field | Default | Meaning |
| --- | --- | --- |
| `Id` | required | Unique key. Use this in save files and data tables. |
| `Name` | required | Display name. |
| `DefaultValue` | `0` | Starting base value in a new `StatCollection<int>`. |
| `MinValue` | `0` | Lower bound of the final value. |
| `MaxValue` | `null` | Upper bound of the final value. `null` means no limit. |
| `Category` | `""` | Free-form text for grouping stats in your UI. |
| `Order` | `0` | Sort key for `registry.OrderedKeys` (ties break by `Id`). |

:::caution
`MinValue` defaults to **0**, so final values never go negative. Set a negative `MinValue` on stats that can drop below zero, such as a resistance that turns into a weakness.
:::

## AddScaling

```csharp
registry.AddScaling(source, target, per, amount, op);
```

For every `per` points of `source`, `amount` is applied to `target`:

```text
contribution = amount × trunc(source ÷ per)      // whole steps, rounded toward zero
```

- `source` uses the **final** value of the source stat, including its modifiers.
- `op` sets how the contribution applies (`Flat` adds points, `Percent` adds a percentage). All seven [operations](../modifiers/) work here.
- Remainder points are ignored: with `per: 5`, Strength 14 still counts as 2 steps (`14 ÷ 5 = 2`).

```csharp
var hero = new StatCollection<int>(registry);
hero.Get(hp);          // 165 = (50 + 100) × 1.10
hero.Get(regen);       // 4 = 1 + 165 ÷ 50

hero.SetBase(str, 14);
hero.Get(atk);         // 33
hero.Get(hp);          // 165 (14 ÷ 5 is still 2)

hero.SetBase(vit, 15);
hero.Get(hp);          // 220 = (50 + 150) × 1.10
hero.Get(regen);       // 5 (hp changed, so regen follows)
```

## AddFormula

Each shot costs 9 stamina. Use the lowest of three limits to find how many arrows you can fire, then multiply by damage per hit. The lambda receives the final stat values in tuple order.

```csharp
using System;
using Lumera.Stats;

var bow = new StatRegistry<int>();
StatKey arrows = bow.Register(new StatDef<int> { Id = "arrows", Name = "Arrows", DefaultValue = 44 });
StatKey stamina = bow.Register(new StatDef<int> { Id = "stamina", Name = "Stamina", DefaultValue = 256 });
StatKey cost = bow.Register(new StatDef<int> { Id = "cost", Name = "Cost per shot", DefaultValue = 9, MinValue = 1 });
StatKey limit = bow.Register(new StatDef<int> { Id = "limit", Name = "Shot limit", DefaultValue = 36 });
StatKey damage = bow.Register(new StatDef<int> { Id = "damage", Name = "Damage per hit", DefaultValue = 225 });
StatKey shots = bow.Register(new StatDef<int> { Id = "shots", Name = "Shots" });
StatKey volley = bow.Register(new StatDef<int> { Id = "volley", Name = "Volley damage" });

bow.AddFormula(shots, (arrows, stamina, cost, limit),
    static (ammo, energy, perShot, cap) => Math.Min(ammo, Math.Min(energy / perShot, cap)));
bow.AddFormula(volley, (damage, shots),
    static (hit, count) => int.CreateSaturating((long)hit * count));

bow.Freeze();
var archer = new StatCollection<int>(bow);
Console.WriteLine(archer.Get(shots));
Console.WriteLine(archer.Get(volley));
```

The archer fires **28** shots for **6,300** damage. Zero inputs reach the formula unchanged.

Use tuples for two to four inputs. For a variable input count, pass a `ReadOnlySpan<StatKey>` and a function that receives a `ReadOnlySpan<int>`. The graph uses the target’s display name by default. To give the formula its own label, pass `name: "min"` after the lambda.

Register at most one formula per target. Its return value adds to the base at the `Flat` stage, before percentages, multipliers, and bounds. Use only the declared inputs so that cached results stay valid.

## Freeze

`Freeze()` locks the registry as read-only and topologically sorts scaling and formula dependencies once so every source stat runs before its targets. The numbered badges above show this fixed order. After the first evaluation, a change to `vit` marks `hp` for recalculation only if the final `vit` changes. If the final `hp` stays the same, this change stops there and `regen` keeps its cached value.

- Before `Freeze`: `Register`, `AddScaling`, and `AddFormula` work, and `new StatCollection<int>(registry)` throws.
- After `Freeze`: the registry is read-only and safe to share across collections.

A cycle has no valid evaluation order, so `Freeze` throws and prints the loop:

```csharp
registry.AddScaling(a, b, 1, 1, EStatOperation.Flat);
registry.AddScaling(b, a, 1, 1, EStatOperation.Flat);
registry.Freeze();
// InvalidDataException: Scaling rules form a cycle (a → b → a).
```

## Keys

`StatKey` is a typed index tied to one registry. Keep the keys `Register` returns, or look them up by ID:

```csharp
StatKey atk = registry.GetKey("atk");              // throws if unknown
if (registry.TryGetKey("luck", out StatKey luck))  // false if unknown
{
    hero.Get(luck);
}
```

Passing a key from another registry throws an exception.
