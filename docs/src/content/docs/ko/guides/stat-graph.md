---
title: Stat Graph
description: Unity 에디터 창을 켜서 시뮬레이션 모드로 값을 시험하고, 게임 스탯을 연결하는 방법입니다.
---

Stat Graph는 `StatRegistry<TValue>`를 노드 그래프로 그려 주는 Unity 에디터 창입니다. Play 모드에 들어가지 않고도 연동 관계를 보고 값을 바꿔 볼 수 있습니다.

[웹 데모](https://shlifedev.github.io/Lum-StatSystem/demo/?lang=ko)에서 Unity 설치 없이 기본 샘플과 여섯 가지 게임 예시를 직접 조작해 보세요. 데모에서 변경한 값은 페이지를 새로 열면 초기화됩니다.

![내장 샘플을 시뮬레이션 모드로 연 Stat Graph 창입니다. Cells 4와 Efficiency 20이 Power로 이어지며, Power의 최종값 108이 Range(최종값 72)로 이어집니다.](../../../../assets/stat-graph-window.svg)

*내장 샘플을 연 Stat Graph 창의 구성입니다.*

1. 왼쪽 위 드롭다운에서 그래프에 띄울 데이터 소스를 고릅니다.
2. **보기**에서는 원본을 확인합니다. **시뮬레이션**을 누르면 보드가 옅은 청회색으로 바뀌고 기본값과 연결을 바꿔 볼 수 있습니다.
3. 숫자를 직접 입력하거나 −/+ 버튼으로 기본값을 바꿉니다. 연결된 스탯이 바로 갱신됩니다.
4. 연결선 위의 라벨이 연동 규칙입니다. `+2 per 3`은 `per`(3)마다 `amount`(+2)를 적용한다는 뜻입니다.
5. 노드 위 수식은 아래 스탯이 지금 값이 된 계산 과정을 보여 줍니다.

## 웹 데모에서 비교하기

왼쪽 위에서 예제를 선택하고 **시뮬레이션**으로 전환합니다. 여섯 게임 예제는 공개 자료를 바탕으로 일부 규칙을 단순화한 비공식 모델입니다. 시작 수치는 비교용이며 데이터 이름은 원래 언어로 표시됩니다.

- **MapleStory** — 캐릭터 레벨을 240에서 241로 올려 보세요. 남은 [하이퍼 스탯 포인트](https://maplestory.nexon.com/Guide/N23GameInformation/Articles/386)를 아케인포스에 투자하면 [사냥터 피해 구간](https://maplestory.nexon.com/Guide/N23GameInformation/Articles/396)이 달라집니다.
- **WoW 클래식** — 대검 장착을 0에서 1로 바꿔 [도끼](https://www.wowhead.com/classic/item=12784/arcanite-reaper)와 [대검](https://www.wowhead.com/classic/item=18822/obsidian-edged-blade)을 비교합니다. ×100으로 표시한 평타 피해와 DPS는 표시값을 100으로 나눠 읽습니다.
- **Elin** — 레벨을 24, 25, 26으로 바꾸며 [최대 HP와 MP](https://ylvapedia.wiki/wiki/Elin%3ACode_Analysis/Basics/ja)가 언제부터 레벨에 따라 오르지 않는지 확인해 보세요.
- **Diablo II** — `dexterity`를 149에서 150으로 올려 85레벨 기준 최대 방패 막기 확률 75%에 도달하거나, `fcr`을 74에서 75·125로 올려 팔라딘의 [25 FPS 시전 프레임 구간](https://maxroll.gg/d2/resources/breakpoints-animations)과 [피해·명중 확률](https://maxroll.gg/d2/resources/damage-calculation) 공식을 확인해 보세요.
- **Path of Exile 1** — PoE 1 [수정자 규칙](https://www.poewiki.net/wiki/Modifier)에 따라 `incDamage`(합산 백분율)와 `moreSupport1`(곱셈 배율)에 각각 40을 더했을 때의 차이를 비교하고, `incomingPhys` 변화에 따른 `5×` [방어도](https://www.poewiki.net/wiki/Armour) 감면과 `^0.9` [회피](https://www.poewiki.net/wiki/Evasion)를 실험해 보세요.
- **Path of Exile 2** — `distance`를 2m에서 9m로 옮겨 최대 90% [명중률](https://www.poe2wiki.net/wiki/Accuracy) 거리 감쇠를 적용하고, 같은 방어도 15,000·타격 3,000에서 PoE 1(50%)과 다른 `10×` [방어도](https://www.poe2wiki.net/wiki/Armour) 감면(33%) 및 단순화된 능력치·[회피](https://www.poe2wiki.net/wiki/Evasion) 공식을 비교해 보세요.

## 창 켜기

기본 설정에서는 Stat Graph 창이 컴파일되지 않습니다.

1. **Project Settings > Player > Other Settings > Scripting Define Symbols**를 엽니다.
2. `LUMERA_STATS_EDITOR`를 추가하고 적용합니다.
3. 재컴파일이 끝나면 **Tools > Lumera > Stat Graph**를 엽니다.

이 심볼을 지우면 창도 프로젝트에서 다시 빠집니다.

## 써 보기

1. 데이터 소스 드롭다운에서 **Sample · Power System**을 고릅니다.
2. **시뮬레이션**을 누릅니다.
3. **Cells**를 4에서 5로 바꾸고 Enter를 누릅니다.

**Power**가 108에서 120으로, **Range**가 72에서 80으로 바뀝니다.

창 안에서 자주 쓰는 조작입니다.

- 어느 모드에서든 기존 연결을 클릭해 **단위**, **수치**, **연산**을 고칩니다. **보기**에서 **시뮬레이션에 적용**을 누르면 수정한 사본이 열리고, 그 규칙만 되돌리려면 **원본 사용**을 누른 뒤 적용합니다.
- **계산 예시**에서 입력 스탯과 대상 기본값을 바꾸면 이 연결 하나의 계산식이 갱신됩니다. **시뮬레이션에 적용**을 눌러도 그래프에는 규칙만 반영되며 예시 입력값은 반영되지 않습니다.
- 어느 모드에서든 보드의 빈 공간을 우클릭하고 **새 임시 스탯** 또는 **노드 추가**를 선택합니다. **보기**에서는 안내를 확인하고 **시뮬레이션에서 추가**를 눌러야 전환됩니다. 취소하면 보기 모드를 유지합니다.
- **시뮬레이션**에서 노드의 `+` 포트를 다른 노드로 끌면 임시 연결이 생깁니다.
- 왼쪽 목록에서 스탯을 선택하면 **보기**에서는 직접 연결만 보입니다. **시뮬레이션**에서는 간접 입력도 자동으로 펼쳐집니다. 입력 노드에서 기본값을 바꾸고 결과를 확인해 보세요. 강조된 **입력**을 누르면 직접 연결만 남습니다. **출력**을 누르면 영향을 받는 스탯을 따라갑니다.
- 사이드바 아이콘으로 스탯 목록을 숨기거나 표시합니다. 분류 이름을 누르면 목록을 접고 펼 수 있습니다. 검색 결과에는 접힌 스탯도 나옵니다.
- 목록 위에서 **전체 보기**와 **그룹 보기**를 전환합니다. 분류 오른쪽 아이콘으로 해당 그룹을 바로 열 수 있습니다.
- **ID**를 누르면 수식에 스탯 ID가 표시되고 다시 누르면 표시 이름으로 돌아갑니다. 오른쪽 아이콘 세 개는 차례로 계산 순서 확인, 가로·세로 전환, 노드 정렬입니다.
- 직각으로 이어진 연동선이나 계수 라벨을 누르면 시뮬레이션에서 규칙을 바꿀 수 있습니다. 임시 연결은 점선으로 표시됩니다.

**보기**와 **시뮬레이션**을 오가도 임시로 바꾼 내용은 그대로 남습니다. 원본 데이터는 읽기 전용이며, **초기화**, **새로고침**, 데이터 소스 전환, 창 닫기를 하면 실험 내용이 모두 사라집니다.

## 성장 곡선 비교하기

**시뮬레이션**에서 **Cells**를 선택한 뒤 상단의 그래프 아이콘으로 **분석**을 엽니다. 연결 목록에서 **Cells → Power**를 고르고 **수치**를 바꿔 보세요. **성장 곡선**은 Cells의 기본값별 최종 Power를, **한계 효율**은 기본값을 1 올렸을 때의 차이를 보여 줍니다. **원본과 비교**를 켜면 나머지 입력값을 같게 두고 원본 규칙과 수정한 규칙을 비교합니다. 임시 스탯은 원본에 없어 비교할 수 없습니다.

범위는 한 번에 최대 512단계까지 지정할 수 있습니다. 그래프나 슬라이더를 드래그하면 시뮬레이션의 입력 기본값도 바뀝니다. **G**를 눌러 노드 화면으로 돌아가면 변경한 값과 규칙이 그대로 보입니다. 원본 데이터에는 저장되지 않습니다.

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
        StatRegistry<int> registry = GameStats.CreateRegistry(); // 게임용 동결 레지스트리
        return new StatGraphData<int>
        {
            Registry = registry,
            // 선택: 시뮬레이션의 시작 기본값 (스탯 ID 기준)
            BaseValues = new Dictionary<string, int> { ["str"] = 14 },
            // 선택: StatDef<int>.Category 값의 표시 이름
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

## Unity 창 꾸미기

`IStatGraphSource`를 구현한 클래스에 `IStatGraphExtension`을 함께 구현하면 창이 자동으로 연결합니다. 아래 예시를 Editor 어셈블리에 넣고 **Combat**을 선택해 보세요. Strength 노드에 금색 강조선과 **STR** 배지가 생깁니다. Attack을 선택하면 오른쪽 인스펙터가 바뀌고, 노드를 우클릭하면 해당 ID를 복사할 수 있습니다.

```csharp
#nullable enable
using System;
using Lumera.Stats;
using Lumera.Stats.Editor;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class CombatSource : IStatGraphSource, IStatGraphExtension
{
    public string Name => "Combat";

    public StatGraphData Load()
    {
        var registry = new StatRegistry<int>();
        StatKey str = registry.Register(new StatDef<int> { Id = "str", Name = "Strength" });
        StatKey atk = registry.Register(new StatDef<int> { Id = "atk", Name = "Attack" });
        registry.AddScaling(str, atk, 1, 2, EStatOperation.Flat);
        registry.Freeze();
        return new StatGraphData<int> { Registry = registry };
    }

    public Color? GetNodeColor(StatDef<double> stat) =>
        stat.Id == "str" ? new Color32(245, 190, 96, 255) : null;

    public VisualElement? CreateNodeHeader(StatDef<double> stat) =>
        stat.Id == "str" ? new Label("STR") : null;

    public VisualElement CreateToolbar(Action requestReload) =>
        new Button(requestReload) { text = "Reload combat stats" };

    public VisualElement CreateInspector(StatDef<double> stat) =>
        new Label($"{stat.Name} ({stat.Id})") { enableRichText = false };

    public void BuildContextMenu(StatDef<double> stat, DropdownMenu menu) =>
        menu.AppendAction("Copy stat ID", _ => GUIUtility.systemCopyBuffer = stat.Id);
}
```

확장은 선택 사항입니다. 확장을 쓰는 소스는 메서드 다섯 개를 구현합니다. 기본 색을 쓰거나 표시할 요소가 없으면 `null`을 반환하고, 추가할 메뉴가 없으면 메뉴 메서드를 비워 두세요.

- 스탯 콜백은 원본 정의를 `StatDef<double>`로 받습니다. 계산에는 원래 숫자 타입을 사용합니다. 시뮬레이션에서 만든 임시 스탯은 콜백에서 제외합니다.
- 소스를 성공적으로 불러올 때마다 색상 캐시를 비우고 툴바를 만듭니다. `requestReload`를 호출하면 기존 새로고침 확인 창이 열립니다. 불러오기에 실패하면 이전 그래프와 UI를 유지합니다.
- 호출할 때마다 새 요소를 반환하세요. 캔버스를 다시 그릴 때마다 노드 헤더를 만들며, 48 × 32를 넘는 부분은 잘립니다. 인스펙터는 선택한 원본 스탯을 따라가며 검색만으로는 다시 만들지 않습니다. 외부 이벤트 구독은 `DetachFromPanelEvent`에서 해제하세요.
- 보기와 시뮬레이션 모두 우클릭한 스탯을 메뉴에 전달합니다. 현재 선택과 다를 수 있습니다.

## 소수와 배율 입력

**Sample · Power System**은 `double`을 사용합니다. 시뮬레이션에서 **Efficiency**를 0으로 놓고 **Cells → Power**의 연산을 **배율**로 바꾼 뒤 단위에 `1`, 배율에 `1.3`을 입력해 보세요. Cells가 1이면 Power는 50에서 65로, 2이면 80으로 바뀝니다. 한 링크 안에서는 단위마다 30%씩 더하고, 서로 다른 링크의 배율은 곱합니다.

**백분율**은 증감률을 입력합니다. 정수 그래프에서는 기본값·단위·저장 수치가 정수여야 하므로 배율은 0.01 단위로 입력할 수 있습니다. 분석 그래프는 입력을 1씩 바꾸며 실수 결과를 그대로 보여 줍니다.
