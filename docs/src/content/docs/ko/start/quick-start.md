---
title: 빠른 시작
description: 스탯 두 개를 등록하고 연동한 뒤 수정자까지 붙여 보는 5단계 예제입니다.
---

**Strength** 1마다 **Attack**이 2 오르는 규칙을 다섯 단계로 만들어 봅니다.

![Register, AddScaling, Freeze는 StatRegistry에서 한 번 실행합니다. SetBase와 Get은 StatCollection마다 실행합니다. Strength가 12이면 Attack은 5 + 12 × 2 = 29입니다.](../../../../assets/diagram-lifecycle.svg)

이 예제는 `int`를 사용합니다. 공격력에 소수부가 필요하면 [숫자 타입 선택](../../guides/numbers/)에서 `float`와 `double` 예제를 확인하세요.

## 1. 스탯 등록

```csharp
using Lumera.Stats;

var registry = new StatRegistry<int>();
StatKey str = registry.Register(
    new StatDef<int> { Id = "str", Name = "Strength", DefaultValue = 10 });
StatKey atk = registry.Register(
    new StatDef<int> { Id = "atk", Name = "Attack", DefaultValue = 5 });
```

`Register`는 `StatKey`를 돌려줍니다. 이후 호출은 모두 문자열 ID 대신 이 키를 받으니 변수에 담아 둡니다.

## 2. 스탯 연동

```csharp
// str 1마다 atk에 2를 더합니다.
registry.AddScaling(str, atk, per: 1, amount: 2, EStatOperation.Flat);
```

여기서 `EStatOperation.Flat`은 고정값을 그대로 더하는 연산입니다. 퍼센트나 곱연산 같은 나머지 연산은 [수정자](../../guides/modifiers/)에 정리되어 있습니다.

## 3. 동결

```csharp
// 등록을 마감하고 의존 관계에 따라 계산 순서를 확정합니다.
// 순환 의존성이 있으면 이 시점에 예외가 발생합니다.
registry.Freeze();
```

`Freeze()`는 레지스트리를 읽기 전용으로 잠그고, 모든 연동 규칙을 위상 정렬해 계산 순서를 미리 고정합니다. 순환 의존성도 여기서 바로 걸러 내며, 동결하지 않은 레지스트리는 `StatCollection<int>`에 넘길 수 없습니다.

## 4. 인스턴스를 만들고 값 읽기

```csharp
var hero = new StatCollection<int>(registry);
hero.Get(atk);        // 25 = 5 + 10 × 2

hero.SetBase(str, 12);
hero.Get(atk);        // 29 (str이 바뀌면 atk도 같이 바뀝니다)
```

캐릭터마다 `StatCollection<int>`을 하나씩 만들고, 동결한 레지스트리는 공유해서 씁니다.

```csharp
var goblin = new StatCollection<int>(registry);
goblin.SetBase(str, 4);
goblin.Get(atk);      // 13
```

## 5. 수정자 추가

```csharp
hero.SetBase(str, 10);
hero.ApplyModifiers(
[
    new StatModifier<int> { Source = "sword", Stat = atk, Amount = 15 },
]);
hero.Get(atk);        // 40 = 5 + 20 + 15
```

`Op`를 생략하면 기본값인 `Flat`이 들어갑니다. `Source`는 나중에 검을 바꾸거나 뺄 때 쓰는 이름입니다.

## 다음

- [스탯과 연동](../../guides/stats/): `StatDef<int>` 필드 전체와 `per`·`amount` 계산 방식
- [수정자](../../guides/modifiers/): 퍼센트, 곱연산, 감쇠, 상한·하한
- [장비와 버프](../../guides/sources/): 출처별로 수정자를 바꾸고 빼는 방법
