---
title: Stat Graph
description: Enable the optional Unity Editor window, test values in Sandbox mode, and connect your own stats.
---

Stat Graph is a Unity Editor window that draws a `StatRegistry` as a node graph so you can inspect links and test values without entering Play mode.

![The Stat Graph window in Sandbox mode with the built-in sample source. Cells 4 and Efficiency 20 feed Power, which evaluates to 108 and feeds Range, final 72.](../../../assets/stat-graph-window.svg)

*Illustration of the window with the built-in sample.*

1. Pick which registry to display from the source dropdown at the top left.
2. Switch between **Original** (read-only view of your source) and **Sandbox** (editable base values and temporary stats or links).
3. Enter a base value directly or click −/+ to update every dependent stat right away.
4. Each link label shows the scaling rule (`+2 per 3` means `amount` +2 per `per` 3).
5. The formula above a node shows how it reached its current value.

## Enable the window

The window is not compiled by default.

1. Open **Project Settings > Player > Other Settings > Scripting Define Symbols**.
2. Add `LUMERA_STATS_EDITOR` and apply.
3. After Unity recompiles, open **Tools > Lumera > Stat Graph**.

Remove the symbol to exclude the window from your project again.

## Try it

1. Pick **Sample · Power System** in the source dropdown.
2. Click **Sandbox**.
3. Change **Cells** from 4 to 5 and press Enter.

**Power** goes from 108 to 120, and **Range** goes from 72 to 80.

A few more things you can do in the window:

- Click any existing link in either mode to change **Per**, **Amount**, or **Operation**. From **Original**, **Apply in Sandbox** switches to the edited copy. To revert just that rule, click **Use Original** and apply.
- In **Example**, try a source value and a target base value to see the formula for this link alone. **Apply in Sandbox** applies the rule and leaves the graph’s input values unchanged.
- In **Sandbox**, right-click empty space to add a temporary stat.
- In **Sandbox**, drag a node's `+` port onto another node to add a temporary link.
- Click a stat in the sidebar to show only its direct links, then use **Inputs** or **Outputs** to follow the chain further.
- Click **Order** to see the evaluation order.
- Click **→ Horizontal** (or **↓ Vertical**) to toggle the layout direction. The button displays the active direction.

Switching between **Original** and **Sandbox** keeps your temporary edits. Your source data stays read-only, and **Reset** (Reset Sandbox), **Reload**, switching sources, or closing the window discards temporary changes.

## Show your own stats

Implement `IStatGraphSource` and return a frozen registry. The window discovers your class automatically.

```csharp
using System.Collections.Generic;
using Lumera.Stats;
using Lumera.Stats.Editor;

public sealed class HeroStatsSource : IStatGraphSource
{
    public string Name => "Hero";

    public StatGraphData Load()
    {
        StatRegistry registry = GameStats.CreateRegistry(); // your setup code, frozen
        return new StatGraphData
        {
            Registry = registry,
            // Optional: starting values for Sandbox, by stat ID.
            BaseValues = new Dictionary<string, int> { ["str"] = 14 },
            // Optional: display names for StatDef.Category values.
            CategoryNames = new Dictionary<string, string> { ["combat"] = "Combat" },
        };
    }
}
```

Requirements:

- A `public` class with a parameterless constructor.
- Place it in an **Editor-only** assembly that references `Lumera.Stats` and `Lumera.Stats.Editor`.
- Add the same define constraint so the source is excluded whenever the window is disabled:

```json title="MyGame.Stats.Editor.asmdef"
{
    "name": "MyGame.Stats.Editor",
    "references": ["Lumera.Stats", "Lumera.Stats.Editor", "MyGame"],
    "includePlatforms": ["Editor"],
    "defineConstraints": ["LUMERA_STATS_EDITOR"]
}
```

Build the registry with the same code your game runs so the graph stays in sync with your actual rules.
