#nullable enable
using System;
using System.Text;

namespace Lumera.Stats;

/// <summary>
/// 계산 내역과 수정치를 편집기와 게임 화면에서 같은 단위로 읽을 수 있게 표시한다.
/// </summary>
public static class StatText
{
    public static string GetOperationName(EStatOperation op) => op switch
    {
        EStatOperation.Flat => "고정값",
        EStatOperation.Percent => "합산율",
        EStatOperation.Multiply => "곱연산",
        EStatOperation.Diminishing => "점감",
        EStatOperation.Override => "덮어쓰기",
        EStatOperation.Min => "하한",
        EStatOperation.Max => "상한",
        _ => throw new ArgumentOutOfRangeException(nameof(op))
    };

    public static string FormatAmount(EStatOperation op, long amount) => op switch
    {
        EStatOperation.Flat => $"{amount:+0;-0;0}",
        EStatOperation.Percent => $"{amount:+0;-0;0}%",
        EStatOperation.Multiply => $"×{1m + amount / 100m:0.##}",
        EStatOperation.Diminishing => $"점감 k={StatModifier.GetDiminishingCoefficient(amount):0.##}",
        EStatOperation.Override => $"={amount}",
        EStatOperation.Min => $"하한 {amount}",
        EStatOperation.Max => $"상한 {amount}",
        _ => throw new ArgumentOutOfRangeException(nameof(op))
    };

    /// <summary>
    /// 연산 단계마다 적용한 출처와 수치, 최종 제한으로 달라진 값을 표시한다.
    /// </summary>
    public static string FormatBreakdown(StatBreakdown breakdown, string separator)
    {
        var builder = new StringBuilder($"기본 {breakdown.BaseValue}");
        AppendStage(EStatOperation.Flat, breakdown.AfterFlat);
        AppendStage(EStatOperation.Percent, breakdown.AfterPercent);
        AppendStage(EStatOperation.Multiply, breakdown.AfterMultiply);
        AppendStage(EStatOperation.Diminishing, breakdown.AfterDiminishing);
        AppendStage(EStatOperation.Override, breakdown.OverrideValue ?? 0);
        AppendStage(EStatOperation.Min, breakdown.MinValue);
        AppendStage(EStatOperation.Max, breakdown.MaxValue);
        if ((breakdown.OverrideValue ?? breakdown.AfterDiminishing) != breakdown.FinalValue)
        {
            builder.Append($"{separator}범위 적용 → {breakdown.FinalValue}");
        }

        return builder.ToString();

        void AppendStage(EStatOperation op, Int128 result)
        {
            bool found = false;
            for (int i = 0; i < breakdown.Contributions.Count; i++)
            {
                StatContribution entry = breakdown.Contributions[i];
                if (entry.Op != op)
                {
                    continue;
                }

                string name = entry.IsScaling
                    ? breakdown.Registry.GetDef(breakdown.Registry.GetKey(entry.Source)).Name
                    : entry.Source;
                builder.Append($"{(found ? ", " : separator)}{name} {FormatAmount(op, entry.Amount)}");
                found = true;
            }

            if (found && op is not (EStatOperation.Min or EStatOperation.Max or EStatOperation.Override))
            {
                builder.Append($" → {result}");
            }
        }
    }
}
