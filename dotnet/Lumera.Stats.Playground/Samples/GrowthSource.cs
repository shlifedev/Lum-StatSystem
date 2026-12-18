#nullable enable
using Lumera.Stats.Editor;

namespace Lumera.Stats.Playground.Samples;

/// <summary>
/// Each sample loads an independent registry in declaration order.
/// </summary>
internal abstract class GrowthSource(string name) : IStatGraphSource
{
    public string Name => name;

    public StatGraphData Load()
    {
        var registry = new StatRegistry<int>();
        Register(registry);
        registry.Freeze();
        return new StatGraphData<int> { Registry = registry };
    }

    protected abstract void Register(StatRegistry<int> registry);

    protected static StatKey Stat(StatRegistry<int> registry, string category, string id, string name,
        int value = 0, int min = 0, int? max = null) =>
        registry.Register(new StatDef<int>
        {
            Id = id,
            Name = name,
            Category = category,
            Order = registry.Count,
            DefaultValue = value,
            MinValue = min,
            MaxValue = max
        });
}
