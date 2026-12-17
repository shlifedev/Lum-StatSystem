#nullable enable
using System;
using System.Collections.Generic;

namespace Lumera.Stats;

/// <summary>
/// Records the modifier source or source stat ID and the amount used in this calculation.
/// </summary>
public readonly record struct StatContribution
{
    public required string Source { get; init; }
    public required bool IsScaling { get; init; }
    public required EStatOperation Op { get; init; }
    public required long Amount { get; init; }
}

/// <summary>
/// An on-demand snapshot of one stat’s calculation. Later changes to the collection do not affect it.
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
    public int? FormulaValue { get; internal set; }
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
