---
title: Quick start
description: Define custom stats, link them with scaling rules, and compute per-instance values in C#.
---

Lumera StatSystem lets you define your own stats and scaling rules once, then give each unit or item its own live values. There are no hardcoded RPG stats, so every stat starts from your own definitions.

## Install

- **Unity 7000.0** — Open Package Manager, choose **Install package from disk**, and select `src/package.json`. If you use assembly definitions, add `Lumera.Stats` to your runtime references.
- **.NET 10** — Add a project reference to `dotnet/Lumera.Stats/Lumera.Stats.csproj`.

## Define and link your first stats

Suppose a motor starts at 50 power, and each battery cell adds 10 flat power. Register both stats on a `StatRegistry`, link `cells` to `power`, and freeze the registry.

```csharp
using Lumera.Stats;

var registry = new StatRegistry();
StatKey cells = registry.Register(new StatDef
{
    Id = "cells",
    Name = "Cells"
});
StatKey power = registry.Register(new StatDef
{
    Id = "power",
    Name = "Power",
    DefaultValue = 50
});

registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
registry.Freeze();
```

`StatDef` separates identity from display text.

- `Id` is the stable identifier you save to disk and look up later with `registry.GetKey("power")` or `registry.TryGetKey(...)`.
- `Name` is the label shown in UI and Stat Graph, so you can rename or localize it without breaking saved IDs.
- `StatKey` is the array-index handle returned by `Register`, valid only inside the registry that created it.

`Freeze()` sorts dependencies in evaluation order and throws `InvalidDataException` with the cycle path if any rule loops back on itself.

## Create per-instance values

Pass the frozen registry into each `StatCollection`. Every instance starts at each stat's `DefaultValue` (0 when omitted) and tracks its own base values independently.

```csharp
var motor = new StatCollection(registry);
motor.SetBase(cells, 4);
int standard = motor.Get(power); // 90

var heavyMotor = new StatCollection(registry);
heavyMotor.SetBase(cells, 6);
int upgraded = heavyMotor.Get(power); // 110

heavyMotor.SetBase(cells, 2);
int compact = heavyMotor.Get(power); // 70
```

Each scaling rule divides the source stat's final value by `Per` using integer division, then multiplies by `Amount`. With 4 cells, `4 / 1 × 10` adds 40 flat power to the base of 50, giving **90**. On `heavyMotor`, 6 cells add 60 for **110**, and lowering `cells` to 2 drops `power` to **70** while `motor` still holds **90**.

## Lazy calculation

`SetBase` and `ApplyModifiers` mark a collection dirty without recalculating right away. The next `Get` computes every stat once in topological order and caches the results, so repeated `Get` calls return cached numbers until an input changes.

## Next steps

[Preview and apply modifiers](./guides/modifiers/) or [inspect the Stat Graph in Unity](./guides/stat-graph/).
