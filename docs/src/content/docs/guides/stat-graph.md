---
title: Stat Graph
description: Enable the optional Unity Editor window, test values in Simulation mode, and connect your own stats.
---

Stat Graph is a Unity Editor window that draws a `StatRegistry<TValue>` as a node graph so you can inspect links and test values without entering Play mode.

[Try the live demo](https://shlifedev.github.io/Lum-StatSystem/demo/?lang=en) to explore the built-in sample and six game examples without installing Unity. Refreshing the page clears your edits.

![The Stat Graph window in Simulation mode with the built-in sample source. Cells 4 and Efficiency 20 feed Power, which evaluates to 108 and feeds Range, final 72.](../../../assets/stat-graph-window.svg)

*Illustration of the window with the built-in sample.*

1. Pick which registry to display from the source dropdown at the top left.
2. Choose **View** to inspect the source. Select **Simulation** to try temporary changes on a blue-gray board.
3. Enter a base value directly or click −/+ to update every dependent stat right away.
4. Each link label shows the scaling rule (`+2 per 3` means `amount` +2 per `per` 3).
5. The formula above a node shows how it reached its current value.

## Explore the web demo

Pick a source at the top left, then select **Simulation**. The six game examples are unofficial models of selected mechanics. Starting values are illustrative. The stat names stay in the source language. Switch on **ID** to see English identifiers in formulas.

- **MapleStory** — Raise `level` from 240 to 241. The sample spends the remaining [Hyper Stat points](https://maplestory.nexon.com/Guide/N23GameInformation/Articles/386) on Arcane Force, crossing a [field damage threshold](https://maplestory.nexon.com/Guide/N23GameInformation/Articles/396).
- **WoW Classic** — Switch `sword` from 0 to 1 to compare [Arcanite Reaper](https://www.wowhead.com/classic/item=12784/arcanite-reaper) with [Obsidian Edged Blade](https://www.wowhead.com/classic/item=18822/obsidian-edged-blade). Divide the displayed `hit100` and `dps100` values by 100.
- **Elin** — Set `level` to 24, 25, and 26 to see where the level contribution to [HP and MP](https://ylvapedia.wiki/wiki/Elin%3ACode_Analysis/Basics/ja) stops increasing.
- **Diablo II** — Raise `dexterity` from 149 to 150 to reach the 75% block cap at level 85, or raise `fcr` from 74 to 75 (and 125) to cross Paladin [25 FPS casting breakpoints](https://maxroll.gg/d2/resources/breakpoints-animations) alongside [damage and chance-to-hit](https://maxroll.gg/d2/resources/damage-calculation) rules.
- **Path of Exile 1** — Compare adding 40 to `incDamage` (`Percent`, additive) against `moreSupport1` (`Multiply`, multiplicative) using PoE 1 [modifiers](https://www.poewiki.net/wiki/Modifier), and test how `incomingPhys` changes `5×` [armour](https://www.poewiki.net/wiki/Armour) reduction and `^0.9` [evasion](https://www.poewiki.net/wiki/Evasion).
- **Path of Exile 2** — Move `distance` from 2 to 9 m to apply the 90% [accuracy](https://www.poe2wiki.net/wiki/Accuracy) falloff, compare `10×` [armour](https://www.poe2wiki.net/wiki/Armour) mitigation at the same 15,000 armour and 3,000 hit against PoE 1 (33% vs 50%), and inspect streamlined attributes and [evasion](https://www.poe2wiki.net/wiki/Evasion).

## Enable the window

The window is not compiled by default.

1. Open **Project Settings > Player > Other Settings > Scripting Define Symbols**.
2. Add `LUMERA_STATS_EDITOR` and apply.
3. After Unity recompiles, open **Tools > Lumera > Stat Graph**.

Remove the symbol to exclude the window from your project again.

## Try it

1. Pick **Sample · Power System** in the source dropdown.
2. Click **Simulation**.
3. Change **Cells** from 4 to 5 and press Enter.

**Power** goes from 108 to 120, and **Range** goes from 72 to 80.

A few more things you can do in the window:

- Click any existing link in either mode to change **Per**, **Amount**, or **Operation**. From **View**, **Apply in Simulation** switches to the edited copy. To revert just that rule, click **Use Original** and apply.
- In **Example**, try a source value and a target base value to see the formula for this link alone. **Apply in Simulation** applies the rule and leaves the graph’s input values unchanged.
- In either mode, right-click the empty board and select **New Temporary Stat** or **Add Node**. From **View**, confirm with **Add in Simulation** to switch modes. Cancel to stay in **View**.
- In **Simulation**, drag a node's `+` port onto another node to add a temporary link.
- Select a stat in the sidebar. **View** shows its direct links. **Simulation** also expands the input chain so you can edit source values and watch the result change. Click the highlighted **Inputs** button to return to direct links. **Outputs** traces downstream stats.
- Click the sidebar icon to hide or show the list. Click a category name to fold its rows. Searching also finds hidden stats.
- Switch between **Overview** and **Groups** above the list. The icon beside a category opens that group.
- Click **ID** to use stat IDs in formulas. Click again to show names. The next three icons show evaluation order, switch layout direction, and arrange nodes.
- Click a solid scaling link or its label to edit the rule in Simulation. Dashed lines mark temporary links.

Switching between **View** and **Simulation** keeps your temporary edits. Your source data stays read-only, and **Reset** (Reset Simulation), **Reload**, switching sources, or closing the window discards temporary changes.

## Compare growth curves

Select **Cells** in **Simulation**, click the chart icon for **Analysis**, and choose **Cells → Power**. Change **Amount**. **Growth Curve** plots the final Power at each base value of Cells. **Marginal Gain** shows how much Power changes with each additional cell. Enable **Compare with original** to evaluate both sets of rules with identical values for all other inputs. Temporary stats have no original to compare against.

Set a range of up to 512 steps. Drag the chart or slider to change the simulation input. Press **G** to return to **Nodes** with the edited values and rules. The source data stays unchanged.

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
        StatRegistry<int> registry = GameStats.CreateRegistry(); // your setup code, frozen
        return new StatGraphData<int>
        {
            Registry = registry,
            // Optional: starting values for Simulation, by stat ID.
            BaseValues = new Dictionary<string, int> { ["str"] = 14 },
            // Optional: display names for StatDef<int>.Category values.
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

## Fractions and multipliers

**Sample · Power System** uses `double`. In Simulation, set **Efficiency** to 0. Edit **Cells → Power**, choose **Multiply**, set **Per** to `1`, and enter `1.3` as the factor. One cell takes Power from 50 to 65. Two cells give 80. Each step on one link adds 30 percentage points. Separate links multiply together.

**Percent** takes a percentage change. Integer sources require whole base values, steps and stored amounts, so their factors use increments of 0.01. Analysis samples the input in steps of one and retains fractional results.
