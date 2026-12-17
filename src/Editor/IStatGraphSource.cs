#nullable enable
using System.Collections.Generic;

namespace Lumera.Stats.Editor;

/// <summary>
/// 프로젝트의 Editor 어셈블리에 공개 무인자 생성자를 둔 구현을 추가하면 그래프 창에서 자동으로 찾는다.
/// 매번 독립된 정의를 읽으며 그래프 창은 원본을 수정하지 않는다.
/// </summary>
public interface IStatGraphSource
{
    string Name { get; }
    StatGraphData Load();
}

/// <summary>
/// 고정된 스탯 정의와 시뮬레이션 초기값, 분류의 표시 이름을 제공한다. 사전의 키는 각각 스탯 ID와 분류다.
/// </summary>
public readonly record struct StatGraphData
{
    public required StatRegistry Registry { get; init; }
    public IReadOnlyDictionary<string, int>? BaseValues { get; init; }
    public IReadOnlyDictionary<string, string>? CategoryNames { get; init; }
}
