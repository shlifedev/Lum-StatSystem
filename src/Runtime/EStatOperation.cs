#nullable enable
namespace Lumera.Stats;

/// <summary>
/// 고정값과 합산율을 적용한 뒤 개별 배율, 점감, 덮어쓰기, 상하한 순으로 계산한다.
/// </summary>
public enum EStatOperation : byte
{
    Flat = 0,
    Percent = 1,
    Multiply = 2,
    Diminishing = 3,
    Override = 4,
    Min = 5,
    Max = 6
}
