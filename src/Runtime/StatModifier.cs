#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// 한 출처가 한 능력치에 적용하는 연산이다. 같은 출처·능력치·연산의 수치는 교체한다.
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
