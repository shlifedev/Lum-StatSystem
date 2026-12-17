#nullable enable
namespace Lumera.Stats;

/// <summary>
/// 스탯의 식별자, 표시 정보, 초기값과 허용 범위를 정의한다. 분류는 프로젝트가 정한다.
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
