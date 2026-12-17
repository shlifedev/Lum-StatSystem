#nullable enable
namespace Lumera.Stats.Editor;

/// <summary>
/// 별도 데이터가 없는 프로젝트에서도 두 입력의 합류와 연쇄 계산을 실험할 수 있는 예제다.
/// </summary>
internal sealed class SampleStatGraphSource : IStatGraphSource
{
    public string Name => "예제 · 동력 장치";

    public StatGraphData Load()
    {
        var registry = new StatRegistry();
        StatKey cells = registry.Register(new StatDef { Id = "cells", Name = "전지 수", DefaultValue = 4, Category = "입력" });
        StatKey efficiency = registry.Register(new StatDef { Id = "efficiency", Name = "효율", DefaultValue = 20, Category = "입력" });
        StatKey power = registry.Register(new StatDef { Id = "power", Name = "출력", DefaultValue = 50, Category = "결과" });
        StatKey range = registry.Register(new StatDef { Id = "range", Name = "주행 거리", Category = "결과" });
        registry.AddScaling(cells, power, 1, 10, EStatOperation.Flat);
        registry.AddScaling(efficiency, power, 1, 1, EStatOperation.Percent);
        registry.AddScaling(power, range, 3, 2, EStatOperation.Flat);
        registry.Freeze();
        return new StatGraphData { Registry = registry };
    }
}
