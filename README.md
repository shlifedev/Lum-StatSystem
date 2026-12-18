[![Stat Graph showing how Cells adds 10 Power per cell and Efficiency adds 1% per point.](docs/src/assets/stat-graph-power.png)](https://shlifedev.github.io/Lum-StatSystem/demo/?lang=en)

# Lumera StatSystem

**[Try the live demo](https://shlifedev.github.io/Lum-StatSystem/demo/?lang=en)** · [한국어](README.ko.md) · [Documentation](https://shlifedev.github.io/Lum-StatSystem/)

## Overview

Lumera StatSystem is a C# library for Unity and .NET. Define how stats affect one another once in a `StatRegistry<TValue>`, then give each character or item its own `StatCollection<TValue>` for base values and modifiers.

Choose `int`, `float`, or `double` once per registry. [Compare the same calculation across types](https://shlifedev.github.io/Lum-StatSystem/guides/numbers/).

In the graph above, **Power** starts at 50. Each cell adds 10, and **Efficiency** increases the total by 20%.

In the demo, change **Cells** from 4 to 5. **Power** rises from 108 to 120 and **Range** from 72 to 80. Press **G** to explore the growth curve and marginal gain. The demo runs the same C# library in your browser.

## Installation

### Unity 7000.0 or later

1. Open **Window > Package Manager**.
2. Choose **+ > Install package from git URL** and paste the URL below.

```text
https://github.com/shlifedev/Lum-StatSystem.git?path=/src
```

For a local clone, choose **Install package from disk** and select [src/package.json](src/package.json). If your scripts use an assembly definition (`.asmdef`), add `Lumera.Stats` to its references.

#### Optional Stat Graph window

Add `LUMERA_STATS_EDITOR` to **Project Settings > Player > Other Settings > Scripting Define Symbols** for your active platform and click **Apply**. After Unity recompiles, open **Tools > Lumera > Stat Graph**. The runtime works without this symbol.

### .NET 10

Clone the repository and reference [Lumera.Stats.csproj](dotnet/Lumera.Stats/Lumera.Stats.csproj) from your project. The runtime uses the same C# source as the Unity package and has no `UnityEngine` dependency.

## Documentation

[English documentation](https://shlifedev.github.io/Lum-StatSystem/) · [한국어 문서](https://shlifedev.github.io/Lum-StatSystem/ko/)

- [Quick start](https://shlifedev.github.io/Lum-StatSystem/start/quick-start/) — Link Strength to Attack and read the result.
- [Modifiers](https://shlifedev.github.io/Lum-StatSystem/guides/modifiers/) — See how the seven operations combine and when each one runs.
- [Previews and breakdowns](https://shlifedev.github.io/Lum-StatSystem/guides/preview/) — Preview an equipment swap and trace the final value.
- [Stat Graph](https://shlifedev.github.io/Lum-StatSystem/guides/stat-graph/) — Explore the [built-in sample](src/Editor/SampleStatGraphSource.cs) or connect your own data.
- [API reference](https://shlifedev.github.io/Lum-StatSystem/reference/api/) — Look up types, methods, and parameters.
