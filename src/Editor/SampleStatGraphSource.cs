#nullable enable
namespace Lumera.Stats.Editor;

/// <summary>
/// Demonstrates how two inputs affect power and how power determines range.
/// </summary>
internal sealed class SampleStatGraphSource : IStatGraphSource
{
    public string Name => "Sample · Power System";

    public StatGraphData Load()
    {
        var registry = new StatRegistry<double>();
        StatKey cells = registry.Register(new StatDef<double> { Id = "cells", Name = "Cells", DefaultValue = 4, Category = "Inputs" });
        StatKey efficiency = registry.Register(new StatDef<double> { Id = "efficiency", Name = "Efficiency", DefaultValue = 20, Category = "Inputs" });
        StatKey power = registry.Register(new StatDef<double> { Id = "power", Name = "Power", DefaultValue = 50, Category = "Outputs" });
        StatKey range = registry.Register(new StatDef<double> { Id = "range", Name = "Range", Category = "Outputs" });
        registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
        registry.AddScaling(efficiency, power, 1, 1, EStatOperation.Percent);
        registry.AddScaling(power, range, 3, 2, EStatOperation.Flat);
        registry.Freeze();
        return new StatGraphData<double> { Registry = registry };
    }
}
