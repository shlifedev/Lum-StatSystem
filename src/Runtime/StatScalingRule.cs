#nullable enable
namespace Lumera.Stats;

/// <summary>
/// Applies <c>Amount</c> to <c>Target</c> for each full group of <c>Per</c> units in the final <c>Source</c> value.
/// </summary>
public readonly record struct StatScalingRule
{
    public required StatKey Source { get; init; }
    public required StatKey Target { get; init; }
    public required int Per { get; init; }
    public required int Amount { get; init; }
    public required EStatOperation Op { get; init; }

    /// <summary>
    /// Returns the scaled amount, or null for zero whole groups or a negative diminishing coefficient.
    /// </summary>
    public long? GetAmount(int sourceValue)
    {
        long units = sourceValue / Per;
        return units == 0 || (Op == EStatOperation.Diminishing && units < 0) ? null : units * Amount;
    }
}
