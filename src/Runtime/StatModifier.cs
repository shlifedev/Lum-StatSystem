#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// Applies one operation to a stat. A new amount replaces the previous one for the same source, stat, and operation.
/// </summary>
public readonly record struct StatModifier
{
    public required string Source { get; init; }
    public required StatKey Stat { get; init; }
    public required int Amount { get; init; }
    public EStatOperation Op { get; init; } = EStatOperation.Flat;

    public StatModifier()
    {
    }

    internal static double GetDiminishingCoefficient(Int128 amount) => (double)amount / 100;

    public static bool IsValid(EStatOperation op, int amount) =>
        Enum.IsDefined(op) && (op != EStatOperation.Diminishing || amount >= 0);

    public static bool IsNeutral(EStatOperation op, int amount) =>
        amount == 0 && op is not (EStatOperation.Override or EStatOperation.Min or EStatOperation.Max);
}
