---
title: Performance
description: Integer performance before and after generics, plus float and double measurements.
---

Each unit has five stats, four links, equipment and buffs. The first column shows the integer build at commit `7597ee4` before generics. Values are mean times.

| Workload | Previous int | int | float | double |
| --- | ---: | ---: | ---: | ---: |
| 3,000 cached reads across 1,000 units | 3.613 µs | 4.047 µs | 2.813 µs | 3.952 µs |
| Change a base value and recalculate | 43.47 ns | 46.04 ns | 35.18 ns | 34.12 ns |
| Swap a weapon and recalculate | 65.25 ns | 64.42 ns | 52.91 ns | 52.00 ns |
| Tick 1,000 units, 5% swapping weapons | 7.179 µs | 7.293 µs | 6.686 µs | 6.892 µs |

Apple M5 Pro, .NET 10.0.12 Arm64, BenchmarkDotNet 0.15.8, Release build. Each case used one launch, four warmups and nine measurement iterations. Results reflect one machine. Unity player timings can differ.

## Allocation and recalculation

All measured cases reported **0 B** of managed allocation per operation. Setup, growing modifier lists, `CreatePreview`, `GetBreakdown` and the integer `BigInteger` fallback fall outside these workloads.

`Freeze()` records evaluation order and direct targets. After a change, the next read scans the order once and evaluates marked stats. Only a changed final value marks downstream stats.

## Reproduce the run

Run from the package root. Before measurement, the integer benchmark compares initial values, base changes and weapon swaps with a handwritten reference.

```bash
dotnet run -c Release --project dotnet/Lumera.Stats.Benchmarks -- --filter "*_Lumera" --warmupCount 4 --iterationCount 9 --launchCount 1
```
