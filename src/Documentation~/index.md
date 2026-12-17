# Lumera StatSystem Guide

[한국어](index.ko.md)

## Definitions and instances

Register each `StatDef` with `StatRegistry.Register`, then pass the returned `StatKey` handles to `AddScaling`. Both `Id` and `Name` are required and cannot be whitespace. `Category` can be any non-null string (empty by default), and Lumera StatSystem imposes no mandatory stats or fixed categories. `DefaultValue` and `MinValue` default to 0, while `MaxValue` defaults to `null` (unbounded up to `int.MaxValue`). Set a negative `MinValue` if a stat should allow negative results.

`Freeze()` topologically sorts dependencies, groups scaling rules per target, and stores the display order (`Order`, then ordinal `Id`). If a cycle exists, `Freeze()` throws `InvalidDataException` containing the cycle path. Once frozen, `Register` and `AddScaling` throw `InvalidOperationException`. Each `StatKey` is valid only inside the registry that created it. Persist `StatDef.Id` in save data and resolve keys later with `GetKey` or `TryGetKey`.

`StatCollection` takes a frozen `StatRegistry` and starts every stat at its `DefaultValue`. After changes via `SetBase` or `ApplyModifiers`, the first call to `Get` recalculates all stats in topological order. When inputs have not changed, `Get` returns the cached value directly. `GetBreakdown` refreshes the cache if needed, then re-evaluates the requested stat to capture its inputs and intermediate values in a `StatBreakdown` snapshot. You can also format a breakdown string with `StatText.FormatBreakdown(detail, " · ")`.

## Scaling and operations

Each scaling rule divides the source stat's final value by the positive integer `Per` using integer division, then multiplies the quotient by `Amount`. A quotient of 0 is skipped. `Diminishing` also skips negative quotients. Multiple scaling rules between the same pair of stats are all included.

| Operation | Unit and combination rule |
| --- | --- |
| `Flat` | Adds all flat amounts to the base value. |
| `Percent` | Sums all percentages into one factor. Values of 20 and 30 multiply by 1.5. |
| `Multiply` | Multiplies each ratio separately. Values of 20 and 30 multiply by 1.2 × 1.3. |
| `Diminishing` | Sums positive inputs into coefficient `k = sum / 100` and multiplies the prior stage by `1 − exp(−k)`. Two inputs of 20 on 100 yield 32. |
| `Override` | Applies scaling rules first and modifiers second. Within equal priority, the last value set wins. |
| `Min`, `Max` | Applies the highest `Min` and lowest `Max`. Neither can exceed `StatDef` bounds, and `Max` wins if they conflict. |

Operations run in table order from top to bottom. `Percent`, `Multiply`, and `Diminishing` truncate fractional remainders toward zero at the end of their stage. To control override precedence across sources, pass a `Comparison<string>` to `new StatRegistry(overrideOrder)` where a positive comparison result takes higher priority.

## Modifiers and previews

A `(Source, Stat, Op)` tuple identifies one modifier slot. Reapplying a single unchanged modifier returns `false`. An amount of 0 removes the modifier for `Flat`, `Percent`, `Multiply`, and `Diminishing`, while 0 remains an active value for `Override`, `Min`, and `Max`. Negative amounts are rejected for `Diminishing`. `GetModifier` returns `null` when a modifier is not registered.

`ApplyModifiers(changes, removeSource)` validates every entry first, removes all modifiers matching `removeSource`, and applies `changes` in one pass. Pass `ReadOnlySpan<StatModifier>.Empty` as the first argument to only remove a source. `CreatePreview(changes, removeSource)` copies base values and modifiers into an independent `StatCollection` and evaluates the same rules without touching the original.

## Connect project data to the Editor

Open **Tools > Lumera > Stat Graph** and pick a source from the top-left dropdown. Even before adding a project source, the built-in power system sample (`예제 · 동력 장치`) is ready to inspect.

Add a class implementing `IStatGraphSource` with a public parameterless constructor inside an Editor-only assembly that references `Lumera.Stats` and `Lumera.Stats.Editor`. Unity discovers it automatically through `TypeCache`. Return a frozen registry from `Load()`.

```csharp
using Lumera.Stats;
using Lumera.Stats.Editor;

namespace Example.Editor;

public sealed class FlightStatsSource : IStatGraphSource
{
    public string Name => "Flight unit";

    public StatGraphData Load()
    {
        var registry = new StatRegistry();
        StatKey mass = registry.Register(new StatDef { Id = "mass", Name = "Mass", DefaultValue = 20 });
        StatKey fuel = registry.Register(new StatDef { Id = "fuel", Name = "Fuel burn", DefaultValue = 2 });
        registry.AddScaling(mass, fuel, 5, 1, EStatOperation.Flat);
        registry.Freeze();
        return new StatGraphData { Registry = registry };
    }
}
```

- `Registry` must be frozen and contain at least one stat. Optional `BaseValues` sets starting simulation values by stat ID, and optional `CategoryNames` maps category keys to display labels.
- Selecting a stat in the sidebar focuses its direct inputs and outputs. Use the incoming (**받는 영향**) and outgoing (**주는 영향**) buttons to trace indirect chains.
- In Simulation (**시뮬레이션**) mode, right-click empty canvas space to create a temporary stat or place a hidden node, and drag a node's `+` port onto another node to create a temporary scaling link. Click a link label to edit it or right-click to delete it.
- Original sources stay read-only. Temporary edits apply only if a separate candidate registry validates and freezes cleanly. Toggling Simulation keeps temporary edits, while switching sources, reloading, resetting, closing the window, or reloading scripts discards them.
