---
title: 장비와 버프
description: ApplyModifiers 하나로 출처별 수정자를 붙이고 바꾸고 떼는 방법입니다.
---

모든 수정자에는 출처를 뜻하는 `Source` 문자열이 붙습니다. 장비 장착, 교체, 해제 모두 `ApplyModifiers` 하나만 부르면 됩니다.

```csharp
bool changed = collection.ApplyModifiers(modifiers, removeSource: null);
```

`removeSource`를 넘기면 그 출처에서 온 수정자를 먼저 전부 지운 뒤 `modifiers`를 적용합니다.

## 장착

```csharp
var hero = new StatCollection<int>(registry); // atk 25
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 15 },
]);
hero.Get(atk); // 40
```

## 버프 추가

```csharp
var warCry = new StatModifier<int>
{
    Source = "war-cry", Stat = atk, Op = EStatOperation.Percent, Amount = 25
};
hero.ApplyModifiers([warCry]);
hero.Get(atk); // 50
```

## 교체

이전 출처를 `removeSource`로 넘기면 기존 수정자를 빼고 새 수정자를 붙이는 일이 한 번에 끝납니다.

```csharp
StatModifier<int>[] axe =
[
    new StatModifier<int> { Source = "weapon", Stat = atk, Amount = 19 },
    new StatModifier<int> { Source = "weapon", Stat = str, Amount = 2 },
];
hero.ApplyModifiers(axe, removeSource: "weapon");
hero.Get(atk); // 60 = (5 + 12 × 2 + 19) × 1.25
```

![수정자 목록 전후 비교입니다. 이전에는 weapon의 atk Flat +15(제거됨)와 war-cry의 atk Percent +25가 적용되어 Attack이 50입니다. 이후에는 weapon의 atk Flat +19와 str Flat +2(추가됨), 그리고 기존 war-cry가 적용되어 Attack이 60입니다.](../../../../assets/diagram-sources.svg)

## 제거

수정자 목록은 비워 두고 `removeSource`만 넘기면 그 출처의 수정자가 모두 빠집니다.

```csharp
hero.ApplyModifiers([], removeSource: "war-cry");
hero.Get(atk); // 48
```

## 알아 둘 규칙

- `(Source, Stat, Op)` 조합마다 슬롯이 하나씩 있습니다. 같은 슬롯에 새 값을 넣으면 쌓이지 않고 덮어씁니다. 반지 두 개를 동시에 적용하려면 `"ring:left"`, `"ring:right"`처럼 출처를 다르게 줘야 합니다.
- `Flat`, `Percent`, `Multiply`, `Diminishing`에 수치 `0`을 넣으면 그 슬롯이 지워집니다. 반대로 `Override`, `Min`, `Max`에서는 `0`도 실제 값으로 남습니다.
- 넘긴 수정자를 모두 먼저 검사하기 때문에 하나라도 잘못되면 예외가 나고 컬렉션은 전혀 바뀌지 않습니다.
- 수정자가 추가·변경·제거됐을 때만 `true`를 돌려줍니다. 이미 같은 수치가 들어 있으면 `false`가 나오므로 UI 갱신을 건너뛸 수 있습니다.

```csharp
if (hero.ApplyModifiers(buff))
{
    RefreshStatPanel();
}
```

## 조회

```csharp
// 19 (슬롯이 비어 있으면 null)
int? bonus = hero.GetModifierAmount("weapon", atk, EStatOperation.Flat);

// 현재 적용 중인 모든 수정자
foreach (StatModifier<int> modifier in hero.Modifiers)
{
    // modifier.Source, modifier.Stat, modifier.Op, modifier.Amount
}
```
