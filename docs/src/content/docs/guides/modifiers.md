---
title: Modifiers
description: Preview a motor upgrade, apply it, inspect the breakdown, and remove it by source.
sidebar:
  order: 1
---

## Preview an upgrade

Continue with `motor` from [Quick start](../../), where 4 cells give **90** power (50 base plus 40 flat scaling). Suppose a coil upgrade adds a 20% multiplier. Call `CreatePreview` to check the projected output on an independent copy before changing `motor`.

```csharp
StatModifier[] coil =
[
    new StatModifier
    {
        Source = "coil",
        Stat = power,
        Op = EStatOperation.Multiply,
        Amount = 20
    }
];

int projected = motor.CreatePreview(coil).Get(power); // 108
int current = motor.Get(power); // 90
```

Lumera StatSystem evaluates operations in fixed order — `Flat`, `Percent`, `Multiply`, `Diminishing`, `Override`, then `Min` and `Max`. Because flat scaling runs before multiplication, `(50 + 40) × 1.2` gives **108**. `CreatePreview` copies base values and modifiers into a separate `StatCollection`, leaving `motor` at **90**.

## Apply and inspect the breakdown

Apply the upgrade to `motor` and call `GetBreakdown` to inspect each stage and contributor.

```csharp
motor.ApplyModifiers(coil);
StatBreakdown detail = motor.GetBreakdown(power);
// detail.BaseValue is 50, detail.AfterFlat is 90, detail.FinalValue is 108
```

`detail.Contributions` records both the `"cells"` scaling (+40) and the `"coil"` modifier (×1.2). `GetBreakdown` refreshes the cache if needed, then traces the requested stat. Later changes leave this snapshot intact.

## Replace or remove by source

Each `(Source, Stat, Op)` tuple identifies one modifier slot. Pass `removeSource` to clear every modifier from that source before applying replacements in one call, or pass an empty span to remove it altogether.

```csharp
motor.ApplyModifiers(System.ReadOnlySpan<StatModifier>.Empty, "coil");
int restored = motor.Get(power); // 90
int? active = motor.GetModifier("coil", power, EStatOperation.Multiply); // null
```

Removing `"coil"` returns `motor` to **90**, and `GetModifier` returns `null`. Setting `Amount` to `0` also removes a modifier for `Flat`, `Percent`, `Multiply`, and `Diminishing`, while `0` remains an active value for `Override`, `Min`, and `Max`.
