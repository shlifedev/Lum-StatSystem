#nullable enable
namespace Lumera.Stats;

/// <summary>
/// <c>Source</c> 최종값 <c>Per</c> 단위(정수 나눗셈)마다 <c>Target</c>에 <c>Amount</c>를 적용하는 능력치 연동 규칙이다.
/// </summary>
public readonly record struct StatScalingRule
{
    public required StatKey Source { get; init; }
    public required StatKey Target { get; init; }
    public required int Per { get; init; }
    public required int Amount { get; init; }
    public required EStatOperation Op { get; init; }

    /// <summary>
    /// 완성한 단위 수에 따른 연산 입력을 구한다. 단위 미달과 음수 점감 계수는 적용하지 않는다.
    /// </summary>
    public long? GetAmount(int sourceValue)
    {
        long units = sourceValue / Per;
        return units == 0 || (Op == EStatOperation.Diminishing && units < 0) ? null : units * Amount;
    }
}
