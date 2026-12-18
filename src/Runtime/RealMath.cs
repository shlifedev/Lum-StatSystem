#nullable enable
using System;
using System.Numerics;

namespace Lumera.Stats;

internal struct RealMath<TValue> : IStatMath<TValue, double>
    where TValue : struct, IFloatingPointIeee754<TValue>, IMinMaxValue<TValue>
{
    private double _product;
    private bool _started;

    public static TValue UpperLimit => TValue.MaxValue;
    public static bool IsFinite(TValue value) => TValue.IsFinite(value);
    public static double Widen(TValue value) => double.CreateChecked(value);
    public static TValue Narrow(double value, TValue min, TValue? max) =>
        TValue.CreateChecked(Math.Clamp(Check(value), Widen(min), Widen(max ?? UpperLimit)));

    public static double Add(double left, double right) => Check(left + right);

    public static bool TryScale(TValue source, TValue per, TValue amount, EStatOperation op, out double result)
    {
        double quotient = Check(Widen(source) / Widen(per));
        // Snap only a one-ULP shortfall at a step boundary (e.g. 0.3 / 0.1).
        double magnitude = Math.Abs(quotient);
        double next = Math.Ceiling(magnitude);
        double tolerance = typeof(TValue) == typeof(float) && next <= float.MaxValue
            ? next - MathF.BitDecrement((float)next)
            : next - Math.BitDecrement(next);
        double units = Math.CopySign(next - magnitude <= tolerance ? next : Math.Truncate(magnitude), quotient);
        result = Check(units * Widen(amount));
        return units != 0 && (op != EStatOperation.Diminishing || units > 0);
    }

    public static double ApplyPercent(double value, double percent)
    {
        if (percent == 0)
        {
            return value;
        }

        // Divide last for exact small products. Scale the rate first when the intermediate overflows.
        double rate = 100 + percent;
        double product = value * rate;
        return double.IsFinite(product) ? product / 100 : Check(value * (rate / 100));
    }

    public static double Diminish(double value, double coefficient) => value * -double.ExpM1(-coefficient / 100);

    public void Accumulate(double percent)
    {
        _product = ApplyPercent(_started ? _product : 1, percent);
        _started = true;
    }

    public readonly double ApplyProduct(double value) => Check(value * _product);

    private static double Check(double value) => double.IsFinite(value)
        ? value : throw new ArithmeticException("A stat calculation produced a non-finite number.");
}
