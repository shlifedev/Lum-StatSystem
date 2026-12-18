---
title: Save and load
description: Persist base values and modifiers by stat ID, then rebuild the collection.
---

A `StatCollection<int>` holds only two kinds of state: base values and modifiers. Final values are always recalculated, so you never need to save them.

:::caution
Save the stat **ID**, not `StatKey.Index`. The index shifts whenever registration order changes.
:::

## Save

```csharp
public sealed record SavedModifier(
    string Source, string StatId, EStatOperation Op, int Amount);

var bases = new Dictionary<string, int>();
foreach (StatKey key in registry.OrderedKeys)
{
    bases[registry.GetDef(key).Id] = hero.GetBase(key);
}

var modifiers = new List<SavedModifier>();
foreach (StatModifier<int> modifier in hero.Modifiers)
{
    string statId = registry.GetDef(modifier.Stat).Id;
    modifiers.Add(
        new SavedModifier(modifier.Source, statId, modifier.Op, modifier.Amount));
}
```

Serialize `bases` and `modifiers` with whatever format your project already uses.

## Load

```csharp
var hero = new StatCollection<int>(registry);

foreach ((string id, int value) in bases)
{
    if (registry.TryGetKey(id, out StatKey key)) // skip stats that no longer exist
    {
        hero.SetBase(key, value);
    }
}

var restored = new List<StatModifier<int>>();
foreach (SavedModifier saved in modifiers)
{
    if (registry.TryGetKey(saved.StatId, out StatKey key))
    {
        restored.Add(new StatModifier<int>
        {
            Source = saved.Source, Stat = key, Op = saved.Op, Amount = saved.Amount
        });
    }
}

hero.ApplyModifiers(restored.ToArray());
```

`hero.Modifiers` yields modifiers in the order they take effect, so re-applying them in the same order restores which `Override` wins.

## Often simpler: save base values only

If your modifiers already come from saved equipment or active buffs, skip saving modifiers altogether. Save only the base values, then re-apply each item and buff after loading:

```csharp
foreach (Item item in equipment)
{
    hero.ApplyModifiers(item.Modifiers); // each item uses its own Source
}
```

Balance changes to items also take effect automatically when an older save loads.
