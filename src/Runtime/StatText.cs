#nullable enable
using System;
using System.Text;

namespace Lumera.Stats;

/// <summary>
/// Optional label overrides for amounts and breakdowns. Unspecified labels use English.
/// </summary>
public readonly record struct StatTextLabels
{
    public bool ShouldUseStatIds { get; init; }
    public string? Base { get; init; }
    public string? Clamped { get; init; }
    public string? DiminishingCoefficient { get; init; }
    public string? Min { get; init; }
    public string? Max { get; init; }
}

/// <summary>
/// Formats modifiers and calculation stages using English labels unless the caller supplies its own.
/// </summary>
public static class StatText
{
    public static string GetOperationName(EStatOperation op) =>
        Enum.GetName(op) ?? throw new ArgumentOutOfRangeException(nameof(op));

    public static string FormatAmount(EStatOperation op, long amount, StatTextLabels labels = default) => op switch
    {
        EStatOperation.Flat => $"{amount:+0;-0;0}",
        EStatOperation.Percent => $"{amount:+0;-0;0}%",
        EStatOperation.Multiply => $"×{1m + amount / 100m:0.##}",
        EStatOperation.Diminishing => $"{labels.DiminishingCoefficient ?? "Diminishing k"}={StatModifier.GetDiminishingCoefficient(amount):0.##}",
        EStatOperation.Override => $"={amount}",
        EStatOperation.Min => $"{labels.Min ?? "Min"} {amount}",
        EStatOperation.Max => $"{labels.Max ?? "Max"} {amount}",
        _ => throw new ArgumentOutOfRangeException(nameof(op))
    };

    /// <summary>
    /// Lists contributions by stage and shows the clamped value when the bounds change the result.
    /// </summary>
    public static string FormatBreakdown(StatBreakdown breakdown, string separator, StatTextLabels labels = default)
    {
        var builder = new StringBuilder($"{labels.Base ?? "Base"} {breakdown.BaseValue}");
        AppendStage(EStatOperation.Flat, breakdown.AfterFlat);
        AppendStage(EStatOperation.Percent, breakdown.AfterPercent);
        AppendStage(EStatOperation.Multiply, breakdown.AfterMultiply);
        AppendStage(EStatOperation.Diminishing, breakdown.AfterDiminishing);
        AppendStage(EStatOperation.Override, breakdown.OverrideValue ?? 0);
        AppendStage(EStatOperation.Min, breakdown.MinValue);
        AppendStage(EStatOperation.Max, breakdown.MaxValue);
        if ((breakdown.OverrideValue ?? breakdown.AfterDiminishing) != breakdown.FinalValue)
        {
            builder.Append($"{separator}{labels.Clamped ?? "Clamped"} → {breakdown.FinalValue}");
        }

        return builder.ToString();

        void AppendStage(EStatOperation op, Int128 result)
        {
            bool found = false;
            if (op == EStatOperation.Flat && breakdown.FormulaValue is int value)
            {
                builder.Append($"{separator}ƒ {FormatAmount(op, value, labels)}");
                found = true;
            }
            for (int i = 0; i < breakdown.Contributions.Count; i++)
            {
                StatContribution entry = breakdown.Contributions[i];
                if (entry.Op != op)
                {
                    continue;
                }

                string name = entry.IsScaling && !labels.ShouldUseStatIds
                    ? breakdown.Registry.GetDef(breakdown.Registry.GetKey(entry.Source)).Name
                    : entry.Source;
                builder.Append($"{(found ? ", " : separator)}{name} {FormatAmount(op, entry.Amount, labels)}");
                found = true;
            }

            if (found && op is not (EStatOperation.Min or EStatOperation.Max or EStatOperation.Override))
            {
                builder.Append($" → {result}");
            }
        }
    }
}
