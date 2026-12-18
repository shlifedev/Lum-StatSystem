#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// Applies <c>Amount</c> to <c>Target</c> for each full group of <c>Per</c> units in the final <c>Source</c> value.
/// </summary>
public readonly record struct StatScalingRule<TValue> where TValue : struct, IComparable<TValue>, IFormattable
{
    public required StatKey Source { get; init; }
    public required StatKey Target { get; init; }
    public required TValue Per { get; init; }
    public required TValue Amount { get; init; }
    public required EStatOperation Op { get; init; }

    /// <summary>
    /// Returns the exact contribution in the registry's working type, or null for an inactive link.
    /// </summary>
    public IFormattable? GetAmount(TValue sourceValue) =>
        ((StatRegistry<TValue>)Source.Registry).Engine.GetAmount(this, sourceValue);
}
