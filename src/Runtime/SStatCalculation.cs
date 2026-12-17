#nullable enable
using System;
using System.Numerics;

namespace Lumera.Stats;

/// <summary>
/// Accumulates scaling and modifiers for one stat. The multiply stage truncates only after combining all factors.
/// </summary>
internal struct SStatCalculation
{
    private Int128 _flat;
    private Int128 _percent;
    private Int128 _numerator;
    private Int128 _denominator;
    private BigInteger _wideNumerator;
    private BigInteger _wideDenominator;
    private bool _isWide;
    private Int128 _diminishing;
    private long? _override;
    private long? _min;
    private long? _max;

    internal void Add(EStatOperation op, long amount)
    {
        if (op == EStatOperation.Flat)
        {
            _flat += amount;
        }
        else if (op == EStatOperation.Percent)
        {
            _percent += amount;
        }
        else
        {
            AddSpecial(op, amount);
        }
    }

    private void AddSpecial(EStatOperation op, long amount)
    {
        switch (op)
        {
            case EStatOperation.Multiply:
                if (_isWide)
                {
                    _wideNumerator *= 100 + amount;
                    _wideDenominator *= 100;
                    break;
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

                break;
            case EStatOperation.Diminishing:
                _diminishing += amount;
                break;
            case EStatOperation.Override:
                _override = amount;
                break;
            case EStatOperation.Min:
                _min = Math.Max(_min ?? long.MinValue, amount);
                break;
            case EStatOperation.Max:
                _max = Math.Min(_max ?? long.MaxValue, amount);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(op));
        }
    }

    internal readonly int Evaluate(int baseValue, StatDef def, StatBreakdown? breakdown)
    {
        Int128 flat = baseValue + _flat;
        Int128 rate = 100 + _percent;
        // Combining multiple scaling rules can push the intermediate product beyond the Int128 range.
        Int128 percent = flat >= long.MinValue && flat <= long.MaxValue && rate >= long.MinValue && rate <= long.MaxValue
            ? flat * rate / 100
            : Int128.CreateSaturating((BigInteger)flat * (BigInteger)rate / 100);
        if (breakdown == null && _denominator == 0 && _diminishing == 0 && !_override.HasValue && !_min.HasValue && !_max.HasValue)
        {
            return (int)Int128.Clamp(percent, def.MinValue, def.MaxValue ?? int.MaxValue);
        }

        return EvaluateRemaining(flat, percent, def, breakdown);
    }

    private readonly int EvaluateRemaining(Int128 flat, Int128 percent, StatDef def, StatBreakdown? breakdown)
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

        // Coefficients use hundredths. Repeating the same coefficient n times gives an exponent of −k × n.
        Int128 diminished = multiplied;
        if (_diminishing > 0)
        {
            double factor = 1 - Math.Exp(-StatModifier.GetDiminishingCoefficient(_diminishing));
            diminished = Int128.CreateSaturating(Math.Truncate((double)multiplied * factor));
        }

        int limit = def.MaxValue ?? int.MaxValue;
        int max = (int)Math.Clamp(_max ?? limit, def.MinValue, limit);
        int min = (int)Math.Clamp(_min ?? def.MinValue, def.MinValue, max);
        Int128 value = _override.HasValue ? _override.Value : diminished;
        int result = (int)Int128.Clamp(value, min, max);
        if (breakdown != null)
        {
            breakdown.AfterFlat = flat;
            breakdown.AfterPercent = percent;
            breakdown.AfterMultiply = multiplied;
            breakdown.AfterDiminishing = diminished;
            breakdown.OverrideValue = _override;
            breakdown.MinValue = min;
            breakdown.MaxValue = max;
            breakdown.FinalValue = result;
        }

        return result;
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
