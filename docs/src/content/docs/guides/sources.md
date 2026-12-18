---
title: Equipment and buffs
description: Add, replace, and remove modifiers by source with ApplyModifiers.
---

Every modifier carries a `Source` string. Equipping, swapping, and removing all go through `ApplyModifiers`:

```csharp
bool changed = collection.ApplyModifiers(modifiers, removeSource: null);
```

If `removeSource` is given, all modifiers from that source are removed before `modifiers` are applied.

## Equip

```csharp
var hero = new StatCollection<int>(registry); // atk 25
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 15 },
]);
hero.Get(atk); // 40
```

## Add a buff

```csharp
var warCry = new StatModifier<int>
{
    Source = "war-cry", Stat = atk, Op = EStatOperation.Percent, Amount = 25
};
hero.ApplyModifiers([warCry]);
hero.Get(atk); // 50
```

## Swap

Pass the old source as `removeSource` to remove the previous modifiers and apply the new ones in one call.

```csharp
StatModifier<int>[] axe =
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 19 },
    new StatModifier<int> { Source = "weapon", Stat = str, Amount = 2 },
];
hero.ApplyModifiers(axe, removeSource: "weapon");
hero.Get(atk); // 60 = (5 + 12 × 2 + 19) × 1.25
```

![Two modifier tables. Before: weapon atk Flat +15 (removed) and war-cry atk Percent +25, giving Attack 50. After: weapon atk Flat +19 and weapon str Flat +2 (added) with the same war-cry row, giving Attack 60.](../../../assets/diagram-sources.svg)

## Remove

Pass an empty modifier list with `removeSource`:

```csharp
hero.ApplyModifiers([], removeSource: "war-cry");
hero.Get(atk); // 48
```

## Rules worth knowing

- Each `(Source, Stat, Op)` combination has a single slot. Applying a new value to the same slot replaces the old one instead of stacking. If a character wears two rings, give them different sources such as `"ring:left"` and `"ring:right"`.
- Setting `Amount` to `0` removes a `Flat`, `Percent`, `Multiply`, or `Diminishing` slot. For `Override`, `Min`, and `Max`, `0` stays as an active value.
- All modifiers in the call are validated before anything changes. If one is invalid, `ApplyModifiers` throws and leaves the collection untouched.
- `ApplyModifiers` returns `true` only when a modifier was added, changed, or removed. Re-applying the same amount returns `false`, so you can skip refreshing the UI.

```csharp
if (hero.ApplyModifiers(buff))
{
    RefreshStatPanel();
}
```

## Inspect

```csharp
// 19, or null when the slot is empty
int? bonus = hero.GetModifierAmount("weapon", atk, EStatOperation.Flat);

// Every active modifier
foreach (StatModifier<int> modifier in hero.Modifiers)
{
    // modifier.Source, modifier.Stat, modifier.Op, modifier.Amount
}
```
