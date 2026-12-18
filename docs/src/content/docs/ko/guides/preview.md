---
title: 미리보기와 계산 내역
description: CreatePreview로 장착 전 변화를 미리 계산하고, GetBreakdown으로 계산 내역을 꺼내 봅니다.
---

## 미리보기

`CreatePreview`는 `ApplyModifiers`와 같은 인자를 받아 독립된 복사본에 적용합니다. 원본 컬렉션은 그대로 남습니다.

```csharp
var hero = new StatCollection<int>(registry);
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 15 },
]);
hero.Get(atk);    // 40

StatModifier<int>[] axe =
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 19 },
    new StatModifier<int> { Source = "weapon", Stat = str, Amount = 2 },
];

StatCollection<int> preview = hero.CreatePreview(axe, removeSource: "weapon");
preview.Get(atk); // 48
hero.Get(atk);    // 40 (원본은 그대로입니다)
```

![hero 노드는 weapon atk +15, Strength 10, Attack 40 상태입니다. CreatePreview 화살표가 점선 테두리의 preview 노드로 이어지며, 이 노드는 weapon atk +19와 str +2가 반영되어 Strength 12, Attack 48이 됩니다.](../../../../assets/diagram-preview.svg)

미리보기 결과도 온전한 `StatCollection<int>`이라서 연동된 스탯까지 같이 바뀝니다. 아이템 비교 툴팁은 반복문 하나로 만들 수 있습니다.

```csharp
foreach (StatKey key in registry.OrderedKeys)
{
    int before = hero.Get(key);
    int after = preview.Get(key);
    if (before != after)
    {
        string name = registry.GetDef(key).Name;
        Console.WriteLine($"{name} {before} → {after} ({after - before:+0;-0})");
    }
}
// Attack 40 → 48 (+8)
// Strength 10 → 12 (+2)
```

장비를 해제했을 때를 미리 보려면 빈 목록과 함께 출처만 넘기면 됩니다. `hero.CreatePreview([], removeSource: "weapon")`.

## 계산 내역

`GetBreakdown`은 스탯 하나가 지금 최종값이 되기까지 거친 단계와 기여 항목을 담아 돌려줍니다.

```csharp
StatBreakdown<int> detail = hero.GetBreakdown(atk);
string text = StatText.FormatBreakdown(detail, "\n");
```

[수정자 네 개 예제](../modifiers/#적용-순서)에서 `text`를 찍어 보면 아래처럼 나옵니다.

```text
Base 5
Strength +20, sword +15 → 40
ring +25%, war-cry +25% → 60
berserk ×1.2 → 72
```

문자열 대신 직접 UI를 그리려면 `StatBreakdown<int>`의 필드를 읽어서 씁니다.

| 멤버 | 예제에서의 값 |
| --- | --- |
| `BaseValue` | `5` |
| `AfterFlat` | `40` |
| `AfterPercent` | `60` |
| `AfterMultiply`, `AfterDiminishing` | `72` |
| `OverrideValue` | `null` |
| `MinValue`, `MaxValue` | 실제로 적용된 하한·상한 |
| `FinalValue` | `72` |
| `Contributions` | 입력마다 한 항목(아래 참고) |

```csharp
foreach (StatContribution entry in detail.Contributions)
{
    // entry.Source     연동 규칙이면 "str"(스탯 ID), 수정자면 "sword"
    // entry.IsScaling  연동 규칙이면 true, 수정자면 false
    // entry.Op, entry.Amount
}
```

계산 내역은 호출한 시점의 스냅샷입니다. 나중에 컬렉션이 바뀌어도 이미 만든 내역은 따라 바뀌지 않습니다.

## 라벨 번역

스탯 이름은 `StatDef<int>`에서 가져오고, 기본으로 들어가는 단계 라벨은 `StatTextLabels`로 바꿀 수 있습니다.

```csharp
var labels = new StatTextLabels
{
    Base = "기본", Clamped = "제한", Min = "최소", Max = "최대"
};
StatText.FormatBreakdown(detail, "\n", labels);    // 기본 5 ...
StatText.FormatAmount(EStatOperation.Percent, 25); // "+25%"
```
