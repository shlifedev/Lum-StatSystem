# Lumera StatSystem

[Documentation](https://shlifedev.github.io/Lum-StatSystem/) · [한국어](README.ko.md)

Define stat scaling rules once and manage per-instance base values, modifiers, and calculated results. The optional Stat Graph window lets you inspect links and live calculations in Unity.

## Installation

- **Unity 7000.0** — Open Package Manager, choose **Install package from disk**, and select [src/package.json](src/package.json). When installing from a Git URL, append the package subpath `?path=/src`.
- **Assembly definitions** — Reference `Lumera.Stats` for the runtime or your own editor. No scripting define is required for either.
- **.NET 10** — Reference [Lumera.Stats.csproj](dotnet/Lumera.Stats/Lumera.Stats.csproj) to build the same [runtime source](src/Runtime) used by Unity.

## Enable Stat Graph (optional)

Unity skips `Lumera.Stats.Editor` by default. Check the active target in **File > Build Profiles** and select the same platform in **Project Settings > Player**. Symbols are platform-specific. Under **Other Settings > Scripting Define Symbols**, add `LUMERA_STATS_EDITOR` and click **Apply**. After recompilation, open **Tools > Lumera > Stat Graph** and select **Sample · Power System**.

To [connect your own data](src/Documentation~/index.md#connect-project-data-to-the-editor), put the source in an Editor-only assembly with the same define constraint. Remove the symbol to disable the window and its sources together.

## Quick example

```csharp
using Lumera.Stats;

var registry = new StatRegistry();
StatKey cells = registry.Register(new StatDef { Id = "cells", Name = "Cells", DefaultValue = 4 });
StatKey power = registry.Register(new StatDef { Id = "power", Name = "Power", DefaultValue = 50 });
registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
registry.Freeze();

var values = new StatCollection(registry);
StatModifier[] upgrades =
[
    new StatModifier { Source = "motor", Stat = power, Op = EStatOperation.Multiply, Amount = 20 }
];
int current = values.Get(power);
int projected = values.CreatePreview(upgrades).Get(power);
values.ApplyModifiers(upgrades);
StatBreakdown detail = values.GetBreakdown(power);
```

Four cells contribute 40 flat power, so `current` is **90**. Applying the 20% multiplier raises `projected` and `detail.FinalValue` to **108**. Create one `StatCollection` per instance and share the frozen `StatRegistry`.

## Documentation

- [Unity package guide](src/Documentation~/index.md) — Evaluation order, modifiers, source removal, and Editor graph integration.
- [Built-in sample](src/Editor/SampleStatGraphSource.cs) — Sample `IStatGraphSource` with cells, efficiency, power, and range.
- [Documentation site](docs/) — Run `npm ci` and `npm run dev` in `docs/`. Open `/` for English or `/ko/` for Korean.
