#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Lumera.Stats;

/// <summary>
/// Registers stat definitions and scaling rules.
/// Call <c>Freeze</c> to lock evaluation and display order before creating a <c>StatCollection</c>.
/// </summary>
public sealed class StatRegistry<TValue> where TValue : struct, IComparable<TValue>, IFormattable
{
    // Registration order determines StatKey.Index.
    private readonly List<StatDef<TValue>> _defs = new();
    // IDs use ordinal comparison.
    private readonly Dictionary<string, StatKey> _keyById = new(StringComparer.Ordinal);
    // Keep rules in registration order, including multiple links between the same stats.
    private readonly List<StatScalingRule<TValue>> _scalings = new();
    private readonly List<StatFormula<TValue>> _formulas = new();
    private StatFormula<TValue>?[] _formulaByTarget = [];

    // Freeze orders indices so each source is evaluated before its targets.
    private int[] _evalOrder = [];
    private int[][] _targetsBySource = [];
    // Each target index maps to its incoming rules.
    private StatScalingRule<TValue>[][] _scalingsByTarget = [];
    // Display order is independent of evaluation order.
    private IReadOnlyList<StatKey> _orderedKeys = [];

    /// <summary>
    /// Indicates whether the registry is immutable and ready to use with <c>StatCollection</c>.
    /// </summary>
    public bool IsFrozen { get; private set; }

    /// <summary>
    /// The number of registered stats determines the size of each per-instance array.
    /// </summary>
    public int Count => _defs.Count;

    // The highest-priority override wins. The last one applied breaks ties.
    internal Comparison<string>? OverrideOrder { get; }

    /// <summary>
    /// Accepts an optional source comparison for overrides. By default, only application order matters.
    /// </summary>
    public StatRegistry(Comparison<string>? overrideOrder = null)
        : this(StatEngine<TValue>.Default(), overrideOrder)
    {
    }

    internal StatEngine<TValue> Engine { get; }

    /// <summary>
    /// Supplies arithmetic for a custom value type whose working type is the same as its storage type.
    /// </summary>
    public static StatRegistry<TValue> Create<TMath>(Comparison<string>? overrideOrder = null)
        where TMath : struct, IStatMath<TValue> =>
        new(new StatEngine<TValue, TValue, TMath>(), overrideOrder);

    /// <summary>
    /// Creates an empty registry using the same arithmetic and override order.
    /// </summary>
    public StatRegistry<TValue> CreateMutableEmpty() => new(Engine, OverrideOrder);

    private StatRegistry(StatEngine<TValue> engine, Comparison<string>? overrideOrder)
    {
        Engine = engine;
        OverrideOrder = overrideOrder;
        Scalings = _scalings.AsReadOnly();
        Formulas = _formulas.AsReadOnly();
    }

    /// <summary>
    /// After <c>Freeze</c>, lists all keys by <c>Order</c> and then by ordinal <c>Id</c>.
    /// </summary>
    public IReadOnlyList<StatKey> OrderedKeys => _orderedKeys;

    /// <summary>
    /// All scaling rules in registration order.
    /// </summary>
    public IReadOnlyList<StatScalingRule<TValue>> Scalings { get; }
    public IReadOnlyList<StatFormula<TValue>> Formulas { get; }

    /// <summary>
    /// Enumerates scaling edges first, then each formula's inputs in argument order.
    /// </summary>
    public IEnumerable<(StatKey Source, StatKey Target)> Dependencies
    {
        get
        {
            foreach (StatScalingRule<TValue> rule in _scalings)
            {
                yield return (rule.Source, rule.Target);
            }
            foreach (StatFormula<TValue> formula in _formulas)
            {
                foreach (StatKey input in formula.Inputs)
                {
                    yield return (input, formula.Target);
                }
            }
        }
    }

    /// <summary>
    /// Stat indices in the evaluation order determined by <c>Freeze</c>.
    /// </summary>
    public ReadOnlySpan<int> EvalOrder => _evalOrder;

    /// <summary>
    /// Registers a definition and returns its <c>StatKey</c>. The registry must still be mutable.
    /// </summary>
    public StatKey Register(StatDef<TValue> def)
    {
        ThrowIfFrozen();
        ArgumentNullException.ThrowIfNull(def);

        if (string.IsNullOrWhiteSpace(def.Id))
        {
            throw new InvalidDataException("A stat ID cannot be empty or contain only whitespace.");
        }

        if (string.IsNullOrWhiteSpace(def.Name))
        {
            throw new InvalidDataException($"Stat '{def.Id}' requires a display name.");
        }

        ArgumentNullException.ThrowIfNull(def.Category);
        if (!Engine.IsFinite(def.DefaultValue) || !Engine.IsFinite(def.MinValue) ||
            (def.MaxValue is TValue bound && !Engine.IsFinite(bound)))
        {
            throw new InvalidDataException($"Stat '{def.Id}' requires finite values.");
        }

        if (def.MaxValue is TValue max && max.CompareTo(def.MinValue) < 0)
        {
            throw new InvalidDataException($"Stat '{def.Id}' has a MaxValue ({def.MaxValue.Value}) below its MinValue ({def.MinValue}).");
        }

        if (_keyById.ContainsKey(def.Id))
        {
            throw new InvalidDataException($"Stat ID '{def.Id}' is already registered.");
        }

        var key = new StatKey(this, _defs.Count);
        _defs.Add(def);
        _keyById.Add(def.Id, key);
        return key;
    }

    /// <summary>
    /// Applies <c>amount</c> to <c>target</c> for every <c>per</c> units in the final <c>source</c> value.
    /// The step must be positive and the stats must be distinct. Overrides and bounds accept zero.
    /// </summary>
    public void AddScaling(StatKey source, StatKey target, TValue per, TValue amount, EStatOperation op)
    {
        ThrowIfFrozen();
        ValidateKey(source);
        ValidateKey(target);

        if (!Engine.IsPositive(per))
        {
            throw new InvalidDataException($"Per must be positive for the link '{_defs[source.Index].Id}' → '{_defs[target.Index].Id}'.");
        }

        if (source == target)
        {
            throw new InvalidDataException($"Stat '{_defs[source.Index].Id}' cannot scale itself.");
        }

        if (!Engine.IsValid(op, amount))
        {
            throw new InvalidDataException($"Invalid scaling operation or amount ({op}, {amount}).");
        }

        if (StatEngine<TValue>.IsNeutral(op, amount))
        {
            return;
        }

        _scalings.Add(new StatScalingRule<TValue> { Source = source, Target = target, Per = per, Amount = amount, Op = op });
    }

    /// <summary>
    /// Passes two final stat values to the formula in tuple order, including zero values.
    /// The result joins flat bonuses. The graph label defaults to the target's display name.
    /// </summary>
    public void AddFormula(StatKey target, (StatKey First, StatKey Second) inputs,
        Func<TValue, TValue, TValue> evaluate, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(evaluate);
        ReadOnlySpan<StatKey> keys = [inputs.First, inputs.Second];
        AddFormula(target, keys, values => evaluate(values[0], values[1]), name);
    }

    /// <summary>
    /// Passes three final stat values to the formula in tuple order and adds the result as a flat bonus.
    /// </summary>
    public void AddFormula(StatKey target, (StatKey First, StatKey Second, StatKey Third) inputs,
        Func<TValue, TValue, TValue, TValue> evaluate, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(evaluate);
        ReadOnlySpan<StatKey> keys = [inputs.First, inputs.Second, inputs.Third];
        AddFormula(target, keys, values => evaluate(values[0], values[1], values[2]), name);
    }

    /// <summary>
    /// Passes four final stat values to the formula in tuple order and adds the result as a flat bonus.
    /// </summary>
    public void AddFormula(StatKey target, (StatKey First, StatKey Second, StatKey Third, StatKey Fourth) inputs,
        Func<TValue, TValue, TValue, TValue, TValue> evaluate, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(evaluate);
        ReadOnlySpan<StatKey> keys = [inputs.First, inputs.Second, inputs.Third, inputs.Fourth];
        AddFormula(target, keys, values => evaluate(values[0], values[1], values[2], values[3]), name);
    }

    /// <summary>
    /// Registers one formula per target with a variable number of inputs. The result joins flat bonuses.
    /// Use a pure function of the declared final values, in order, including zeros.
    /// </summary>
    public void AddFormula(StatKey target, ReadOnlySpan<StatKey> inputs,
        Func<ReadOnlySpan<TValue>, TValue> evaluate, string? name = null)
    {
        ThrowIfFrozen();
        ValidateKey(target);
        name ??= _defs[target.Index].Name;
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(evaluate);
        if (inputs.IsEmpty || _formulas.Any(f => f.Target == target))
        {
            throw new InvalidDataException("A stat can have one formula with at least one input.");
        }
        for (int i = 0; i < inputs.Length; i++)
        {
            ValidateKey(inputs[i]);
            if (target == inputs[i] || inputs[..i].Contains(inputs[i]))
            {
                throw new InvalidDataException("Formula inputs must be distinct and cannot include the target.");
            }
        }

        _formulas.Add(new StatFormula<TValue>(target, inputs, name, evaluate));
    }

    /// <summary>
    /// Locks registration, sorts the scaling graph topologically, and builds the display order.
    /// A cycle raises <c>InvalidDataException</c>. Calling this again on a frozen registry has no effect.
    /// </summary>
    public void Freeze()
    {
        if (IsFrozen)
        {
            return;
        }

        BuildEvaluationOrder();
        BuildTargetBuckets();
        if (_formulas.Count > 0)
        {
            _formulaByTarget = new StatFormula<TValue>?[Count];
            foreach (StatFormula<TValue> formula in _formulas)
            {
                _formulaByTarget[formula.Target.Index] = formula;
            }
        }
        BuildDisplayOrder();
        IsFrozen = true;
    }

    /// <summary>
    /// Tries to resolve a stat ID to a <c>StatKey</c>.
    /// </summary>
    public bool TryGetKey(string id, out StatKey key)
    {
        if (string.IsNullOrEmpty(id))
        {
            key = default;
            return false;
        }

        return _keyById.TryGetValue(id, out key);
    }

    /// <summary>
    /// Returns the <c>StatKey</c> for a registered ID or throws if the ID is unknown.
    /// </summary>
    public StatKey GetKey(string id)
    {
        if (TryGetKey(id, out StatKey key))
        {
            return key;
        }

        throw new InvalidDataException($"Unknown stat ID '{id}'.");
    }

    /// <summary>
    /// Returns the definition associated with a key from this registry.
    /// </summary>
    public StatDef<TValue> GetDef(StatKey key)
    {
        ValidateKey(key);
        return _defs[key.Index];
    }

    internal StatFormula<TValue>? GetFormulaAt(int index) => _formulaByTarget.Length == 0 ? null : _formulaByTarget[index];

    internal StatDef<TValue> GetDefAt(int index) => _defs[index];

    internal StatScalingRule<TValue>[] GetScalingsForTarget(int targetIndex) => _scalingsByTarget[targetIndex];

    internal ReadOnlySpan<int> GetTargetsForSource(int index) => _targetsBySource[index];

    /// <summary>
    /// Returns the key at a registration index, including indices read from <c>EvalOrder</c>.
    /// </summary>
    public StatKey GetKeyAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        return new StatKey(this, index);
    }

    public void ValidateKey(StatKey key)
    {
        if (key.Registry != this)
        {
            throw new ArgumentException("The stat key does not belong to this registry.", nameof(key));
        }
    }

    /// <summary>
    /// Checks whether a modifier can be applied with this numeric type.
    /// </summary>
    public bool IsValidModifier(EStatOperation op, TValue amount) => Engine.IsValid(op, amount);

    /// <summary>
    /// Checks whether setting this amount removes the modifier.
    /// </summary>
    public bool IsNeutralModifier(EStatOperation op, TValue amount) => StatEngine<TValue>.IsNeutral(op, amount);

    private void ThrowIfFrozen()
    {
        if (IsFrozen)
        {
            throw new InvalidOperationException("Cannot add stats or scaling rules to a frozen StatRegistry.");
        }
    }

    // Count and remove each incoming edge separately, including parallel links.
    private void BuildEvaluationOrder()
    {
        int[] incoming = new int[Count];
        List<int>?[] targets = new List<int>?[Count];
        foreach ((StatKey source, StatKey destination) in Dependencies)
        {
            int target = destination.Index;
            (targets[source.Index] ??= new List<int>()).Add(target);
            incoming[target]++;
        }

        int[] order = new int[Count];
        int written = 0;
        for (int index = 0; index < Count; index++)
        {
            if (incoming[index] == 0)
            {
                order[written++] = index;
            }
        }

        for (int read = 0; read < written; read++)
        {
            if (targets[order[read]] is not { } next)
            {
                continue;
            }

            foreach (int target in next)
            {
                if (--incoming[target] == 0)
                {
                    order[written++] = target;
                }
            }
        }

        if (written != Count)
        {
            throw new InvalidDataException($"Scaling rules form a cycle ({GetCyclePath(incoming)}).");
        }

        _evalOrder = order;
        _targetsBySource = new int[Count][];
        for (int index = 0; index < Count; index++)
        {
            _targetsBySource[index] = targets[index]?.Distinct().ToArray() ?? Array.Empty<int>();
        }
    }

    private string GetCyclePath(int[] incoming)
    {
        int[] previous = new int[Count];
        foreach ((StatKey source, StatKey target) in Dependencies)
        {
            if (incoming[source.Index] > 0)
            {
                previous[target.Index] = source.Index;
            }
        }

        // Following one predecessor per vertex from an unprocessed node guarantees landing inside a cycle.
        int start = Array.FindIndex(incoming, static degree => degree > 0);
        for (int step = 0; step < Count; step++)
        {
            start = previous[start];
        }

        List<string> ids = [_defs[start].Id];
        for (int index = previous[start]; index != start; index = previous[index])
        {
            ids.Add(_defs[index].Id);
        }

        ids.Add(_defs[start].Id);
        ids.Reverse();
        return string.Join(" → ", ids);
    }

    // Group incoming rules by target for direct lookup during recalculation.
    private void BuildTargetBuckets()
    {
        int count = _defs.Count;
        List<StatScalingRule<TValue>>[] scalingLists = new List<StatScalingRule<TValue>>[count];

        for (int index = 0; index < _scalings.Count; index++)
        {
            StatScalingRule<TValue> rule = _scalings[index];
            int target = rule.Target.Index;
            scalingLists[target] ??= new List<StatScalingRule<TValue>>();
            scalingLists[target].Add(rule);
        }

        _scalingsByTarget = new StatScalingRule<TValue>[count][];
        for (int index = 0; index < count; index++)
        {
            _scalingsByTarget[index] = scalingLists[index]?.ToArray() ?? Array.Empty<StatScalingRule<TValue>>();
        }
    }

    // Break display order ties by ordinal ID.
    private void BuildDisplayOrder()
    {
        _orderedKeys = Enumerable.Range(0, _defs.Count)
            .Select(index => new StatKey(this, index))
            .OrderBy(key => _defs[key.Index].Order)
            .ThenBy(key => _defs[key.Index].Id, StringComparer.Ordinal)
            .ToList().AsReadOnly();
    }
}
