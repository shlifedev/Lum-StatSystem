#nullable enable
using System;
using System.Collections.Generic;

namespace Lumera.Stats;

/// <summary>
/// 수정자의 출처 또는 연동한 능력치 ID와 이번 계산에 들어간 수치를 담는다.
/// </summary>
public readonly record struct StatContribution
{
    public required string Source { get; init; }
    public required bool IsScaling { get; init; }
    public required EStatOperation Op { get; init; }
    public required long Amount { get; init; }
}

/// <summary>
/// 한 능력치의 계산 내역이다. 조회할 때만 만들며 이후의 능력치 변경에 영향받지 않는다.
/// </summary>
public sealed class StatBreakdown
{
    internal StatBreakdown(StatRegistry registry, int baseValue)
    {
        Registry = registry;
        BaseValue = baseValue;
    }

    internal StatRegistry Registry { get; }
    public int BaseValue { get; }
    public IReadOnlyList<StatContribution> Contributions => _contributions;
    public Int128 AfterFlat { get; internal set; }
    public Int128 AfterPercent { get; internal set; }
    public Int128 AfterMultiply { get; internal set; }
    public Int128 AfterDiminishing { get; internal set; }
    public long? OverrideValue { get; internal set; }
    public int MinValue { get; internal set; }
    public int MaxValue { get; internal set; }
    public int FinalValue { get; internal set; }

    private readonly List<StatContribution> _contributions = [];

    internal void Add(string source, bool isScaling, EStatOperation op, long amount)
    {
        _contributions.Add(new StatContribution { Source = source, IsScaling = isScaling, Op = op, Amount = amount });
    }
}
