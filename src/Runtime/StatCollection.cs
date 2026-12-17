#nullable enable
using System;
using System.Collections.Generic;

namespace Lumera.Stats;

/// <summary>
/// Holds per-instance base values and modifiers for a frozen <c>StatRegistry</c> and evaluates them on demand.
/// Live values, previews, and breakdowns use the same dependency order.
/// </summary>
public sealed class StatCollection
{
    private readonly StatRegistry _registry;
    private readonly int[] _baseValues;
    private readonly List<StatModifier>?[] _modifiers;
    private readonly int[] _cachedFinal;
    private bool _isDirty = true;

    public StatRegistry Registry => _registry;

    /// <summary>
    /// Enumerates active modifiers grouped by stat for saving and display.
    /// </summary>
    public IEnumerable<StatModifier> Modifiers
    {
        get
        {
            foreach (List<StatModifier>? list in _modifiers)
            {
                if (list != null)
                {
                    foreach (StatModifier modifier in list)
                    {
                        yield return modifier;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Starts with the frozen definitions’ defaults. Set any custom base values before the first read.
    /// </summary>
    public StatCollection(StatRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        if (!registry.IsFrozen)
        {
            throw new InvalidOperationException("Call StatRegistry.Freeze() before creating a StatCollection.");
        }

        _registry = registry;
        int count = registry.Count;
        _baseValues = new int[count];
        _modifiers = new List<StatModifier>?[count];
        _cachedFinal = new int[count];
        for (int index = 0; index < count; index++)
        {
            _baseValues[index] = registry.GetDefAt(index).DefaultValue;
        }
    }

    /// <summary>
    /// Returns the final value. The first read after a change recalculates all stats in dependency order.
    /// </summary>
    public int Get(StatKey stat)
    {
        int index = GetIndex(stat);
        EnsureCalculated();
        return _cachedFinal[index];
    }

    public int GetBase(StatKey stat) => _baseValues[GetIndex(stat)];

    /// <summary>
    /// Copies base values and modifiers, removes the requested source, and applies the supplied modifiers to the copy.
    /// Changes to the preview leave the original collection untouched.
    /// </summary>
    public StatCollection CreatePreview(ReadOnlySpan<StatModifier> modifiers, string? removeSource = null)
    {
        var preview = new StatCollection(_registry);
        _baseValues.CopyTo(preview._baseValues, 0);
        for (int index = 0; index < _modifiers.Length; index++)
        {
            if (_modifiers[index] is { Count: > 0 } list)
            {
                preview._modifiers[index] = new List<StatModifier>(list);
            }
        }

        preview.ApplyModifiers(modifiers, removeSource);
        preview.Recalculate();
        return preview;
    }

    /// <summary>
    /// Reconstructs the sources and calculation stages for one stat using current final values.
    /// </summary>
    public StatBreakdown GetBreakdown(StatKey stat)
    {
        int index = GetIndex(stat);
        EnsureCalculated();
        var breakdown = new StatBreakdown(_registry, _baseValues[index]);
        Calculate(index, _registry.GetDefAt(index), _registry.GetScalingsForTarget(index), _modifiers[index], breakdown);
        return breakdown;
    }

    /// <summary>
    /// Returns the amount for the given source and operation, or null if the modifier is absent. Zero is a valid amount.
    /// </summary>
    public int? GetModifier(string source, StatKey stat, EStatOperation op)
    {
        List<StatModifier>? list = _modifiers[GetIndex(stat)];
        if (list != null)
        {
            foreach (StatModifier modifier in list)
            {
                if (modifier.Source == source && modifier.Op == op)
                {
                    return modifier.Amount;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Changes the base value. The next read also updates dependent stats.
    /// </summary>
    public void SetBase(StatKey stat, int value)
    {
        int statIndex = GetIndex(stat);
        if (_baseValues[statIndex] == value)
        {
            return;
        }

        _baseValues[statIndex] = value;
        _isDirty = true;
    }

    /// <summary>
    /// Validates all inputs, removes the requested source, then applies modifiers in order.
    /// Returns true if any modifier changed during the operation.
    /// </summary>
    public bool ApplyModifiers(ReadOnlySpan<StatModifier> modifiers, string? removeSource = null)
    {
        if (removeSource != null)
        {
            ArgumentException.ThrowIfNullOrEmpty(removeSource);
        }

        foreach (StatModifier modifier in modifiers)
        {
            ArgumentException.ThrowIfNullOrEmpty(modifier.Source);
            _registry.ValidateKey(modifier.Stat);
            if (!StatModifier.IsValid(modifier.Op, modifier.Amount))
            {
                throw new ArgumentOutOfRangeException(nameof(modifiers));
            }
        }

        bool changed = removeSource != null && RemoveModifiers(removeSource);
        foreach (StatModifier modifier in modifiers)
        {
            changed |= SetModifier(modifier);
        }

        return changed;
    }

    private bool SetModifier(StatModifier modifier)
    {
        bool remove = StatModifier.IsNeutral(modifier.Op, modifier.Amount);
        List<StatModifier>? list = _modifiers[modifier.Stat.Index];
        if (list != null)
        {
            for (int index = 0; index < list.Count; index++)
            {
                StatModifier previous = list[index];
                if (previous.Source != modifier.Source || previous.Op != modifier.Op)
                {
                    continue;
                }

                if (previous.Amount == modifier.Amount)
                {
                    return false;
                }

                _isDirty = true;
                if (remove)
                {
                    list.RemoveAt(index);
                    return true;
                }

                if (modifier.Op != EStatOperation.Override)
                {
                    list[index] = modifier;
                    return true;
                }

                // Reinsert a changed override at the end of its priority group.
                list.RemoveAt(index);
                break;
            }
        }

        if (remove)
        {
            return false;
        }

        if (list == null)
        {
            list = new List<StatModifier>();
            _modifiers[modifier.Stat.Index] = list;
        }

        // Preserve insertion order within each priority group.
        int position = list.Count;
        if (modifier.Op == EStatOperation.Override && _registry.OverrideOrder is { } compare)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Op == EStatOperation.Override && compare(modifier.Source, list[i].Source) < 0)
                {
                    position = i;
                    break;
                }
            }
        }

        list.Insert(position, modifier);
        _isDirty = true;
        return true;
    }

    private bool RemoveModifiers(string source)
    {
        bool changed = false;
        foreach (List<StatModifier>? list in _modifiers)
        {
            if (list == null)
            {
                continue;
            }

            for (int index = list.Count - 1; index >= 0; index--)
            {
                if (list[index].Source == source)
                {
                    list.RemoveAt(index);
                    changed = true;
                }
            }
        }

        _isDirty |= changed;
        return changed;
    }

    private void EnsureCalculated()
    {
        if (_isDirty)
        {
            Recalculate();
        }
    }

    private void Recalculate()
    {
        foreach (int index in _registry.EvalOrder)
        {
            StatDef def = _registry.GetDefAt(index);
            StatScalingRule[] rules = _registry.GetScalingsForTarget(index);
            List<StatModifier>? modifiers = _modifiers[index];
            _cachedFinal[index] = rules.Length == 0 && modifiers is not { Count: > 0 }
                ? Math.Clamp(_baseValues[index], def.MinValue, def.MaxValue ?? int.MaxValue)
                : Calculate(index, def, rules, modifiers, null);
        }

        _isDirty = false;
    }

    private int Calculate(int index, StatDef def, StatScalingRule[] rules, List<StatModifier>? modifiers, StatBreakdown? breakdown)
    {
        var calculation = new SStatCalculation();
        foreach (StatScalingRule rule in rules)
        {
            if (rule.GetAmount(_cachedFinal[rule.Source.Index]) is long amount)
            {
                calculation.Add(rule.Op, amount);
                breakdown?.Add(_registry.GetDefAt(rule.Source.Index).Id, true, rule.Op, amount);
            }
        }

        if (modifiers != null)
        {
            foreach (StatModifier modifier in modifiers)
            {
                calculation.Add(modifier.Op, modifier.Amount);
                breakdown?.Add(modifier.Source, false, modifier.Op, modifier.Amount);
            }
        }

        return calculation.Evaluate(_baseValues[index], def, breakdown);
    }

    private int GetIndex(StatKey stat)
    {
        _registry.ValidateKey(stat);
        return stat.Index;
    }
}
