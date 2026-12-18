---
title: 저장과 불러오기
description: 기본값과 수정자를 스탯 ID로 저장하고 다시 불러오는 방법입니다.
---

`StatCollection<int>`이 들고 있는 상태는 기본값과 수정자 두 가지뿐입니다. 최종값은 매번 다시 계산되니 저장할 필요가 없습니다.

:::caution[주의]
`StatKey.Index`가 아니라 스탯 **ID**를 저장하세요. 등록 순서가 바뀌면 인덱스도 달라집니다.
:::

## 저장

```csharp
public sealed record SavedModifier(
    string Source, string StatId, EStatOperation Op, int Amount);

var bases = new Dictionary<string, int>();
foreach (StatKey key in registry.OrderedKeys)
{
    bases[registry.GetDef(key).Id] = hero.GetBase(key);
}

var modifiers = new List<SavedModifier>();
foreach (StatModifier<int> modifier in hero.Modifiers)
{
    string statId = registry.GetDef(modifier.Stat).Id;
    modifiers.Add(
        new SavedModifier(modifier.Source, statId, modifier.Op, modifier.Amount));
}
```

`bases`와 `modifiers`는 프로젝트에서 쓰던 직렬화 방식 그대로 저장하면 됩니다.

## 불러오기

```csharp
var hero = new StatCollection<int>(registry);

foreach ((string id, int value) in bases)
{
    if (registry.TryGetKey(id, out StatKey key)) // 삭제된 스탯은 건너뜁니다
    {
        hero.SetBase(key, value);
    }
}

var restored = new List<StatModifier<int>>();
foreach (SavedModifier saved in modifiers)
{
    if (registry.TryGetKey(saved.StatId, out StatKey key))
    {
        restored.Add(new StatModifier<int>
        {
            Source = saved.Source, Stat = key, Op = saved.Op, Amount = saved.Amount
        });
    }
}

hero.ApplyModifiers(restored.ToArray());
```

`hero.Modifiers`는 효과가 적용되는 순서대로 수정자를 꺼내 줍니다. 저장한 순서 그대로 다시 적용하면 어떤 `Override`가 이기는지도 똑같이 복원됩니다.

## 더 간단한 방법: 기본값만 저장하기

장착한 아이템이나 걸려 있는 버프를 이미 따로 저장하고 있다면, 수정자까지 중복해서 저장할 필요가 없습니다. 기본값만 저장해 두고 불러온 뒤에 아이템과 버프를 다시 적용하면 됩니다.

```csharp
foreach (Item item in equipment)
{
    hero.ApplyModifiers(item.Modifiers); // 아이템마다 고유한 Source를 씁니다
}
```

이렇게 해 두면 나중에 아이템 수치를 고쳤을 때 예전 세이브를 불러와도 새 밸런스가 바로 반영됩니다.
