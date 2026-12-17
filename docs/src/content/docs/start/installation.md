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

Working from a local clone instead? Choose **Install package from disk** and select `src/package.json`.

If your scripts live in an assembly definition, add `Lumera.Stats` to its references:

```json title="MyGame.asmdef"
{
    "name": "MyGame",
    "references": ["Lumera.Stats"]
}
```

That is the whole setup. The runtime needs no scripting define and no scene object.

## .NET

The runtime has no engine dependency, so a server or a console tool can build the exact same source. Reference the project (targets **.NET 10**):

```xml title="MyGame.Server.csproj"
<ItemGroup>
  <ProjectReference Include="path/to/Lum-StatSystem/dotnet/Lumera.Stats/Lumera.Stats.csproj" />
</ItemGroup>
```

## Check that it works

```csharp
using Lumera.Stats;

var registry = new StatRegistry();
StatKey hp = registry.Register(new StatDef { Id = "hp", Name = "Max HP", DefaultValue = 50 });
registry.Freeze();

int value = new StatCollection(registry).Get(hp); // 50
```

## Optional: Stat Graph window

The Editor window is compiled only when you ask for it. Add `LUMERA_STATS_EDITOR` to **Project Settings > Player > Scripting Define Symbols**, then follow [Stat Graph](/guides/stat-graph/).
