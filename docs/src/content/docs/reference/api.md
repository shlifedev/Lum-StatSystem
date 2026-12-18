---
title: API at a glance
description: Public types, members, call costs, and exceptions in Lumera.Stats.
---

Runtime types live in `Lumera.Stats`. Editor types live in `Lumera.Stats.Editor`.

## StatRegistry

Shared across collections; read-only after `Freeze`.

| Member | What it does |
| --- | --- |
| `new StatRegistry<TValue>(overrideOrder = null)` | Optional comparison of source names to rank `Override` modifiers. |
| `StatRegistry<TValue>.Create<TMath>(overrideOrder = null)` | Supplies arithmetic for a custom type. |
| `CreateMutableEmpty()` | Creates an empty registry with the same math and override precedence. |
| `IsValidModifier(op, amount)`, `IsNeutralModifier(op, amount)` | Check validity and whether an amount removes a modifier. |
| `Register(StatDef<TValue>)` → `StatKey` | Registers a stat definition. |
| `AddScaling(source, target, per, amount, op)` | Adds a scaling rule between two stats. |
| `AddFormula(target, inputs, evaluate, name = null)` | Registers one formula per target. Pass a tuple of two to four keys or a variable-length span. |
| `Freeze()` | Locks the registry and computes evaluation order. Throws on a cycle. |
| `IsFrozen`, `Count` | Whether the registry is frozen, and the number of registered stats. |
| `GetKey(id)`, `TryGetKey(id, out key)` | Looks up a `StatKey` by string ID. |
| `GetDef(key)` | Returns the `StatDef<TValue>` for a key. |
| `OrderedKeys` | All keys in display order (`Order`, then `Id`). |
| `Scalings` | All scaling rules in registration order. |
| `Formulas`, `Dependencies` | Registered formulas and the source → target pairs for all scaling rules and formula inputs. |
| `EvalOrder`, `GetKeyAt(index)` | Evaluation order as indices, and index-to-key lookup. |

## StatCollection

Create one per character, item, or unit.

| Member | What it does |
| --- | --- |
| `new StatCollection<TValue>(registry)` | Initializes every stat to its `DefaultValue`. |
| `Get(key)` → `TValue` | Returns the final value. |
| `GetBase(key)`, `SetBase(key, value)` | Gets or sets the base value. |
| `ApplyModifiers(modifiers, removeSource = null)` → `bool` | Removes `removeSource`, then applies modifiers. Returns `true` if anything changed. |
| `GetModifierAmount(source, key, op)` → `TValue?` | Returns the amount in one slot, or `null` if empty. |
| `Modifiers` | Enumerates every active modifier. |
| `CreatePreview(modifiers, removeSource = null)` | Returns an independent copy with the changes applied. |
| `GetBreakdown(key)` → `StatBreakdown<TValue>` | Returns the calculation stages and contributions for one stat. |

## Data types

| Type | Members |
| --- | --- |
| `StatDef<TValue>` | `Id`, `Name`, `Category`, `DefaultValue`, `MinValue`, `MaxValue`, `Order` |
| `StatModifier<TValue>` | `Source`, `Stat`, `Op`, `Amount` |
| `StatScalingRule<TValue>` | `Source`, `Target`, `Per`, `Amount`, `Op`, `GetAmount(sourceValue)` |
| `StatFormula<TValue>` | `Target`, `Inputs`, `Name`, `Evaluate` |
| `EStatOperation` | `Flat`, `Percent`, `Multiply`, `Diminishing`, `Override`, `Min`, `Max` |
| `StatBreakdown<TValue>` | `BaseValue`, `FormulaValue`, `AfterFlat`, `AfterPercent`, `AfterMultiply`, `AfterDiminishing`, `OverrideValue`, `MinValue`, `MaxValue`, `FinalValue`, `IsClamped`, `Contributions` |
| `StatContribution` | `Source`, `IsScaling`, `Op`, `Amount` |
| `StatText` | `FormatAmount`, `FormatBreakdown`, `GetOperationName` |
| `StatTextLabels` | `ShouldUseStatIds`, `Base`, `Clamped`, `DiminishingCoefficient`, `Min`, `Max` |

## What it costs

| Call | Cost |
| --- | --- |
| `SetBase`, `ApplyModifiers` | Mark changed stats for the next `Get` or `GetBreakdown`. |
| `Get` | The first read evaluates all stats. After changes, a single scan of the evaluation order recalculates only affected stats. Unchanged reads return a cached `TValue`. |
| `GetBreakdown`, `CreatePreview` | Allocate objects. Use them for tooltips and menus rather than every frame. |

Base and final values use `TValue`. `GetAmount` and breakdown stages expose the working value as `IFormattable`, preserving `Int128` for integers and `double` for floats and doubles. Inactive links return `null`.

## Errors

| Situation | Exception |
| --- | --- |
| Empty or duplicate ID, `MaxValue` below `MinValue`, `per` ≤ 0, self-scaling, cycle on `Freeze` | `InvalidDataException` |
| `Register`, `AddScaling`, or `AddFormula` after `Freeze`, or creating a collection from an unfrozen registry | `InvalidOperationException` |
| Key from another registry, empty `Source` | `ArgumentException` |
| Negative `Diminishing` amount in a modifier (`InvalidDataException` when passed to `AddScaling`) | `ArgumentOutOfRangeException` |
| `GetKey` with an unknown ID | `InvalidDataException` |
