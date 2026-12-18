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
    public required IFormattable Amount { get; init; }
}

/// <summary>
/// An on-demand snapshot of one stat’s calculation. Later changes to the collection do not affect it.
/// </summary>
public sealed class StatBreakdown<TValue> where TValue : struct, IComparable<TValue>, IFormattable
{
    internal StatBreakdown(StatRegistry<TValue> registry, TValue baseValue)
    {
        Registry = registry;
        BaseValue = baseValue;
    }

    internal StatRegistry<TValue> Registry { get; }
    public TValue BaseValue { get; }
    public TValue? FormulaValue { get; internal set; }
    public IReadOnlyList<StatContribution> Contributions => _contributions;
    public IFormattable AfterFlat { get; internal set; } = null!;
    public IFormattable AfterPercent { get; internal set; } = null!;
    public IFormattable AfterMultiply { get; internal set; } = null!;
    public IFormattable AfterDiminishing { get; internal set; } = null!;
    public IFormattable? OverrideValue { get; internal set; }
    public TValue MinValue { get; internal set; }
    public TValue MaxValue { get; internal set; }
    public bool IsClamped { get; internal set; }
    public TValue FinalValue { get; internal set; }

    private readonly List<StatContribution> _contributions = [];

    internal void Add(string source, bool isScaling, EStatOperation op, IFormattable amount)
    {
        _contributions.Add(new StatContribution { Source = source, IsScaling = isScaling, Op = op, Amount = amount });
    }
}
