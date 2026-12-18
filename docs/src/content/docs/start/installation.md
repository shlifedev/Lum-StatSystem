---
title: Installation
description: Add Lumera StatSystem to a Unity project or reference the same source from .NET.
---

## Unity

Requires **Unity 7000.0** or later.

1. Open **Window > Package Manager**.
2. Choose **+ > Install package from git URL** and enter:

```text
https://github.com/shlifedev/Lum-StatSystem.git?path=/src
```

Working from a local clone instead? Choose **+ > Install package from disk** and select `src/package.json`.

If your scripts use an assembly definition (`.asmdef`), add `Lumera.Stats` to its references:

```json title="MyGame.asmdef"
{
    "name": "MyGame",
    "references": ["Lumera.Stats"]
}
```

That is all you need. The runtime requires no scripting define symbol and no scene object.

## .NET

The runtime has no Unity dependency, so a server or console tool can build the same source. Reference the project (targets **.NET 10**):

```xml title="MyGame.Server.csproj"
<ItemGroup>
  <ProjectReference
    Include="path/to/Lum-StatSystem/dotnet/Lumera.Stats/Lumera.Stats.csproj" />
</ItemGroup>
```

## Check that it works

```csharp
using Lumera.Stats;

var registry = new StatRegistry<int>();
StatKey hp = registry.Register(
    new StatDef<int> { Id = "hp", Name = "Max HP", DefaultValue = 50 });
// Lock the registry and fix evaluation order before creating a StatCollection<int>.
registry.Freeze();

int value = new StatCollection<int>(registry).Get(hp); // 50
```

## Optional: Stat Graph window

The Editor window is compiled only when enabled. Add `LUMERA_STATS_EDITOR` to **Project Settings > Player > Other Settings > Scripting Define Symbols**, then see [Stat Graph](../../guides/stat-graph/).
