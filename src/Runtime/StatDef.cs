#nullable enable
namespace Lumera.Stats;

/// <summary>
/// Defines a stat’s ID, display name, project-specific category, default value, and bounds.
/// </summary>
public sealed record StatDef<TValue> where TValue : struct
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Category { get; init; } = "";
    public TValue DefaultValue { get; init; }
    public TValue MinValue { get; init; }
    public TValue? MaxValue { get; init; }
    public int Order { get; init; }
}
