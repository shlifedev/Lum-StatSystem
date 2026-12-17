#nullable enable
namespace Lumera.Stats;

/// <summary>
/// Defines a stat’s ID, display name, project-specific category, default value, and bounds.
/// </summary>
public sealed record StatDef
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string Category { get; init; } = "";
    public int DefaultValue { get; init; }
    public int MinValue { get; init; }
    public int? MaxValue { get; init; }
    public int Order { get; init; }
}
