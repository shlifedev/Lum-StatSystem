---
title: Stat Graph
description: Unity 에디터 창을 켜서 Sandbox 모드로 값을 시험하고, 게임 스탯을 연결하는 방법입니다.
---

Stat Graph는 `StatRegistry`를 노드 그래프로 그려 주는 Unity 에디터 창입니다. Play 모드에 들어가지 않고도 연동 관계를 보고 값을 바꿔 볼 수 있습니다.

![내장 샘플을 Sandbox 모드로 연 Stat Graph 창입니다. Cells 4와 Efficiency 20이 Power로 이어지며, Power의 최종값 108이 Range(최종값 72)로 이어집니다.](../../../../assets/stat-graph-window.svg)

*내장 샘플을 연 Stat Graph 창의 구성입니다.*

1. 왼쪽 위 드롭다운에서 그래프에 띄울 데이터 소스를 고릅니다.
2. **Original**은 읽기 전용 원본을 보여 주고, **Sandbox**에서는 기본값을 바꾸거나 임시 스탯·연결을 만듭니다.
3. 숫자를 직접 입력하거나 −/+ 버튼으로 기본값을 바꿉니다. 연결된 스탯이 바로 갱신됩니다.
4. 연결선 위의 라벨이 연동 규칙입니다. `+2 per 3`은 `per`(3)마다 `amount`(+2)를 적용한다는 뜻입니다.
5. 노드 위 수식은 아래 스탯이 지금 값이 된 계산 과정을 보여 줍니다.

## 창 켜기

기본 설정에서는 Stat Graph 창이 컴파일되지 않습니다.

1. **Project Settings > Player > Other Settings > Scripting Define Symbols**를 엽니다.
2. `LUMERA_STATS_EDITOR`를 추가하고 적용합니다.
3. 재컴파일이 끝나면 **Tools > Lumera > Stat Graph**를 엽니다.

이 심볼을 지우면 창도 프로젝트에서 다시 빠집니다.

## 써 보기

1. 데이터 소스 드롭다운에서 **Sample · Power System**을 고릅니다.
2. **Sandbox**를 누릅니다.
3. **Cells**를 4에서 5로 바꾸고 Enter를 누릅니다.

**Power**가 108에서 120으로, **Range**가 72에서 80으로 바뀝니다.

창 안에서 자주 쓰는 조작입니다.

- 어느 모드에서든 기존 연결을 클릭해 **Per**, **Amount**, **Operation**을 고칩니다. **Original**에서 **Apply in Sandbox**를 누르면 수정한 사본이 열리고, 그 규칙만 되돌리려면 **Use Original**을 누른 뒤 적용합니다.
- **Example**에서 입력 스탯과 대상 기본값을 바꾸면 이 연결 하나의 계산식이 갱신됩니다. **Apply in Sandbox**를 눌러도 그래프에는 규칙만 반영되며 예시 입력값은 반영되지 않습니다.
- **Sandbox**에서 빈 공간을 우클릭하면 임시 스탯을 추가합니다.
- **Sandbox**에서 노드의 `+` 포트를 다른 노드로 끌면 임시 연결이 생깁니다.
- 왼쪽 목록에서 스탯을 누르면 직접 연결된 스탯만 모아서 보여 줍니다. **Inputs**와 **Outputs**를 누르면 그 너머 연결까지 따라갑니다.
- **Order**를 누르면 계산 순서 목록이 열립니다.
- **→ Horizontal**(또는 **↓ Vertical**) 버튼을 누르면 배치 방향이 바뀝니다. 버튼에는 현재 방향이 표시됩니다.

**Original**과 **Sandbox**를 오가도 임시로 바꾼 내용은 그대로 남습니다. 원본 데이터는 읽기 전용이며, **Reset**(Reset Sandbox), **Reload**, 데이터 소스 전환, 창 닫기를 하면 실험 내용이 모두 사라집니다.

## 내 스탯 연결하기

`IStatGraphSource`를 구현해서 동결된 레지스트리를 돌려주면 창이 알아서 클래스를 찾습니다.

```csharp
using System.Collections.Generic;
using Lumera.Stats;
using Lumera.Stats.Editor;

public sealed class HeroStatsSource : IStatGraphSource
{
    public string Name => "Hero";

    public StatGraphData Load()
    {
        StatRegistry registry = GameStats.CreateRegistry(); // 게임용 동결 레지스트리
        return new StatGraphData
        {
            Registry = registry,
            // 선택: Sandbox의 시작 기본값 (스탯 ID 기준)
            BaseValues = new Dictionary<string, int> { ["str"] = 14 },
            // 선택: StatDef.Category 값의 표시 이름
            CategoryNames = new Dictionary<string, string> { ["combat"] = "전투" },
        };
    }
}
```

아래 세 가지만 맞추면 됩니다.

- 매개변수 없는 생성자가 있는 `public` 클래스여야 합니다.
- `Lumera.Stats`와 `Lumera.Stats.Editor`를 참조하는 **Editor 전용** 어셈블리에 넣어야 합니다.
- 창이 꺼질 때 데이터 소스도 같이 빠지도록 같은 심볼 조건을 겁니다.

```json title="MyGame.Stats.Editor.asmdef"
{
    "name": "MyGame.Stats.Editor",
    "references": ["Lumera.Stats", "Lumera.Stats.Editor", "MyGame"],
    "includePlatforms": ["Editor"],
    "defineConstraints": ["LUMERA_STATS_EDITOR"]
}
```

레지스트리는 게임 런타임에서 쓰는 것과 같은 코드로 만드세요. 그래야 그래프가 실제 규칙과 어긋나지 않습니다.
