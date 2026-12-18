# Lumera StatSystem Guide

[한국어](index.ko.md)

Choose `int`, `float` or `double` per registry. Use that type for definitions, modifiers, collections and `StatGraphData<TValue>`. Floating-point registries retain fractional results.

## Definitions and instances

Register each `StatDef<int>` with `StatRegistry<int>.Register`, then pass the returned `StatKey` handles to `AddScaling`. Both `Id` and `Name` are required and cannot be whitespace. `Category` can be any non-null string (empty by default), and Lumera StatSystem imposes no mandatory stats or fixed categories. `DefaultValue` and `MinValue` default to 0, while `MaxValue` defaults to `null` (unbounded up to `int.MaxValue`). Set a negative `MinValue` if a stat should allow negative results.

`Freeze()` topologically sorts dependencies, groups scaling rules per target, and stores the display order (`Order`, then ordinal `Id`). If a cycle exists, `Freeze()` throws `InvalidDataException` containing the cycle path. Once frozen, `Register`, `AddScaling`, and `AddFormula` throw `InvalidOperationException`. Each `StatKey` is valid only inside the registry that created it. Persist `StatDef<int>.Id` in save data and resolve keys later with `GetKey` or `TryGetKey`.

`StatCollection<int>` takes a frozen `StatRegistry<int>` and starts every stat at its `DefaultValue`. The first read evaluates every stat. After `SetBase` or `ApplyModifiers`, the next read scans the same topological order and evaluates only marked stats. A stat marks its direct targets only when its final value changes. When inputs have not changed, `Get` returns the cached value directly. `GetBreakdown` refreshes the cache if needed, then re-evaluates the requested stat to capture its inputs and intermediate values in a `StatBreakdown<int>` snapshot. You can also format a breakdown string with `StatText.FormatBreakdown(detail, " · ")`.

`StatText.FormatAmount` and `StatText.FormatBreakdown` use English labels by default. Pass a `StatTextLabels` value as the third argument to customize labels for your game. Stat and category names still come from your data.

## Scaling and operations

To combine final stat values, call `registry.AddFormula(shots, (ammo, limit), static (count, cap) => Math.Min(count, cap))` before `Freeze()`. The lambda receives the values in tuple order, including zeros. Each target can have one formula, which contributes at the `Flat` stage.

Each scaling rule divides the source stat's final value by the positive `Per` and truncates toward zero, then multiplies the quotient by `Amount`. A quotient of 0 is skipped. `Diminishing` also skips negative quotients. Multiple scaling rules between the same pair of stats are all included.

| Operation | Unit and combination rule |
| --- | --- |
| `Flat` | Adds all flat amounts to the base value. |
| `Percent` | Sums all percentages into one factor. Values of 20 and 30 multiply by 1.5. |
| `Multiply` | Multiplies each ratio separately. Values of 20 and 30 multiply by 1.2 × 1.3. |
| `Diminishing` | Sums positive inputs into coefficient `k = sum / 100` and multiplies the prior stage by `1 − exp(−k)`. Two inputs of 20 on 100 yield 32. |
| `Override` | Applies scaling rules first and modifiers second. Within equal priority, the last value set wins. |
| `Min`, `Max` | Applies the highest `Min` and lowest `Max`. Neither can exceed `StatDef<int>` bounds, and `Max` wins if they conflict. |

Operations run in table order from top to bottom. In an integer registry, `Percent`, `Multiply`, and `Diminishing` truncate fractional remainders toward zero at the end of their stage. To control override precedence across sources, pass a `Comparison<string>` to `new StatRegistry<int>(overrideOrder)` where a positive comparison result takes higher priority.

## Modifiers and previews

A `(Source, Stat, Op)` tuple identifies one modifier slot. Reapplying a single unchanged modifier returns `false`. An amount of 0 removes the modifier for `Flat`, `Percent`, `Multiply`, and `Diminishing`, while 0 remains an active value for `Override`, `Min`, and `Max`. Negative amounts are rejected for `Diminishing`. `GetModifierAmount` returns `null` when a modifier is not registered.

`ApplyModifiers(changes, removeSource)` validates every entry first, removes all modifiers matching `removeSource`, and applies `changes` in one pass. Pass `ReadOnlySpan<StatModifier<int>>.Empty` as the first argument to only remove a source. `CreatePreview(changes, removeSource)` copies base values and modifiers into an independent `StatCollection<int>` and evaluates the same rules without touching the original.

## Connect project data to the Editor

The built-in graph is off by default. If you build your own editor, reference only `Lumera.Stats` and leave `LUMERA_STATS_EDITOR` undefined.

1. In **Project Settings > Player > Other Settings > Scripting Define Symbols**, add `LUMERA_STATS_EDITOR` for the active target and apply the change.
2. After Unity recompiles, open **Tools > Lumera > Stat Graph** and select **Sample · Power System** in the top-left dropdown.
3. Select **Simulation**. Change **Cells** from 4 to 5 and press Enter. **Power** rises from 108 to 120 and **Range** from 72 to 80.

For a project source, create a dedicated Editor-only assembly. Reference `Lumera.Stats` and `Lumera.Stats.Editor` and add `LUMERA_STATS_EDITOR` to its **Define Constraints**. Removing the symbol then excludes both the graph and the source. Keep unrelated editor tools in a separate assembly.

Implement `IStatGraphSource` with a public parameterless constructor. Unity discovers the class through `TypeCache`. Return a frozen registry from `Load()`.

```csharp
using Lumera.Stats;
using Lumera.Stats.Editor;

namespace Example.Editor;

public sealed class FlightStatsSource : IStatGraphSource
{
    public string Name => "Flight unit";

    public StatGraphData Load()
    {
        var registry = new StatRegistry<int>();
        StatKey mass = registry.Register(new StatDef<int> { Id = "mass", Name = "Mass", DefaultValue = 20 });
        StatKey fuel = registry.Register(new StatDef<int> { Id = "fuel", Name = "Fuel burn", DefaultValue = 2 });
        registry.AddScaling(mass, fuel, 5, 1, EStatOperation.Flat);
        registry.Freeze();
        return new StatGraphData<int> { Registry = registry };
    }
}
```

- `Registry` must be frozen and contain at least one stat. Optional `BaseValues` sets starting simulation values by stat ID, and optional `CategoryNames` maps category keys to display labels.
- Select a stat in the sidebar. **View** shows its direct links. **Simulation** also expands the input chain so you can edit source values and watch the result change. Click the highlighted **Inputs** button to return to direct links. **Outputs** traces downstream stats.
- Use the arrow icon to switch between horizontal and vertical layouts. **ID** switches formula labels between display names and stat IDs.
- Click a source link in either mode to edit **Per**, **Amount**, or **Operation**. From **View**, **Apply in Simulation** opens the edited copy. To restore just that rule, click **Use Original** and apply.
- In **Example**, try a source value and a target base value to see the formula for this link alone. **Apply in Simulation** applies the rule and leaves the graph’s input values unchanged.
- In either mode, right-click empty canvas space to create a temporary stat or place a hidden node. From **View**, confirm with **Add in Simulation** to switch to the blue-gray simulation board. Cancel to stay in **View**. Drag a node's `+` port onto another node to create a temporary link. Click its label to edit it or right-click to delete it.
- Original sources stay read-only. Temporary edits apply only if a separate candidate registry validates and freezes cleanly. Switching between **View** and **Simulation** keeps temporary edits. Switching sources, clicking **Reload** or **Reset**, closing the window, or reloading scripts discards them.

## Fractions and multipliers

**Sample · Power System** uses `double`. In Simulation, set **Efficiency** to 0. Edit **Cells → Power**, choose **Multiply**, set **Per** to `1`, and enter `1.3` as the factor. One cell takes Power from 50 to 65. Two cells give 80. Each step on one link adds 30 percentage points. Separate links multiply together.

**Percent** takes a percentage change. Integer sources require whole base values, steps and stored amounts, so their factors use increments of 0.01. Analysis samples the input in steps of one and retains fractional results.
