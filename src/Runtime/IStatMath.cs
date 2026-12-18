#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// Numeric primitives for a registry. Default values must represent zero. A fresh TMath accumulates
/// multiply factors for one evaluation. The engine owns stage order, dependencies and overrides.
/// </summary>
public interface IStatMath<TValue, TWork> where TValue : struct where TWork : struct
{
    static abstract TValue UpperLimit { get; }
    static abstract bool IsFinite(TValue value);
    static abstract TWork Widen(TValue value);
    static abstract TValue Narrow(TWork value, TValue min, TValue? max);
    static abstract TWork Add(TWork left, TWork right);
    static abstract bool TryScale(TValue source, TValue per, TValue amount, EStatOperation op, out TWork result);
    static abstract TWork ApplyPercent(TWork value, TWork percent);
    static abstract TWork Diminish(TWork value, TWork coefficient);
    void Accumulate(TWork percent);
    TWork ApplyProduct(TWork value);
}

/// <summary>
/// Implements custom arithmetic with the same storage and working type.
/// </summary>
public interface IStatMath<TValue> : IStatMath<TValue, TValue> where TValue : struct
{
}

internal abstract class StatEngine<TValue> where TValue : struct, IComparable<TValue>, IFormattable
{
    internal static StatEngine<TValue> Default()
    {
        if (typeof(TValue) == typeof(int))
        {
            return (StatEngine<TValue>)(object)new StatEngine<int, Int128, Int32Math>();
        }
        if (typeof(TValue) == typeof(float))
        {
            return (StatEngine<TValue>)(object)new StatEngine<float, double, RealMath<float>>();
        }
        if (typeof(TValue) == typeof(double))
        {
            return (StatEngine<TValue>)(object)new StatEngine<double, double, RealMath<double>>();
        }
        throw new NotSupportedException($"Use StatRegistry<{typeof(TValue).Name}>.Create<TMath>() to supply arithmetic.");
    }

    internal abstract bool IsFinite(TValue value);
    internal bool IsPositive(TValue value) => IsFinite(value) && value.CompareTo(default) > 0;
    internal bool IsValid(EStatOperation op, TValue amount) =>
        Enum.IsDefined(op) && IsFinite(amount) && (op != EStatOperation.Diminishing || amount.CompareTo(default) >= 0);

    internal static bool IsNeutral(EStatOperation op, TValue amount) =>
        amount.CompareTo(default) == 0 && op is not (EStatOperation.Override or EStatOperation.Min or EStatOperation.Max);

    internal abstract IFormattable? GetAmount(StatScalingRule<TValue> rule, TValue value);
    internal abstract void Recalculate(StatCollection<TValue> values);
    internal abstract void Describe(StatCollection<TValue> values, int index, StatBreakdown<TValue> breakdown);
}

// Dispatch once per recalculation. The closed generic loop uses constrained arithmetic without boxing.
internal sealed class StatEngine<TValue, TWork, TMath> : StatEngine<TValue>
    where TValue : struct, IComparable<TValue>, IFormattable
    where TWork : struct, IFormattable, IComparable<TWork>
    where TMath : struct, IStatMath<TValue, TWork>
{
    internal override bool IsFinite(TValue value) => TMath.IsFinite(value);
    internal override IFormattable? GetAmount(StatScalingRule<TValue> rule, TValue value) =>
        TMath.TryScale(value, rule.Per, rule.Amount, rule.Op, out TWork amount) ? amount : null;
    internal override void Recalculate(StatCollection<TValue> values) => values.Recalculate<TWork, TMath>();
    internal override void Describe(StatCollection<TValue> values, int index, StatBreakdown<TValue> breakdown) =>
        values.Describe<TWork, TMath>(index, breakdown);
}
