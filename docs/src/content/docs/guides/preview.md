---
title: Preview and breakdown
description: Compare stats before applying modifiers with CreatePreview, and inspect calculation stages with GetBreakdown.
---

## Preview

`CreatePreview` takes the same arguments as `ApplyModifiers`, but applies them to an independent copy. The original collection stays unchanged.

```csharp
var hero = new StatCollection<int>(registry);
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 15 },
]);
hero.Get(atk);    // 40

StatModifier<int>[] axe =
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 19 },
    new StatModifier<int> { Source = "weapon", Stat = str, Amount = 2 },
];

StatCollection<int> preview = hero.CreatePreview(axe, removeSource: "weapon");
preview.Get(atk); // 48
hero.Get(atk);    // 40 (unchanged)
```

![The hero node shows weapon atk +15, Strength 10, and Attack 40. An arrow labeled CreatePreview points to a dashed preview node with weapon atk +19 and str +2, Strength 12, and Attack 48.](../../../assets/diagram-preview.svg)

Since the preview is a full `StatCollection<int>`, linked stats update too. You can build an item comparison tooltip in one loop:

```csharp
foreach (StatKey key in registry.OrderedKeys)
{
    int before = hero.Get(key);
    int after = preview.Get(key);
    if (before != after)
    {
        string name = registry.GetDef(key).Name;
        Console.WriteLine($"{name} {before} → {after} ({after - before:+0;-0})");
    }
}
// Attack 40 → 48 (+8)
// Strength 10 → 12 (+2)
```

To preview unequipping an item, pass an empty modifier list: `hero.CreatePreview([], removeSource: "weapon")`.

## Breakdown

`GetBreakdown` records every scaling rule, modifier, and stage behind a stat's final value.

```csharp
StatBreakdown<int> detail = hero.GetBreakdown(atk);
string text = StatText.FormatBreakdown(detail, "\n");
```

For the [four-modifier example](../modifiers/#the-order), `text` produces:

```text
Base 5
Strength +20, sword +15 → 40
ring +25%, war-cry +25% → 60
berserk ×1.2 → 72
```

If you want to build your own UI instead of using the formatted string, read the fields directly:

| Member | Value in the example |
| --- | --- |
| `BaseValue` | `5` |
| `AfterFlat` | `40` |
| `AfterPercent` | `60` |
| `AfterMultiply`, `AfterDiminishing` | `72` |
| `OverrideValue` | `null` |
| `MinValue`, `MaxValue` | effective bounds applied |
| `FinalValue` | `72` |
| `Contributions` | one entry per input (see below) |

```csharp
foreach (StatContribution entry in detail.Contributions)
{
    // entry.Source     "str" (stat ID) for a scaling rule, "sword" for a modifier
    // entry.IsScaling  true for a scaling rule, false for a modifier
    // entry.Op, entry.Amount
}
```

A breakdown is a snapshot. Later changes to the collection do not update it.

## Translate the labels

Stat names come from your `StatDef<int>`. You can override the built-in stage labels with `StatTextLabels`:

```csharp
var labels = new StatTextLabels
{
    Base = "기본", Clamped = "제한", Min = "최소", Max = "최대"
};
StatText.FormatBreakdown(detail, "\n", labels);    // 기본 5 ...
StatText.FormatAmount(EStatOperation.Percent, 25); // "+25%"
```
