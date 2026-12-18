---
title: 설치
description: Unity 프로젝트에 패키지를 추가하거나 .NET에서 같은 소스를 참조하는 방법입니다.
---

## Unity

**Unity 7000.0** 이상이 필요합니다.

1. **Window > Package Manager**를 엽니다.
2. **+ > Install package from git URL**을 선택하고 아래 주소를 입력합니다.

```text
https://github.com/shlifedev/Lum-StatSystem.git?path=/src
```

로컬에 받아 둔 저장소를 쓰려면 **+ > Install package from disk**를 고르고 `src/package.json`을 선택합니다.

스크립트가 어셈블리 정의(`.asmdef`) 안에 있으면 참조 목록에 `Lumera.Stats`를 넣습니다.

```json title="MyGame.asmdef"
{
    "name": "MyGame",
    "references": ["Lumera.Stats"]
}
```

설정은 여기까지입니다. 런타임만 쓸 때는 별도 심볼이나 씬 오브젝트가 필요 없습니다.

## .NET

런타임은 `UnityEngine`을 쓰지 않아서 서버나 콘솔 도구에서도 같은 소스를 빌드할 수 있습니다. **.NET 10** 대상 프로젝트를 아래처럼 참조합니다.

```xml title="MyGame.Server.csproj"
<ItemGroup>
  <ProjectReference
    Include="path/to/Lum-StatSystem/dotnet/Lumera.Stats/Lumera.Stats.csproj" />
</ItemGroup>
```

## 동작 확인

```csharp
using Lumera.Stats;

var registry = new StatRegistry<int>();
StatKey hp = registry.Register(
    new StatDef<int> { Id = "hp", Name = "Max HP", DefaultValue = 50 });
// 등록을 마치고 계산 순서를 확정합니다. Freeze() 후에 StatCollection을 만듭니다.
registry.Freeze();

int value = new StatCollection<int>(registry).Get(hp); // 50
```

## 선택: Stat Graph 창

에디터 창은 심볼을 넣었을 때만 컴파일됩니다. **Project Settings > Player > Other Settings > Scripting Define Symbols**에 `LUMERA_STATS_EDITOR`를 추가한 뒤 [Stat Graph](../../guides/stat-graph/)를 보세요.
