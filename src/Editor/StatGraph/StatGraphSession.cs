#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEngine;
#else
using System.Numerics;
#endif

namespace Lumera.Stats.Editor;

/// <summary>
/// Keeps the simulation local to one window. A replacement registry must freeze successfully before it takes effect.
/// </summary>
internal sealed class StatGraphSession
{
    internal enum EScope
    {
        Default,
        Direct,
        Incoming,
        Outgoing
    }

    internal sealed class Placement
    {
        internal Vector2? Horizontal { get; set; }
        internal Vector2? Vertical { get; set; }
    }

    // Link amounts stay in percentage points. Only the Multiply field shows a one-step factor.
    internal static double DisplayAmount(EStatOperation op, double amount) =>
        op == EStatOperation.Multiply ? (100 + amount) / 100 : amount;

    internal static double StoredAmount(EStatOperation op, double value)
    {
        if (op != EStatOperation.Multiply)
        {
            return value;
        }
        return Math.Abs(value) < 1e25 ? (double)(((decimal)value - 1) * 100) : value * 100 - 100;
    }

    internal readonly record struct Link
    {
        public required string Source { get; init; }
        public required string Target { get; init; }
        public required double Per { get; init; }
        public required double Amount { get; init; }
        public required EStatOperation Op { get; init; }

        internal void Register<TValue>(StatRegistry<TValue> registry)
            where TValue : struct, System.Numerics.INumber<TValue>, System.Numerics.IMinMaxValue<TValue>
        {
            if (Per <= 0)
            {
                throw new System.IO.InvalidDataException(StatGraphText.Current.ErrorPerPositive);
            }

            if (Op == EStatOperation.Diminishing && Amount < 0)
            {
                throw new System.IO.InvalidDataException(StatGraphText.Current.ErrorDiminishingNegative);
            }

            int count = registry.Scalings.Count;
            registry.AddScaling(registry.GetKey(Source), registry.GetKey(Target), GraphRegistry<TValue>.Number(Per), GraphRegistry<TValue>.Number(Amount), Op);
            if (registry.Scalings.Count == count)
            {
                throw new System.IO.InvalidDataException(Op == EStatOperation.Multiply
                    ? StatGraphText.Current.ErrorFactorOne : StatGraphText.Current.ErrorNonzeroAmount);
            }
        }
    }

    private readonly StatGraphData _data;
    private readonly GraphRegistry _original;
    private GraphRegistry _simulation;
    private List<StatDef<double>> _extra = new();
    private readonly Dictionary<string, double> _inputs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Placement> _layout = new();
    private readonly Dictionary<string, Placement> _simulationLayout = new();
    private readonly Dictionary<string, Placement> _focusLayout = new();

    private Dictionary<string, int> _distances = new();

    internal bool IsVertical { get; set; }
    internal bool ShouldUseStatIds { get; set; }
    internal EScope Scope { get; private set; }
    internal bool HasExpandedInputs => Scope == EScope.Default && _distances.Count > 0;
    internal bool IsSimulating { get; private set; }
    internal bool HasEdits { get; private set; }
    internal string? FocusId { get; private set; }
    internal GraphRegistry Registry => IsSimulating ? _simulation : _original;
    internal Dictionary<string, Placement> Positions => FocusId != null ? _focusLayout : IsSimulating ? _simulationLayout : _layout;
    internal GraphPreview Preview { get; private set; }
    internal string FirstId => _original.OrderedKeys.Select(key => _original.GetDef(key).Id).First(_layout.ContainsKey);

    internal StatGraphSession(StatGraphData data)
    {
        _data = data;
        _original = data.Open();
        _simulation = _original;
        Preview = CreateSample();
        foreach (var rule in _original.Dependencies)
        {
            _layout.TryAdd(Id(rule.Source), new Placement());
            _layout.TryAdd(Id(rule.Target), new Placement());
        }
        if (_layout.Count == 0)
        {
            foreach (StatKey key in _original.OrderedKeys)
            {
                _layout.Add(Id(key), new Placement());
            }
        }
    }

    internal GraphRule? GetOriginalRule(int index) =>
        index < _original.Scalings.Count ? _original.Scalings[index] : null;

    internal GraphRule GetSimulationRule(int index) => _simulation.Scalings[index];

    internal string CategoryName(string id) =>
        _data.CategoryNames?.GetValueOrDefault(id) ?? (id.Length == 0 ? StatGraphText.Current.Uncategorized : id);

    internal string Id(StatKey key) => Registry.GetDef(key).Id;
    internal StatDef<double> Definition(string id) => Registry.GetDef(Registry.GetKey(id));
    internal bool IsTemporary(string id) => !_original.TryGetKey(id, out _);

    // Count each stat once at its shortest distance, even when several rules connect the same pair.
    internal Dictionary<string, int> GetDistances(string id, EScope scope)
    {
        bool incoming = scope == EScope.Incoming;
        ILookup<StatKey, StatKey> edges = Registry.Dependencies.ToLookup(
            rule => incoming ? rule.Target : rule.Source,
            rule => incoming ? rule.Source : rule.Target);
        var distances = new Dictionary<string, int> { [id] = 0 };
        var queue = new Queue<StatKey>();
        queue.Enqueue(Registry.GetKey(id));
        while (queue.TryDequeue(out StatKey current))
        {
            int next = distances[Id(current)] + 1;
            foreach (StatKey neighbor in edges[current])
            {
                if (distances.TryAdd(Id(neighbor), next))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }
        return distances;
    }

    internal bool IsTracing(string id, EScope scope) =>
        FocusId == id && (Scope == scope || scope == EScope.Incoming && HasExpandedInputs);

    internal int? GetDistance(string id) => _distances.TryGetValue(id, out int steps) ? steps : null;

    // Focus leaves the overview layout intact. Hidden stats still contribute to calculations.
    internal void SetFocus(string? id, EScope scope = EScope.Default)
    {
        _focusLayout.Clear();
        _distances.Clear();
        FocusId = null;
        Scope = EScope.Default;
        if (id == null || !Registry.TryGetKey(id, out StatKey center))
        {
            return;
        }

        FocusId = id;
        Scope = scope;
        if (scope is EScope.Incoming or EScope.Outgoing)
        {
            _distances = GetDistances(id, scope);
            foreach (string key in _distances.Keys)
            {
                _focusLayout.Add(key, new Placement());
            }
            return;
        }

        _focusLayout.Add(id, new Placement());
        foreach ((StatKey source, StatKey target) in Registry.Dependencies)
        {
            if (target == center || source == center)
            {
                _focusLayout.TryAdd(Id(source == center ? target : source), new Placement());
            }
        }

        // In Simulation, keep the immediate outputs and trace only the focus stat's upstream inputs.
        if (IsSimulating && scope == EScope.Default)
        {
            Dictionary<string, int> inputs = GetDistances(id, EScope.Incoming);
            if (inputs.Values.Any(static steps => steps > 1))
            {
                _distances = inputs;
                foreach (string key in inputs.Keys)
                {
                    _focusLayout.TryAdd(key, new Placement());
                }
            }
        }
    }

    internal void PlaceNode(string id, Vector2 point)
    {
        // Switch only after the dialog has been accepted and a new stat has passed validation.
        if (!IsSimulating)
        {
            SetMode(true);
            SetFocus(FocusId, Scope);
        }

        var position = new Placement();
        if (IsVertical)
        {
            position.Vertical = point;
        }
        else
        {
            position.Horizontal = point;
        }
        // Switching modes can already have revealed this node as an upstream input.
        Positions[id] = position;
        if (FocusId != null)
        {
            _simulationLayout.TryAdd(id, new Placement());
        }
    }

    internal void SetMode(bool enabled)
    {
        if (enabled && _simulationLayout.Count == 0)
        {
            foreach ((string id, Placement point) in _layout)
            {
                _simulationLayout.Add(id, new Placement { Horizontal = point.Horizontal, Vertical = point.Vertical });
            }
        }

        IsSimulating = enabled;
    }

    internal void SetInput(string id, double value)
    {
        StatKey key = _simulation.GetKey(id);
        double previous = Preview.GetBase(key);
        Preview.SetBase(key, value);
        try
        {
            // Evaluate before accepting an edit. A formula can overflow even with finite inputs.
            Preview.Get(key);
        }
        catch (Exception error)
        {
            Preview.SetBase(key, previous);
            throw new System.IO.InvalidDataException(error.Message, error);
        }
        _inputs[id] = value;
        HasEdits = true;
    }

    internal void AddStat(StatDef<double> def, Vector2 point)
    {
        List<StatDef<double>> definitions = [.. _extra, def];
        Commit(definitions, CopyLinks());
        PlaceNode(def.Id, point);
    }

    internal void DeleteStat(string id)
    {
        List<StatDef<double>> definitions = _extra.Where(d => d.Id != id).ToList();
        List<Link> links = CopyLinks();
        links.RemoveAll(l => l.Source == id || l.Target == id);
        Commit(definitions, links);
        _inputs.Remove(id);
        _simulationLayout.Remove(id);
        _focusLayout.Remove(id);
        if (FocusId == id || Scope is EScope.Incoming or EScope.Outgoing || HasExpandedInputs)
        {
            SetFocus(FocusId, Scope);
        }
    }

    // Source rules keep their indices, even when multiple rules share both endpoints.
    // Temporary links follow them. Copy IDs because each candidate owns its keys.
    private List<Link> CopyLinks() => _simulation.Scalings.Select(rule => new Link
    {
        Source = _simulation.GetDef(rule.Source).Id,
        Target = _simulation.GetDef(rule.Target).Id,
        Per = rule.Per,
        Amount = rule.Amount,
        Op = rule.Op
    }).ToList();

    internal void ChangeLink(int index, Link? link)
    {
        List<Link> links = CopyLinks();
        Link? removed = null;
        if (link is not Link next)
        {
            removed = links[index];
            links.RemoveAt(index);
        }
        else if (index < 0)
        {
            links.Add(next);
        }
        else if (links[index] == next)
        {
            return;
        }
        else
        {
            links[index] = next;
        }

        Commit(_extra, links);
        if (FocusId != null && index < 0 && link is Link added)
        {
            _simulationLayout.TryAdd(added.Source, new Placement());
            _simulationLayout.TryAdd(added.Target, new Placement());
        }
        if (FocusId != null && Scope != EScope.Direct && (removed != null || index < 0))
        {
            SetFocus(FocusId, Scope);
        }
        else if (FocusId != null && removed is Link old && (old.Source == FocusId || old.Target == FocusId))
        {
            StatKey source = Registry.GetKey(old.Source);
            StatKey target = Registry.GetKey(old.Target);
            if (!Registry.Dependencies.Any(rule => rule.Source == source && rule.Target == target))
            {
                _focusLayout.Remove(old.Source == FocusId ? old.Target : old.Source);
            }
        }
    }

    internal void Reset()
    {
        HasEdits = false;
        _extra.Clear();
        _simulation = _original;
        _simulationLayout.Clear();
        SetFocus(null);
        SetMode(true);
        Preview = CreateSample();
    }

    private GraphPreview CreateSample()
    {
        _inputs.Clear();
        foreach ((string id, double value) in _data.Inputs)
        {
            if (_original.TryGetKey(id, out _))
            {
                _inputs.Add(id, value);
            }
        }
        return CreatePreview(_original);
    }

    // Sweep isolated collections so sampling never writes to the live preview.
    internal double[] Sample(string source, string target, int start, int count, bool original)
    {
        GraphRegistry registry = original ? _original : Registry;
        GraphPreview values = CreatePreview(registry);
        StatKey input = registry.GetKey(source);
        StatKey output = registry.GetKey(target);
        double[] series = new double[count];
        for (int i = 0; i < count; i++)
        {
            values.SetBase(input, start + i);
            series[i] = values.Get(output);
        }
        return series;
    }

    private GraphPreview CreatePreview(GraphRegistry registry)
    {
        GraphPreview preview = registry.Preview();
        foreach ((string id, double value) in _inputs)
        {
            if (registry.TryGetKey(id, out StatKey key))
            {
                preview.SetBase(key, value);
            }
        }

        return preview;
    }

    // Keys belong to one registry. Preserve registration order and resolve fresh keys.
    private void Commit(List<StatDef<double>> definitions, List<Link> links)
    {
        GraphRegistry candidate = _original.Rebuild(definitions, links);
        GraphPreview preview = CreatePreview(candidate);
        try
        {
            preview.Get(candidate.GetKeyAt(0));
        }
        catch (Exception error)
        {
            throw new System.IO.InvalidDataException(error.Message, error);
        }
        Preview = preview;
        HasEdits = true;
        _simulation = candidate;
        _extra = definitions;
    }
}
