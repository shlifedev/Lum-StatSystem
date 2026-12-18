#nullable enable
using System;
using System.Collections.Generic;

namespace Lumera.Stats;

/// <summary>
/// Holds per-instance base values and modifiers for a frozen <c>StatRegistry</c> and evaluates them on demand.
/// Live values, previews, and breakdowns use the same dependency order.
/// </summary>
public sealed class StatCollection<TValue> where TValue : struct, IComparable<TValue>, IFormattable
{
    private readonly StatRegistry<TValue> _registry;
    private readonly TValue[] _baseValues;
    private readonly List<StatModifier<TValue>>?[] _modifiers;
    private readonly TValue[] _cachedFinal;
    private readonly bool[] _dirty;
    private readonly TValue[] _formulaInputs;
    private bool _hasDirtyStats = true;

    public StatRegistry<TValue> Registry => _registry;

    /// <summary>
    /// Enumerates active modifiers grouped by stat for saving and display.
    /// </summary>
    public IEnumerable<StatModifier<TValue>> Modifiers
    {
        get
        {
            foreach (List<StatModifier<TValue>>? list in _modifiers)
            {
                if (list != null)
                {
                    foreach (StatModifier<TValue> modifier in list)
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
    public StatCollection(StatRegistry<TValue> registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        if (!registry.IsFrozen)
        {
            throw new InvalidOperationException("Call StatRegistry.Freeze() before creating a StatCollection.");
        }

        _registry = registry;
        int count = registry.Count;
        _baseValues = new TValue[count];
        _modifiers = new List<StatModifier<TValue>>?[count];
        _cachedFinal = new TValue[count];
        _dirty = new bool[count];
        int maxInputs = 0;
        foreach (StatFormula<TValue> formula in registry.Formulas)
        {
            maxInputs = Math.Max(maxInputs, formula.Inputs.Count);
        }
        _formulaInputs = maxInputs == 0 ? Array.Empty<TValue>() : new TValue[maxInputs];
        for (int index = 0; index < count; index++)
        {
            _baseValues[index] = registry.GetDefAt(index).DefaultValue;
            _dirty[index] = true;
        }
    }

    /// <summary>
    /// Returns the final value. After the initial evaluation, only changed stats and affected targets are recalculated.
    /// </summary>
    public TValue Get(StatKey stat)
    {
        int index = GetIndex(stat);
        EnsureCalculated();
        return _cachedFinal[index];
    }

    public TValue GetBase(StatKey stat) => _baseValues[GetIndex(stat)];

    /// <summary>
    /// Copies base values and modifiers, removes the requested source, and applies the supplied modifiers to the copy.
    /// Changes to the preview leave the original collection untouched.
    /// </summary>
    public StatCollection<TValue> CreatePreview(ReadOnlySpan<StatModifier<TValue>> modifiers, string? removeSource = null)
    {
        var preview = new StatCollection<TValue>(_registry);
        _baseValues.CopyTo(preview._baseValues, 0);
        _cachedFinal.CopyTo(preview._cachedFinal, 0);
        _dirty.CopyTo(preview._dirty, 0);
        preview._hasDirtyStats = _hasDirtyStats;
        for (int index = 0; index < _modifiers.Length; index++)
        {
            if (_modifiers[index] is { Count: > 0 } list)
            {
                preview._modifiers[index] = new List<StatModifier<TValue>>(list);
            }
        }

        preview.ApplyModifiers(modifiers, removeSource);
        preview.EnsureCalculated();
        return preview;
    }

    /// <summary>
    /// Reconstructs the sources and calculation stages for one stat using current final values.
    /// </summary>
    public StatBreakdown<TValue> GetBreakdown(StatKey stat)
    {
        int index = GetIndex(stat);
        EnsureCalculated();
        var breakdown = new StatBreakdown<TValue>(_registry, _baseValues[index]);
        _registry.Engine.Describe(this, index, breakdown);
        return breakdown;
    }

    /// <summary>
    /// Returns the amount for the given source and operation, or null if the modifier is absent. Zero is a valid amount.
    /// </summary>
    public TValue? GetModifierAmount(string source, StatKey stat, EStatOperation op)
    {
        List<StatModifier<TValue>>? list = _modifiers[GetIndex(stat)];
        if (list != null)
        {
            foreach (StatModifier<TValue> modifier in list)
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
    public void SetBase(StatKey stat, TValue value)
    {
        int statIndex = GetIndex(stat);
        if (!_registry.Engine.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        if (EqualityComparer<TValue>.Default.Equals(_baseValues[statIndex], value))
        {
            return;
        }

        _baseValues[statIndex] = value;
        MarkDirty(statIndex);
    }

    /// <summary>
    /// Validates all inputs, removes the requested source, then applies modifiers in order.
    /// Returns true if any modifier changed during the operation.
    /// </summary>
    public bool ApplyModifiers(ReadOnlySpan<StatModifier<TValue>> modifiers, string? removeSource = null)
    {
        if (removeSource != null)
        {
            ArgumentException.ThrowIfNullOrEmpty(removeSource);
        }

        foreach (StatModifier<TValue> modifier in modifiers)
        {
            ArgumentException.ThrowIfNullOrEmpty(modifier.Source);
            _registry.ValidateKey(modifier.Stat);
            if (!_registry.Engine.IsValid(modifier.Op, modifier.Amount))
            {
                throw new ArgumentOutOfRangeException(nameof(modifiers));
            }
        }

        bool changed = removeSource != null && RemoveModifiers(removeSource);
        foreach (StatModifier<TValue> modifier in modifiers)
        {
            changed |= SetModifier(modifier);
        }

        return changed;
    }

    private bool SetModifier(StatModifier<TValue> modifier)
    {
        bool remove = StatEngine<TValue>.IsNeutral(modifier.Op, modifier.Amount);
        List<StatModifier<TValue>>? list = _modifiers[modifier.Stat.Index];
        if (list != null)
        {
            for (int index = 0; index < list.Count; index++)
            {
                StatModifier<TValue> previous = list[index];
                if (previous.Source != modifier.Source || previous.Op != modifier.Op)
                {
                    continue;
                }

                if (EqualityComparer<TValue>.Default.Equals(previous.Amount, modifier.Amount))
                {
                    return false;
                }

                MarkDirty(modifier.Stat.Index);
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
            list = new List<StatModifier<TValue>>();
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
        MarkDirty(modifier.Stat.Index);
        return true;
    }

    private bool RemoveModifiers(string source)
    {
        bool changed = false;
        for (int statIndex = 0; statIndex < _modifiers.Length; statIndex++)
        {
            if (_modifiers[statIndex] is not { Count: > 0 } list)
            {
                continue;
            }

            for (int index = list.Count - 1; index >= 0; index--)
            {
                if (list[index].Source == source)
                {
                    list.RemoveAt(index);
                    MarkDirty(statIndex);
                    changed = true;
                }
            }
        }

        return changed;
    }

    private void MarkDirty(int index)
    {
        _dirty[index] = true;
        _hasDirtyStats = true;
    }

    private void EnsureCalculated()
    {
        if (_hasDirtyStats)
        {
            _registry.Engine.Recalculate(this);
        }
    }

    internal void Recalculate<TWork, TMath>()
        where TWork : struct, IFormattable, IComparable<TWork>
        where TMath : struct, IStatMath<TValue, TWork>
    {
        foreach (int index in _registry.EvalOrder)
        {
            if (!_dirty[index])
            {
                continue;
            }

            StatDef<TValue> def = _registry.GetDefAt(index);
            StatScalingRule<TValue>[] rules = _registry.GetScalingsForTarget(index);
            List<StatModifier<TValue>>? modifiers = _modifiers[index];
            TValue value = rules.Length == 0 && modifiers is not { Count: > 0 } && _registry.GetFormulaAt(index) == null
                ? TMath.Narrow(TMath.Widen(_baseValues[index]), def.MinValue, def.MaxValue)
                : Calculate<TWork, TMath>(index, def, rules, modifiers, null);
            _dirty[index] = false;
            if (EqualityComparer<TValue>.Default.Equals(value, _cachedFinal[index]))
            {
                continue;
            }

            _cachedFinal[index] = value;
            // All targets come later in this pass, even when several sources feed the same stat.
            foreach (int target in _registry.GetTargetsForSource(index))
            {
                _dirty[target] = true;
            }
        }

        _hasDirtyStats = false;
    }

    internal void Describe<TWork, TMath>(int index, StatBreakdown<TValue> breakdown)
        where TWork : struct, IFormattable, IComparable<TWork>
        where TMath : struct, IStatMath<TValue, TWork> =>
        Calculate<TWork, TMath>(index, _registry.GetDefAt(index), _registry.GetScalingsForTarget(index), _modifiers[index], breakdown);

    private TValue Calculate<TWork, TMath>(int index, StatDef<TValue> def, StatScalingRule<TValue>[] rules, List<StatModifier<TValue>>? modifiers, StatBreakdown<TValue>? breakdown)
        where TWork : struct, IFormattable, IComparable<TWork>
        where TMath : struct, IStatMath<TValue, TWork>
    {
        var calculation = new SStatCalculation<TValue, TWork, TMath>();
        if (_registry.GetFormulaAt(index) is StatFormula<TValue> formula)
        {
            for (int i = 0; i < formula.Inputs.Count; i++)
            {
                _formulaInputs[i] = _cachedFinal[formula.Inputs[i].Index];
            }
            TValue amount = formula.Evaluate(_formulaInputs.AsSpan(0, formula.Inputs.Count));
            if (!TMath.IsFinite(amount))
            {
                throw new ArithmeticException($"Formula '{formula.Name}' returned a non-finite value.");
            }
            calculation.Add(EStatOperation.Flat, TMath.Widen(amount));
            if (breakdown != null)
            {
                breakdown.FormulaValue = amount;
            }
        }
        foreach (StatScalingRule<TValue> rule in rules)
        {
            if (TMath.TryScale(_cachedFinal[rule.Source.Index], rule.Per, rule.Amount, rule.Op, out TWork amount))
            {
                calculation.Add(rule.Op, amount);
                breakdown?.Add(_registry.GetDefAt(rule.Source.Index).Id, true, rule.Op, amount);
            }
        }

        if (modifiers != null)
        {
            foreach (StatModifier<TValue> modifier in modifiers)
            {
                TWork amount = TMath.Widen(modifier.Amount);
                calculation.Add(modifier.Op, amount);
                breakdown?.Add(modifier.Source, false, modifier.Op, amount);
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
