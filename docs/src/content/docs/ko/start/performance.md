---
title: 성능
description: 직접 작성한 C# 스탯 계산 코드와 Lumera StatSystem의 벤치마크 비교입니다.
---

일반적인 C# 스탯 계산 코드를 `Lumera StatSystem`으로 바꿔도 실전 성능 저하는 거의 없습니다. 조회, 기본값 변경, 장비 교체 모두 나노초에서 마이크로초 단위로 비슷한 수준이며 런타임 힙 할당도 0 B입니다.

## 벤치마크 결과

RPG 스탯 5종(`str`, `vit`, `atk`, `hp`, `crit`), 연동 규칙 4개(`str → atk`, `str → hp`, `vit → hp`, `atk → crit`), 수정자 4개(`weapon`, `ring`, `war-cry`, `berserk`)로 측정했습니다. 비교 대상(`ConventionalStats`)은 `int` 필드와 더티 플래그 캐시, 하드코딩된 계산 순서를 갖춘 일반적인 직접 구현 C# 클래스입니다. 측정 전 두 구현이 모든 단계에서 같은 최종값을 내는지 검증합니다.

| 작업 | 직접 구현 (C#) | Lumera StatSystem | 차이 | 힙 할당 |
| --- | ---: | ---: | ---: | ---: |
| 캐시 조회 × 1,000유닛 (스탯 3종, 총 3,000회) | 0.87 µs | 3.22 µs | +2.35 µs | 0 B |
| `SetBase` 후 재계산 (1유닛) | 23.8 ns | 39.1 ns | +15.3 ns | 0 B |
| 무기 교체(`ApplyModifiers`) 후 재계산 (1유닛) | 43.7 ns | 67.6 ns | +23.9 ns | 0 B |
| 1,000유닛 프레임 틱 (5% 장비 교체 + 전체 조회) | 2.69 µs | 7.06 µs | +4.37 µs | 0 B |

*측정 환경: Apple M5 Pro, .NET 10.0.12 (Arm64 RyuJIT), BenchmarkDotNet 0.15.8, Release 빌드 (워밍업 3회, 측정 15회).*

60 FPS 게임(프레임당 16.67 ms) 기준으로 유닛 50개의 장비를 교체하고 전체 1,000개 유닛의 전투 스탯을 읽는 데 걸리는 시간은 0.007 ms로, 한 프레임 예산의 약 0.04%에 불과합니다. 하드코딩된 C# 코드와의 차이(4.37 µs)는 실전에서 체감하기 어려운 수준이며, 계산 순서 관리와 의존 관계 추적은 `StatRegistry`가 자동으로 맡아 줍니다.

## 성능 차이가 적은 이유

- `Freeze()` 시점에 위상 정렬을 한 번만 수행해 `int[]`(`EvalOrder`)로 고정해 둡니다. 런타임 재계산은 그래프 탐색 없이 이 배열을 순서대로 돕니다.
- `SetBase`와 `ApplyModifiers`는 변경 표시만 남기고, 실제 재계산은 다음 `Get` 호출 때 한 번 실행됩니다. 그다음 조회부터는 캐시 배열에서 바로 값을 꺼냅니다.
- 중간 계산은 스택 구조체(`SStatCalculation`)와 `Int128` 빠른 경로로 처리하므로 캐시 조회, 기본값 변경, 반복적인 수정자 교체 모두 힙 할당이 0 B입니다.
- 스탯에 수정자가 처음 붙을 때만 내부 `List<StatModifier>`를 한 번 만들고 이후에는 재사용합니다. 호출마다 할당이 생기는 것은 `CreatePreview`와 `GetBreakdown`뿐이므로 이 둘만 툴팁이나 메뉴에서 쓰면 됩니다.

## 직접 실행해 보기

저장소의 `dotnet/Lumera.Stats.Benchmarks/Lumera.Stats.Benchmarks.csproj`에 `ConventionalStats.cs`와 `StatSystemBenchmarks.cs`가 들어 있습니다. `Lum-StatSystem` 루트에서 아래 명령으로 같은 벤치마크를 실행할 수 있습니다.

```bash
dotnet run --project dotnet/Lumera.Stats.Benchmarks -c Release -- --filter "*"
```
