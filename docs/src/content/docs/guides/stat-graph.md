---
title: Stat Graph
description: Inspect a linked stat chain, simulate changes, and connect your project in the Unity Editor.
sidebar:
  order: 2
---

## Walk through the built-in sample

1. Open **Tools > Lumera > Stat Graph** in Unity.
2. Select **예제 · 동력 장치** (Power system) in the top-left source dropdown. It connects **전지 수** (`cells`, default 4), **효율** (`efficiency`, default 20), **출력** (`power`, default 50), and **주행 거리** (`range`, default 0).
3. Turn on **시뮬레이션** (Simulation) in the toolbar to view live inputs, per-link contributions, and final values on each node.
4. Change **전지 수** (`cells`) from 4 to 6 and press Enter.

At 4 cells and 20% efficiency, `power` is **108** (`(50 + 4 × 10) × 1.2`) and `range` is **72** (`(108 / 3) × 2`, adding 2 range per 3 power). Raising `cells` to 6 brings flat power to 110, `+20%` efficiency scales `power` to **132**, and `range` rises to **88** (`(132 / 3) × 2`).

## Trace links and test temporary edits

Select any stat in the sidebar to focus its direct inputs and outputs, then click **받는 영향** (Incoming) or **주는 영향** (Outgoing) to trace multi-step chains. In Simulation mode, right-click empty canvas space to add a temporary stat, drag a node's `+` port onto another node to create a temporary link, and click a dashed link label to adjust it. Edits stay inside the editor window without touching original data, and **초기화** (Reset) restores the loaded defaults.

## Connect your project

Implement `IStatGraphSource` with a public parameterless constructor inside an Editor-only assembly referencing `Lumera.Stats` and `Lumera.Stats.Editor`. Unity discovers it automatically through `TypeCache`.

```csharp
using Lumera.Stats;
using Lumera.Stats.Editor;

namespace Game.Editor;

public sealed class MotorStatsSource : IStatGraphSource
{
    public string Name => "Motor";

    public StatGraphData Load()
    {
        var registry = new StatRegistry();
        StatKey cells = registry.Register(new StatDef { Id = "cells", Name = "Cells", DefaultValue = 4 });
        StatKey power = registry.Register(new StatDef { Id = "power", Name = "Power", DefaultValue = 50 });
        registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
        registry.Freeze();

        return new StatGraphData { Registry = registry };
    }
}
```

Return a frozen `Registry` with at least one stat. Optional `BaseValues` overrides starting simulation inputs by stat ID, and optional `CategoryNames` maps category strings to display labels.
