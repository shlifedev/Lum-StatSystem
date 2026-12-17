---
title: Performance
description: Benchmark comparison between a handwritten C# stat block and Lumera StatSystem.
---

Replacing handwritten stat code with `Lumera StatSystem` adds almost no runtime overhead. Reads, base value changes, and equipment swaps stay in the same nanosecond-to-microsecond range with zero heap allocation.

## Benchmark results

Both implementations evaluate five RPG stats (`str`, `vit`, `atk`, `hp`, `crit`), four scaling rules (`str → atk`, `str → hp`, `vit → hp`, `atk → crit`), and four active modifiers (`weapon`, `ring`, `war-cry`, `berserk`). The baseline (`ConventionalStats`) is a handwritten C# class with direct `int` fields, a dirty flag, cached values, and hardcoded dependency order. Both implementations are verified to produce identical values before measuring.

| Workload | Handwritten C# | Lumera StatSystem | Difference | Allocated |
| --- | ---: | ---: | ---: | ---: |
| Read cached × 1,000 units (3 stats, 3,000 reads) | 0.87 µs | 3.22 µs | +2.35 µs | 0 B |
| `SetBase` + recalculate (1 unit) | 23.8 ns | 39.1 ns | +15.3 ns | 0 B |
| Swap weapon (`ApplyModifiers`) + recalculate (1 unit) | 43.7 ns | 67.6 ns | +23.9 ns | 0 B |
| 1,000-unit frame tick (5% swap + all read) | 2.69 µs | 7.06 µs | +4.37 µs | 0 B |

*Measured with BenchmarkDotNet 0.15.8 on Apple M5 Pro, .NET 10.0.12 (Arm64 RyuJIT), Release build, 15 iterations after 3 warmups.*

In a 60 FPS game (16.67 ms per frame), updating 50 units and reading combat stats for all 1,000 units takes 0.007 ms, or about 0.04% of the frame budget. The 4.37 µs gap against hardcoded C# fields is negligible in practice, while `StatRegistry` handles evaluation order and dependency tracking automatically.

## Why overhead stays low

- `Freeze()` computes the topological order once and stores it as a flat `int[]` (`EvalOrder`). Runtime recalculation loops over that array with no graph traversal.
- `SetBase` and `ApplyModifiers` only mark the collection as dirty. Recalculation runs once on the next `Get`, and later reads return directly from the cached array.
- Intermediate math runs in a stack struct (`SStatCalculation`) on an `Int128` fast path, so cached reads, base updates, and steady-state modifier swaps allocate 0 B.
- The first modifier added to a stat allocates one internal `List<StatModifier>` and reuses it afterward. Only `CreatePreview` and `GetBreakdown` allocate per call, so keep those in UI tooltips and menus rather than frame loops.

## Run the benchmark yourself

The repository includes the BenchmarkDotNet project at `dotnet/Lumera.Stats.Benchmarks/Lumera.Stats.Benchmarks.csproj`, containing `ConventionalStats.cs` and `StatSystemBenchmarks.cs`. Run it from the `Lum-StatSystem` root:

```bash
dotnet run --project dotnet/Lumera.Stats.Benchmarks -c Release -- --filter "*"
```
