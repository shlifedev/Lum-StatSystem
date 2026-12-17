---
title: 빠른 시작
description: 직접 정의한 스탯을 연동 규칙으로 묶고 C#에서 인스턴스별 값을 계산한다.
---

Lumera StatSystem은 프로젝트가 원하는 스탯과 연동 규칙을 한 번 정의해 두고, 유닛이나 아이템마다 독립된 값을 계산하는 라이브러리다. 미리 고정된 RPG 스탯이 없으므로 필요한 스탯을 직접 정의해 시작한다.

## 설치

- **Unity 7000.0** — Package Manager의 **Install package from disk**에서 `src/package.json`을 선택한다. asmdef를 사용한다면 런타임 어셈블리에 `Lumera.Stats`를 참조한다.
- **.NET 10** — `dotnet/Lumera.Stats/Lumera.Stats.csproj`를 프로젝트 참조에 추가한다.

## 첫 스탯을 정의하고 연결하기

모터의 기본 출력이 50이고 전지 하나당 출력이 10씩 더해지는 규칙을 만들어 본다. `StatRegistry`에 두 스탯을 등록하고 `cells`를 `power`에 연결한 뒤 레지스트리를 동결한다.

```csharp
using Lumera.Stats;

var registry = new StatRegistry();
StatKey cells = registry.Register(new StatDef
{
    Id = "cells",
    Name = "전지 수"
});
StatKey power = registry.Register(new StatDef
{
    Id = "power",
    Name = "출력",
    DefaultValue = 50
});

registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
registry.Freeze();
```

`StatDef`는 식별자와 화면 표시 이름을 분리한다.

- `Id`는 저장 데이터에 기록하고 나중에 `registry.GetKey("power")`나 `registry.TryGetKey(...)`로 다시 찾는 고정 식별자다.
- `Name`은 UI와 스탯 그래프에 보이는 표시 이름이므로 저장된 ID를 깨뜨리지 않고 문구나 언어를 바꿀 수 있다.
- `StatKey`는 `Register`가 돌려주는 배열 인덱스 기반 키이며 생성한 레지스트리 안에서만 유효하다.

`Freeze()`는 의존 관계를 계산 순서대로 정렬하며, 순환 참조가 있으면 실제 경로를 담아 `InvalidDataException`을 던진다.

## 인스턴스별 값 만들기

동결된 레지스트리를 각 `StatCollection`에 넘겨 인스턴스를 만든다. 모든 스탯은 `DefaultValue`(생략 시 0)로 시작하며 인스턴스마다 기본값을 따로 관리한다.

```csharp
var motor = new StatCollection(registry);
motor.SetBase(cells, 4);
int standard = motor.Get(power); // 90

var heavyMotor = new StatCollection(registry);
heavyMotor.SetBase(cells, 6);
int upgraded = heavyMotor.Get(power); // 110

heavyMotor.SetBase(cells, 2);
int compact = heavyMotor.Get(power); // 70
```

이 `Flat` 연동은 원본 스탯의 최종값을 `Per`로 정수 나눗셈한 몫에 `Amount`를 곱해 더한다. 전지가 4개면 `4 / 1 × 10`으로 고정값 40이 기본값 50에 더해져 **90**이 된다. `heavyMotor`는 전지 6개로 **110**을 얻고, 전지를 2개로 줄이면 **70**으로 바뀌지만 `motor`는 그대로 **90**을 유지한다.

## 지연 계산

`SetBase`와 `ApplyModifiers`는 값이 바뀌었다는 표시만 남기고 즉시 계산하지 않는다. 다음 `Get` 호출에서 전체 스탯을 위상정렬 순서대로 한 번 계산해 캐시하며, 입력이 바뀌지 않으면 이후 `Get`은 캐시된 값을 그대로 돌려준다.

## 다음 단계

[수정자 미리보기와 적용](./guides/modifiers/) 또는 [Unity에서 스탯 그래프 살펴보기](./guides/stat-graph/)로 이어진다.
