# Lumera StatSystem

[한국어 문서](https://shlifedev.github.io/Lum-StatSystem/ko/) · [English](README.md)

스탯의 연동 순서를 한 번 정하고 인스턴스별로 기본값, 수정자, 계산 결과를 관리한다. Unity에서 선택 기능인 Stat Graph를 켜면 계산과 연동을 확인할 수 있다.

## 설치

- **Unity 7000.0** — Package Manager의 **Install package from disk**로 [src/package.json](src/package.json)을 선택한다. Git으로 설치할 때는 패키지 하위 경로 `?path=/src`를 사용한다.
- **asmdef 참조** — 런타임이나 직접 만든 편집기는 별도 심볼 없이 `Lumera.Stats`만 참조하면 된다.
- **.NET 10** — 전체 저장소의 [Lumera.Stats.csproj](dotnet/Lumera.Stats/Lumera.Stats.csproj)를 참조한다. Unity와 동일한 [런타임 소스](src/Runtime)를 빌드한다.

## Stat Graph 켜기 (선택)

기본 설정에서는 Unity가 `Lumera.Stats.Editor`를 컴파일하지 않는다. 심볼은 플랫폼마다 따로 적용된다. **File > Build Profiles**에서 활성 빌드 대상을 확인하고 **Project Settings > Player**에서 같은 플랫폼을 고른다. **Other Settings > Scripting Define Symbols**에 `LUMERA_STATS_EDITOR`를 추가하고 **Apply**를 누른다. 재컴파일이 끝나면 **Tools > Lumera > Stat Graph**를 열고 **Sample · Power System**을 고른다.

[프로젝트 데이터 연결](src/Documentation~/index.ko.md#프로젝트-데이터를-편집기에-연결하기)에 사용할 공급자는 같은 심볼을 조건으로 지정한 Editor 전용 어셈블리에 둔다. 심볼을 제거하면 창과 공급자가 함께 비활성화된다.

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
