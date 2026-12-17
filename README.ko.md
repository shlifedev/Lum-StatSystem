# Lumera StatSystem

[English](README.md)

스탯의 연동 순서를 한 번 정하고 인스턴스별로 기본값, 수정자, 계산 결과를 관리한다. Unity 편집기에서는 **Tools > Lumera > Stat Graph**로 계산과 연동을 확인한다.

## 설치

- **Unity 7000.0** — Package Manager의 **Install package from disk**로 [src/package.json](src/package.json)을 선택한다. Git으로 설치할 때는 패키지 하위 경로 `?path=/src`를 사용한다.
- **asmdef 참조** — 자체 asmdef를 사용하면 런타임에서 `Lumera.Stats`를 참조한다. 그래프에 데이터를 제공하는 Editor 전용 asmdef에는 `Lumera.Stats`와 `Lumera.Stats.Editor`를 참조한다.
- **.NET 10** — 전체 저장소의 [Lumera.Stats.csproj](dotnet/Lumera.Stats/Lumera.Stats.csproj)를 참조한다. Unity와 동일한 [런타임 소스](src/Runtime)를 빌드한다.

## 사용 예시

```csharp
using Lumera.Stats;

var registry = new StatRegistry();
StatKey cells = registry.Register(new StatDef { Id = "cells", Name = "전지 수", DefaultValue = 4 });
StatKey power = registry.Register(new StatDef { Id = "power", Name = "출력", DefaultValue = 50 });
registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
registry.Freeze();

var values = new StatCollection(registry);
StatModifier[] upgrades =
[
    new StatModifier { Source = "motor", Stat = power, Op = EStatOperation.Multiply, Amount = 20 }
];
int current = values.Get(power);
int projected = values.CreatePreview(upgrades).Get(power);
values.ApplyModifiers(upgrades);
StatBreakdown detail = values.GetBreakdown(power);
```

전지 4개의 기여도는 40이다. 출력은 **90**이고 모터를 적용하면 **108**이다. 인스턴스마다 `StatCollection`을 만들고 동결된 `StatRegistry`를 공유한다.

## 문서

- [Unity 패키지 가이드](src/Documentation~/index.ko.md) — 계산 순서, 수정자, 출처 제거와 편집기 연결 방법.
- [내장 예제](src/Editor/SampleStatGraphSource.cs) — 전지 수, 효율, 출력, 주행 거리가 연결된 `IStatGraphSource` 예제.
- [문서 사이트](docs/) — `docs/`에서 `npm ci`와 `npm run dev`를 순서대로 실행한다. 영문은 `/`, 한국어는 `/ko/`에서 연다.
