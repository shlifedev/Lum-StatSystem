#nullable enable
using System;

namespace Lumera.Stats;

/// <summary>
/// One stack-local accumulator per stat. Only a requested breakdown boxes working values.
/// </summary>
internal struct SStatCalculation<TValue, TWork, TMath>
    where TValue : struct, IComparable<TValue>, IFormattable
    where TWork : struct, IFormattable, IComparable<TWork>
    where TMath : struct, IStatMath<TValue, TWork>
{
    private TWork _flat;
    private TWork _percent;
    private TWork _diminishing;
    private TWork? _override;
    private TWork? _min;
    private TWork? _max;
    private TMath _product;
    private bool _hasProduct;

    public SStatCalculation()
    {
        _product = new TMath();
    }

    internal void Add(EStatOperation op, TWork amount)
    {
        if (op == EStatOperation.Flat)
        {
            _flat = TMath.Add(_flat, amount);
        }
        else if (op == EStatOperation.Percent)
        {
            _percent = TMath.Add(_percent, amount);
        }
        else
        {
            AddSpecial(op, amount);
        }
    }

    private void AddSpecial(EStatOperation op, TWork amount)
    {
        switch (op)
        {
            case EStatOperation.Multiply:
                _product.Accumulate(amount);
                _hasProduct = true;
                break;
            case EStatOperation.Diminishing:
                _diminishing = TMath.Add(_diminishing, amount);
                break;
            case EStatOperation.Override:
                _override = amount;
                break;
            case EStatOperation.Min:
                if (!_min.HasValue || amount.CompareTo(_min.Value) > 0)
                {
                    _min = amount;
                }
                break;
            case EStatOperation.Max:
                if (!_max.HasValue || amount.CompareTo(_max.Value) < 0)
                {
                    _max = amount;
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(op));
        }
    }

    internal TValue Evaluate(TValue baseValue, StatDef<TValue> def, StatBreakdown<TValue>? breakdown)
    {
        TWork flat = TMath.Add(TMath.Widen(baseValue), _flat);
        TWork percent = TMath.ApplyPercent(flat, _percent);
        if (breakdown == null && !_hasProduct && _diminishing.CompareTo(default) == 0 &&
            !_override.HasValue && !_min.HasValue && !_max.HasValue)
        {
            return TMath.Narrow(percent, def.MinValue, def.MaxValue);
        }

        TWork multiplied = _hasProduct ? _product.ApplyProduct(percent) : percent;
        TWork diminished = _diminishing.CompareTo(default) > 0 ? TMath.Diminish(multiplied, _diminishing) : multiplied;
        TValue max = _max.HasValue ? TMath.Narrow(_max.Value, def.MinValue, def.MaxValue) : def.MaxValue ?? TMath.UpperLimit;
        TValue min = _min.HasValue ? TMath.Narrow(_min.Value, def.MinValue, max) : def.MinValue;
        TWork value = _override ?? diminished;
        TValue result = TMath.Narrow(value, min, max);
        if (breakdown != null)
        {
            breakdown.AfterFlat = flat;
            breakdown.AfterPercent = percent;
            breakdown.AfterMultiply = multiplied;
            breakdown.AfterDiminishing = diminished;
            breakdown.OverrideValue = _override;
            breakdown.MinValue = min;
            breakdown.MaxValue = max;
            breakdown.IsClamped = value.CompareTo(TMath.Widen(min)) < 0 || value.CompareTo(TMath.Widen(max)) > 0;
            breakdown.FinalValue = result;
        }

        return result;
    }
}
