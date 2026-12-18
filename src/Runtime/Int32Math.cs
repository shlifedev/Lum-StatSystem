#nullable enable
using System;
using System.Numerics;

namespace Lumera.Stats;

internal struct Int32Math : IStatMath<int, Int128>
{
    private Int128 _numerator;
    private Int128 _denominator;
    private BigInteger _wideNumerator;
    private BigInteger _wideDenominator;
    private bool _isWide;

    public static int UpperLimit => int.MaxValue;
    public static bool IsFinite(int value) => true;
    public static Int128 Widen(int value) => value;
    public static int Narrow(Int128 value, int min, int? max) => (int)Int128.Clamp(value, min, max ?? int.MaxValue);
    public static Int128 Add(Int128 left, Int128 right) => left + right;

    public static bool TryScale(int source, int per, int amount, EStatOperation op, out Int128 result)
    {
        long units = source / per;
        result = units * amount;
        return units != 0 && (op != EStatOperation.Diminishing || units > 0);
    }

    public static Int128 Diminish(Int128 value, Int128 coefficient) =>
        Int128.CreateSaturating(Math.Truncate((double)value * (1 - Math.Exp(-(double)coefficient / 100))));

    public static Int128 ApplyPercent(Int128 flat, Int128 percent)
    {
        Int128 rate = 100 + percent;
        // Combining multiple scaling rules can push the intermediate product beyond the Int128 range.
        return flat >= long.MinValue && flat <= long.MaxValue && rate >= long.MinValue && rate <= long.MaxValue
            ? flat * rate / 100
            : Int128.CreateSaturating((BigInteger)flat * (BigInteger)rate / 100);
    }

    public void Accumulate(Int128 amount)
    {
        if (_isWide)
        {
            _wideNumerator *= 100 + amount;
            _wideDenominator *= 100;
            return;
        }

        if (_denominator == 0)
        {
            _numerator = 1;
            _denominator = 1;
        }

        // Stay in Int128 while the factors fit so that the common case allocates nothing.
        if (TryMultiply(_numerator, 100 + amount, out Int128 numerator) && TryMultiply(_denominator, 100, out Int128 denominator))
        {
            _numerator = numerator;
            _denominator = denominator;
        }
        else
        {
            _isWide = true;
            _wideNumerator = (BigInteger)_numerator * (100 + amount);
            _wideDenominator = (BigInteger)_denominator * 100;
        }
    }

    public readonly Int128 ApplyProduct(Int128 percent)
    {
        Int128 multiplied = percent;
        if (_denominator != 0)
        {
            if (!_isWide && TryMultiply(percent, _numerator, out Int128 product))
            {
                multiplied = product / _denominator;
            }
            else
            {
                BigInteger numerator = _isWide ? _wideNumerator : _numerator;
                BigInteger denominator = _isWide ? _wideDenominator : _denominator;
                multiplied = Int128.CreateSaturating((BigInteger)percent * numerator / denominator);
            }
        }
        return multiplied;
    }

    // Rejects conservatively by bit length, so a true result always fits in Int128.
    private static bool TryMultiply(Int128 left, Int128 right, out Int128 result)
    {
        UInt128 leftSize = (UInt128)(left < 0 ? -left : left);
        UInt128 rightSize = (UInt128)(right < 0 ? -right : right);
        int bits = 256 - (int)UInt128.LeadingZeroCount(leftSize) - (int)UInt128.LeadingZeroCount(rightSize);
        if (bits > 126)
        {
            result = default;
            return false;
        }

        result = left * right;
        return true;
    }
}
