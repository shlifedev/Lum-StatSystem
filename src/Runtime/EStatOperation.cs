#nullable enable
namespace Lumera.Stats;

/// <summary>
/// Operations run in declaration order, from flat additions through the final bounds.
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
