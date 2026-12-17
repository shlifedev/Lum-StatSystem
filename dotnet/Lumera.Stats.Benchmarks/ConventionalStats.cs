#nullable enable
using System;
using System.Collections.Generic;
using Lumera.Stats;

namespace Lumera.Stats.Benchmarks;

internal enum EManualStat : byte
{
    Str = 0,
    Vit = 1,
    Atk = 2,
    Hp = 3,
    Crit = 4
}

internal readonly record struct ManualModifier
{
    public required string Source { get; init; }
    public required EManualStat Stat { get; init; }
    public required int Amount { get; init; }
    public EStatOperation Op { get; init; } = EStatOperation.Flat;

    public ManualModifier()
    {
    }
}

/// <summary>
/// Handwritten RPG stat block with cached values, dirty tracking, and source-tagged modifiers.
/// Implements the exact same 5-stat scaling rules and bounds as the Lumera benchmark registry.
/// </summary>
internal sealed class ConventionalStats
{
    private int _baseStr = 10;
    private int _baseVit = 10;
    private int _baseAtk = 5;
    private int _baseHp = 50;
    private int _baseCrit = 5;

    private int _str;
    private int _vit;
    private int _atk;
    private int _hp;
    private int _crit;
    private bool _isDirty = true;

    private readonly List<ManualModifier> _modifiers = new(8);

    public int Get(EManualStat stat)
    {
        if (_isDirty)
        {
            Recalculate();
        }

        return stat switch
        {
            EManualStat.Str => _str,
            EManualStat.Vit => _vit,
            EManualStat.Atk => _atk,
            EManualStat.Hp => _hp,
            EManualStat.Crit => _crit,
            _ => throw new ArgumentOutOfRangeException(nameof(stat))
        };
    }

    public void SetBase(EManualStat stat, int value)
    {
        ref int slot = ref GetBaseRef(stat);
        if (slot == value)
        {
            return;
        }

        slot = value;
        _isDirty = true;
    }

    public bool ApplyModifiers(ReadOnlySpan<ManualModifier> modifiers, string? removeSource = null)
    {
        bool changed = false;
        if (removeSource != null)
        {
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (_modifiers[i].Source == removeSource)
                {
                    _modifiers.RemoveAt(i);
                    changed = true;
                }
            }
        }

        foreach (ManualModifier modifier in modifiers)
        {
            changed |= SetModifier(modifier);
        }

        if (changed)
        {
            _isDirty = true;
        }

        return changed;
    }

    private ref int GetBaseRef(EManualStat stat)
    {
        switch (stat)
        {
            case EManualStat.Str:
                return ref _baseStr;
            case EManualStat.Vit:
                return ref _baseVit;
            case EManualStat.Atk:
                return ref _baseAtk;
            case EManualStat.Hp:
                return ref _baseHp;
            case EManualStat.Crit:
                return ref _baseCrit;
            default:
                throw new ArgumentOutOfRangeException(nameof(stat));
        }
    }

    private bool SetModifier(ManualModifier modifier)
    {
        for (int i = 0; i < _modifiers.Count; i++)
        {
            ManualModifier existing = _modifiers[i];
            if (existing.Source != modifier.Source || existing.Stat != modifier.Stat || existing.Op != modifier.Op)
            {
                continue;
            }

            if (existing.Amount == modifier.Amount)
            {
                return false;
            }

            if (modifier.Amount == 0 && modifier.Op is not (EStatOperation.Override or EStatOperation.Min or EStatOperation.Max))
            {
                _modifiers.RemoveAt(i);
                return true;
            }

            _modifiers[i] = modifier;
            return true;
        }

        if (modifier.Amount == 0 && modifier.Op is not (EStatOperation.Override or EStatOperation.Min or EStatOperation.Max))
        {
            return false;
        }

        _modifiers.Add(modifier);
        return true;
    }

    private void Recalculate()
    {
        // Manual topological order: Str, Vit -> Atk, Hp -> Crit.
        _str = Evaluate(EManualStat.Str, _baseStr, extraFlat: 0, extraPercent: 0, minBound: 0, maxBound: int.MaxValue);
        _vit = Evaluate(EManualStat.Vit, _baseVit, extraFlat: 0, extraPercent: 0, minBound: 0, maxBound: int.MaxValue);

        long atkFromStr = (long)_str * 2;
        _atk = Evaluate(EManualStat.Atk, _baseAtk, extraFlat: atkFromStr, extraPercent: 0, minBound: 0, maxBound: int.MaxValue);

        long hpFromVit = (long)_vit * 10;
        long hpPercentFromStr = (long)(_str / 5) * 5;
        _hp = Evaluate(EManualStat.Hp, _baseHp, extraFlat: hpFromVit, extraPercent: hpPercentFromStr, minBound: 1, maxBound: int.MaxValue);

        long critFromAtk = _atk / 10;
        _crit = Evaluate(EManualStat.Crit, _baseCrit, extraFlat: critFromAtk, extraPercent: 0, minBound: 0, maxBound: 100);

        _isDirty = false;
    }

    private int Evaluate(EManualStat stat, int baseValue, long extraFlat, long extraPercent, int minBound, int maxBound)
    {
        long flat = extraFlat;
        long percent = extraPercent;
        long mulNumerator = 1;
        long mulDenominator = 1;
        bool hasMultiply = false;
        long? overrideValue = null;
        long? minMod = null;
        long? maxMod = null;

        for (int i = 0; i < _modifiers.Count; i++)
        {
            ManualModifier mod = _modifiers[i];
            if (mod.Stat != stat)
            {
                continue;
            }

            switch (mod.Op)
            {
                case EStatOperation.Flat:
                    flat += mod.Amount;
                    break;
                case EStatOperation.Percent:
                    percent += mod.Amount;
                    break;
                case EStatOperation.Multiply:
                    mulNumerator *= 100 + mod.Amount;
                    mulDenominator *= 100;
                    hasMultiply = true;
                    break;
                case EStatOperation.Override:
                    overrideValue = mod.Amount;
                    break;
                case EStatOperation.Min:
                    minMod = Math.Max(minMod ?? long.MinValue, mod.Amount);
                    break;
                case EStatOperation.Max:
                    maxMod = Math.Min(maxMod ?? long.MaxValue, mod.Amount);
                    break;
            }
        }

        long value = (baseValue + flat) * (100 + percent) / 100;
        if (hasMultiply)
        {
            value = value * mulNumerator / mulDenominator;
        }

        if (overrideValue.HasValue)
        {
            value = overrideValue.Value;
        }

        int max = (int)Math.Clamp(maxMod ?? maxBound, minBound, maxBound);
        int min = (int)Math.Clamp(minMod ?? minBound, minBound, max);
        return (int)Math.Clamp(value, min, max);
    }
}
