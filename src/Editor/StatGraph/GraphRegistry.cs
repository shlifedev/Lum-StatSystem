#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace Lumera.Stats.Editor;

internal sealed record GraphFormula(StatKey Target, IReadOnlyList<StatKey> Inputs, string Name);
internal readonly record struct GraphRule(StatKey Source, StatKey Target, double Per, double Amount, EStatOperation Op, int Index);

internal abstract class GraphRegistry
{
    internal abstract bool IsInteger { get; }
    internal abstract double Minimum { get; }
    internal abstract IReadOnlyList<StatKey> OrderedKeys { get; }
    internal abstract ReadOnlySpan<int> EvalOrder { get; }
    internal abstract IEnumerable<(StatKey Source, StatKey Target)> Dependencies { get; }
    internal abstract StatKey GetKey(string id);
    internal abstract StatKey GetKeyAt(int index);
    internal abstract bool TryGetKey(string id, out StatKey key);
    internal abstract StatDef<double> GetDef(StatKey key);
    internal abstract IReadOnlyList<GraphRule> Scalings { get; }
    internal abstract IReadOnlyList<GraphFormula> Formulas { get; }
    internal int Count => OrderedKeys.Count;
    internal abstract GraphPreview Preview();
    internal abstract GraphRegistry Rebuild(List<StatDef<double>> extra, List<StatGraphSession.Link> links);
    internal abstract GraphPreview Example(StatGraphSession.Link link);
}

internal sealed class GraphRegistry<TValue> : GraphRegistry where TValue : struct, INumber<TValue>, IMinMaxValue<TValue>
{
    private readonly StatRegistry<TValue> _registry;
    private readonly StatDef<double>[] _defs;

    internal GraphRegistry(StatRegistry<TValue> registry)
    {
        _registry = registry;
        _defs = new StatDef<double>[registry.Count];
        foreach (StatKey key in registry.OrderedKeys)
        {
            StatDef<TValue> def = registry.GetDef(key);
            _defs[key.Index] = new StatDef<double>
            {
                Id = def.Id, Name = def.Name, Category = def.Category, Order = def.Order,
                DefaultValue = double.CreateChecked(def.DefaultValue), MinValue = double.CreateChecked(def.MinValue),
                MaxValue = def.MaxValue is TValue max ? double.CreateChecked(max) : null
            };
        }
        Scalings = registry.Scalings.Select((r, i) => new GraphRule(r.Source, r.Target, double.CreateChecked(r.Per),
            double.CreateChecked(r.Amount), r.Op, i)).ToArray();
        Formulas = registry.Formulas.Select(f => new GraphFormula(f.Target, f.Inputs, f.Name)).ToArray();
    }

    internal override bool IsInteger => typeof(TValue) == typeof(int);
    internal override double Minimum => double.CreateChecked(TValue.MinValue);
    internal override IReadOnlyList<StatKey> OrderedKeys => _registry.OrderedKeys;
    internal override ReadOnlySpan<int> EvalOrder => _registry.EvalOrder;
    internal override IEnumerable<(StatKey Source, StatKey Target)> Dependencies => _registry.Dependencies;
    internal override StatKey GetKey(string id) => _registry.GetKey(id);
    internal override StatKey GetKeyAt(int index) => _registry.GetKeyAt(index);
    internal override bool TryGetKey(string id, out StatKey key) => _registry.TryGetKey(id, out key);
    internal override StatDef<double> GetDef(StatKey key) => _defs[key.Index];
    internal override IReadOnlyList<GraphRule> Scalings { get; }
    internal override IReadOnlyList<GraphFormula> Formulas { get; }
    internal override GraphPreview Preview() => new GraphPreview<TValue>(this, new StatCollection<TValue>(_registry));

    internal static TValue Number(double value)
    {
        if (typeof(TValue) == typeof(int) && value != Math.Truncate(value))
        {
            throw new InvalidDataException(StatGraphText.Current.ErrorIntegerAmount);
        }
        if (!double.IsFinite(value) || value < double.CreateChecked(TValue.MinValue) ||
            value > double.CreateChecked(TValue.MaxValue))
        {
            throw new InvalidDataException($"{value} → {typeof(TValue).Name}");
        }
        return TValue.CreateChecked(value);
    }

    internal override GraphRegistry Rebuild(List<StatDef<double>> extra, List<StatGraphSession.Link> links)
    {
        StatRegistry<TValue> candidate = _registry.CreateMutableEmpty();
        for (int i = 0; i < _registry.Count; i++)
        {
            candidate.Register(_registry.GetDef(_registry.GetKeyAt(i)));
        }
        foreach (StatDef<double> def in extra)
        {
            candidate.Register(new StatDef<TValue>
            {
                Id = def.Id, Name = def.Name, Category = def.Category, Order = def.Order,
                DefaultValue = Number(def.DefaultValue), MinValue = Number(def.MinValue),
                MaxValue = def.MaxValue is double max ? Number(max) : null
            });
        }
        foreach (StatFormula<TValue> formula in _registry.Formulas)
        {
            StatKey[] inputs = formula.Inputs.Select(key => candidate.GetKeyAt(key.Index)).ToArray();
            candidate.AddFormula(candidate.GetKeyAt(formula.Target.Index), inputs, formula.Evaluate, formula.Name);
        }
        foreach (StatGraphSession.Link link in links)
        {
            link.Register(candidate);
        }
        try
        {
            candidate.Freeze();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException(StatGraphText.Current.FormatCycleError(error.Message), error);
        }
        return new GraphRegistry<TValue>(candidate);
    }

    internal override GraphPreview Example(StatGraphSession.Link link)
    {
        StatRegistry<TValue> registry = _registry.CreateMutableEmpty();
        registry.Register(_registry.GetDef(GetKey(link.Source)));
        registry.Register(_registry.GetDef(GetKey(link.Target)));
        link.Register(registry);
        registry.Freeze();
        return new GraphRegistry<TValue>(registry).Preview();
    }
}

internal abstract class GraphPreview(GraphRegistry registry)
{
    internal GraphRegistry Registry { get; } = registry;
    internal abstract double Get(StatKey key);
    internal abstract double GetBase(StatKey key);
    internal abstract void SetBase(StatKey key, double value);
    internal abstract IFormattable? GetAmount(GraphRule rule);
    internal abstract string Expression(StatKey key, GraphFormula? formula, StatTextLabels labels);
    internal abstract (string Steps, string Result) Example();
}

internal sealed class GraphPreview<TValue>(GraphRegistry registry, StatCollection<TValue> values) : GraphPreview(registry)
    where TValue : struct, INumber<TValue>, IMinMaxValue<TValue>
{
    internal override double Get(StatKey key) => double.CreateChecked(values.Get(key));
    internal override double GetBase(StatKey key) => double.CreateChecked(values.GetBase(key));
    internal override void SetBase(StatKey key, double value) => values.SetBase(key, GraphRegistry<TValue>.Number(value));
    internal override IFormattable? GetAmount(GraphRule rule) =>
        values.Registry.Scalings[rule.Index].GetAmount(values.Get(rule.Source));
    // Use the evaluated contributions so the web and Unity views display the same arithmetic.
    internal override string Expression(StatKey key, GraphFormula? formula, StatTextLabels labels)
    {
        StatBreakdown<TValue> detail = values.GetBreakdown(key);
        string sum = detail.BaseValue.ToString()!;
        if (formula != null)
        {
            string arguments = string.Join(", ", formula.Inputs.Select(k =>
                labels.ShouldUseStatIds ? $"{Registry.GetDef(k).Id}={values.Get(k)}" : values.Get(k).ToString()));
            string call = $"{formula.Name}({arguments})";
            sum = detail.BaseValue == TValue.Zero ? call : $"{sum} + {call}";
        }

        string percent = "";
        string product = "";
        string stages = "";
        foreach (StatContribution term in detail.Contributions.OrderBy(term => term.Op))
        {
            string amount = StatText.FormatAmount(term.Op, term.Amount, labels);
            string source = labels.ShouldUseStatIds ? $"[{term.Source}]" : "";
            switch (term.Op)
            {
                case EStatOperation.Flat:
                    sum += SignedTerm(amount) + source;
                    break;
                case EStatOperation.Percent:
                    percent += SignedTerm(amount) + source;
                    break;
                case EStatOperation.Multiply:
                    product += $" × {amount[1..]}{source}";
                    break;
                default:
                    stages += $" → {amount}{source}";
                    break;
            }
        }

        if (percent.Length > 0 || product.Length > 0)
        {
            sum = $"({sum})";
        }
        if (percent.Length > 0)
        {
            sum += $" × (1{percent})";
            if (product.Length > 0 && Registry.IsInteger)
            {
                sum += $" → {detail.AfterPercent}";
            }
        }
        if (detail.IsClamped)
        {
            stages += $" → {labels.Clamped}";
        }
        return $"{sum}{product}{stages} → {detail.FinalValue}";

        static string SignedTerm(string amount) => amount.StartsWith("-", StringComparison.Ordinal)
            ? " − " + amount[1..] : " + " + amount.TrimStart('+');
    }

    internal override (string Steps, string Result) Example() => StatGraphText.Current.FormatExample(values);
}
