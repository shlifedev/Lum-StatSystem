---
title: Quick start
description: Register two stats, link them, and read the result in five steps.
---

Here you will build one rule: **Strength** raises **Attack** by 2 per point.

![Register, AddScaling, and Freeze run once on the StatRegistry. SetBase and Get run per StatCollection. With Strength 12, Attack is 5 + 12 × 2 = 29.](../../../assets/diagram-lifecycle.svg)

This guide uses `int`. For fractional damage, see the `float` and `double` examples in [Choose a numeric type](../../guides/numbers/).

## 1. Register the stats

```csharp
using Lumera.Stats;

var registry = new StatRegistry<int>();
StatKey str = registry.Register(
    new StatDef<int> { Id = "str", Name = "Strength", DefaultValue = 10 });
StatKey atk = registry.Register(
    new StatDef<int> { Id = "atk", Name = "Attack", DefaultValue = 5 });
```

`Register` returns a `StatKey`. Keep it, because later calls take this key instead of the string ID.

## 2. Link them

```csharp
// For every 1 point of str, add 2 to atk.
registry.AddScaling(str, atk, per: 1, amount: 2, EStatOperation.Flat);
```

`EStatOperation.Flat` adds a plain number. Percentages, multipliers, and bounds are covered in [Modifiers](../../guides/modifiers/).

## 3. Freeze

```csharp
// Lock the registry and compute the evaluation order from scaling rules.
// Any circular dependency throws here instead of failing at runtime.
registry.Freeze();
```

`Freeze()` locks the registry as read-only and topologically sorts all scaling rules once so runtime updates never have to figure out order on the fly. Circular dependencies fail immediately here, and `StatCollection<int>` rejects an unfrozen registry.

## 4. Create an instance and read

```csharp
var hero = new StatCollection<int>(registry);
hero.Get(atk);        // 25 = 5 + 10 × 2

hero.SetBase(str, 12);
hero.Get(atk);        // 29 (atk updates with str)
```

Create one `StatCollection<int>` per character and share the frozen registry:

```csharp
var goblin = new StatCollection<int>(registry);
goblin.SetBase(str, 4);
goblin.Get(atk);      // 13
```

## 5. Add a modifier

```csharp
hero.SetBase(str, 10);
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "sword", Stat = atk, Amount = 15 },
]);
hero.Get(atk);        // 40 = 5 + 20 + 15
```

`Op` defaults to `Flat` when omitted. `Source` is the name you pass later to swap or remove the sword's modifier.

## Next

- [Stats and scaling](../../guides/stats/): every `StatDef<int>` field and how `per` and `amount` work.
- [Modifiers](../../guides/modifiers/): percentages, multipliers, diminishing returns, and bounds.
- [Equipment and buffs](../../guides/sources/): replacing and removing modifiers by source.
