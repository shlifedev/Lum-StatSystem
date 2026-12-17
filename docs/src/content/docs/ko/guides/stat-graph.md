---
title: 스탯 그래프
description: Unity 편집기에서 스탯 연동을 탐색하고 값을 시뮬레이션하며 프로젝트 데이터를 연결한다.
sidebar:
  order: 2
---

## 내장 예제 살펴보기

1. Unity에서 **Tools > Lumera > Stat Graph**를 연다.
2. 왼쪽 상단 원본 목록에서 **예제 · 동력 장치**를 고른다. **전지 수**(`cells`, 기본 4), **효율**(`efficiency`, 기본 20), **출력**(`power`, 기본 50), **주행 거리**(`range`, 기본 0)가 연결되어 있다.
3. 상단 툴바에서 **시뮬레이션**을 켜면 각 노드에 입력값, 연동별 기여도, 최종값이 실시간으로 표시된다.
4. **전지 수**(`cells`)를 4에서 6으로 바꾸고 Enter를 누른다.

전지가 4개이고 효율이 20%일 때 출력은 **108**(`(50 + 4 × 10) × 1.2`)이고, 출력 3당 2가 더해지는 주행 거리는 **72**(`(108 / 3) × 2`)다. 전지를 6개로 올리면 고정값 합이 110이 되고 효율 +20%를 거쳐 출력은 **132**, 주행 거리는 **88**(`(132 / 3) × 2`)로 바뀐다.

## 연결 추적과 임시 편집

사이드바에서 스탯을 선택하면 직접 연결된 입력과 출력만 모아 보여 주며, **받는 영향**과 **주는 영향** 버튼으로 여러 단계에 걸친 간접 연결을 추적한다. 시뮬레이션 상태에서는 빈 곳을 우클릭해 임시 스탯을 만들고, 노드의 `+` 포트를 다른 노드로 끌어 임시 연동을 추가하며, 점선 위 계수 버튼을 눌러 규칙을 수정한다. 모든 변경은 편집기 창 안에서만 유지되며 **초기화** 버튼으로 처음 불러온 값으로 되돌린다.

## 프로젝트 연결하기

`Lumera.Stats`와 `Lumera.Stats.Editor`를 참조하는 Editor 전용 어셈블리에서 `IStatGraphSource`를 구현하고 공개 무인자 생성자를 둔다. Unity가 `TypeCache`로 공급자를 자동으로 찾는다.

```csharp
using Lumera.Stats;
using Lumera.Stats.Editor;

namespace Game.Editor;

public sealed class MotorStatsSource : IStatGraphSource
{
    public string Name => "모터";

    public StatGraphData Load()
    {
        var registry = new StatRegistry();
        StatKey cells = registry.Register(new StatDef { Id = "cells", Name = "전지 수", DefaultValue = 4 });
        StatKey power = registry.Register(new StatDef { Id = "power", Name = "출력", DefaultValue = 50 });
        registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
        registry.Freeze();

        return new StatGraphData { Registry = registry };
    }
}
```

`Load()`에서는 스탯이 하나 이상 등록된 동결 `Registry`를 반환한다. 시뮬레이션 시작값을 덮어쓰고 싶다면 스탯 ID를 키로 하는 `BaseValues`를, 분류 표시 이름을 바꾸고 싶다면 `CategoryNames`를 선택적으로 채워 넣는다.
