#nullable enable

namespace Lumera.Stats;

/// <summary>
/// Applies one operation to a stat. A new amount replaces the previous one for the same source, stat, and operation.
/// </summary>
public readonly record struct StatModifier<TValue> where TValue : struct
{
    public required string Source { get; init; }
    public required StatKey Stat { get; init; }
    public required TValue Amount { get; init; }
    public EStatOperation Op { get; init; } = EStatOperation.Flat;

    public StatModifier()
    {
    }
}
