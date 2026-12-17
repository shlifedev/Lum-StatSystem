#nullable enable
using System.Collections.Generic;

namespace Lumera.Stats.Editor;

/// <summary>
/// Stat Graph discovers implementations in Editor assemblies that have a public parameterless constructor.
/// Each load supplies independent definitions. The graph keeps the source read-only.
/// </summary>
public interface IStatGraphSource
{
    string Name { get; }
    StatGraphData Load();
}

/// <summary>
/// Provides a frozen registry, optional simulation values by stat ID, and display names by category.
/// </summary>
public readonly record struct StatGraphData
{
    public required StatRegistry Registry { get; init; }
    public IReadOnlyDictionary<string, int>? BaseValues { get; init; }
    public IReadOnlyDictionary<string, string>? CategoryNames { get; init; }
}
