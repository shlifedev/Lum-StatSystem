---
title: Quick start
description: Define two stats, link them, and read the result in five steps.
---

You will build this: **Strength** raises **Attack** by 2 per point.

![Register, AddScaling, and Freeze run once on the StatRegistry. SetBase and Get run per StatCollection. With strength 12, attack is 5 + 12 × 2 = 29.](../../../assets/diagram-lifecycle.svg)

## 1. Register the stats

```csharp
using Lumera.Stats;

var registry = new StatRegistry();
StatKey str = registry.Register(new StatDef { Id = "str", Name = "Strength", DefaultValue = 10 });
StatKey atk = registry.Register(new StatDef { Id = "atk", Name = "Attack", DefaultValue = 5 });
```

`Register` returns a `StatKey`. Keep it — every later call takes the key, not the string ID.

## 2. Link them

```csharp
// For every 1 point of str, add 2 to atk.
registry.AddScaling(str, atk, per: 1, amount: 2, EStatOperation.Flat);
```

## 3. Freeze

```csharp
registry.Freeze();
```

`Freeze` locks the registry and works out the evaluation order. A `StatCollection` only accepts a frozen registry.

## 4. Create an instance and read

```csharp
var hero = new StatCollection(registry);
hero.Get(atk);        // 25 = 5 + 10 × 2

hero.SetBase(str, 12);
hero.Get(atk);        // 29 — atk follows str automatically
```

Create one `StatCollection` per character and share the registry:

```csharp
var goblin = new StatCollection(registry);
goblin.SetBase(str, 4);
goblin.Get(atk);      // 13
```

## 5. Add a modifier

```csharp
hero.SetBase(str, 10);
hero.ApplyModifiers([new StatModifier { Source = "sword", Stat = atk, Amount = 15 }]);
hero.Get(atk);        // 40 = 5 + 20 + 15
```

`Source` is the name you later use to take the sword off again.

## Next

- [Stats and scaling](/guides/stats/) — every `StatDef` field and how `per` and `amount` work.
- [Modifiers](/guides/modifiers/) — percentages, multipliers, caps.
- [Equipment and buffs](/guides/sources/) — replace and remove modifiers by source.
