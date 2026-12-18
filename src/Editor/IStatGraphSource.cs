#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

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
/// A frozen stat source for Unity and the web. Graph controls use doubles, calculations use the source type.
/// </summary>
public abstract class StatGraphData
{
    private protected StatGraphData() { }
    public IReadOnlyDictionary<string, string>? CategoryNames { get; init; }
    internal abstract GraphRegistry Open();
    internal abstract IEnumerable<KeyValuePair<string, double>> Inputs { get; }
}

/// <summary>
/// Supplies int, float or double stats and optional simulation inputs keyed by stat ID.
/// </summary>
public sealed class StatGraphData<TValue> : StatGraphData where TValue : struct, INumber<TValue>, IMinMaxValue<TValue>
{
    public required StatRegistry<TValue> Registry { get; init; }
    public IReadOnlyDictionary<string, TValue>? BaseValues { get; init; }
    internal override IEnumerable<KeyValuePair<string, double>> Inputs =>
        BaseValues?.Select(p => KeyValuePair.Create(p.Key, double.CreateChecked(p.Value))) ?? [];

    internal override GraphRegistry Open()
    {
        if (Registry == null || !Registry.IsFrozen || Registry.Count == 0)
        {
            throw new InvalidOperationException(StatGraphText.Current.ErrorRegistryRequired);
        }
        return new GraphRegistry<TValue>(Registry);
    }
}
