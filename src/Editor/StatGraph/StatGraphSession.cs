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

    internal readonly record struct Link
    {
        public required string Source { get; init; }
        public required string Target { get; init; }
        public required int Per { get; init; }
        public required int Amount { get; init; }
        public required EStatOperation Op { get; init; }

        internal void Register(StatRegistry registry)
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
            registry.AddScaling(registry.GetKey(Source), registry.GetKey(Target), Per, Amount, Op);
            if (registry.Scalings.Count == count)
            {
                throw new System.IO.InvalidDataException(StatGraphText.Current.ErrorNonzeroAmount);
            }
        }
    }

    private readonly StatGraphData _data;
    private readonly StatRegistry _original;
    private StatRegistry _simulation;
    private List<StatDef> _extra = new();
    private readonly Dictionary<string, int> _inputs = new(StringComparer.Ordinal);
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
    internal StatRegistry Registry => IsSimulating ? _simulation : _original;
    internal Dictionary<string, Placement> Positions => FocusId != null ? _focusLayout : IsSimulating ? _simulationLayout : _layout;
    internal StatCollection Preview { get; private set; }
    internal string FirstId => _original.OrderedKeys.Select(key => _original.GetDef(key).Id).First(_layout.ContainsKey);

    internal StatGraphSession(StatGraphData data)
    {
        _data = data;
        _original = data.Registry;
        if (_original == null || !_original.IsFrozen || _original.Count == 0)
        {
            throw new InvalidOperationException(StatGraphText.Current.ErrorRegistryRequired);
        }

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

    internal StatScalingRule? GetOriginalRule(int index) =>
        index < _original.Scalings.Count ? _original.Scalings[index] : null;

    internal StatScalingRule GetSimulationRule(int index) => _simulation.Scalings[index];

    internal string CategoryName(string id) =>
        _data.CategoryNames?.GetValueOrDefault(id) ?? (id.Length == 0 ? StatGraphText.Current.Uncategorized : id);

    internal string Id(StatKey key) => Registry.GetDef(key).Id;
    internal StatDef Definition(string id) => Registry.GetDef(Registry.GetKey(id));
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
        var position = new Placement();
        if (IsVertical)
        {
            position.Vertical = point;
        }
        else
        {
            position.Horizontal = point;
        }
        Positions.Add(id, position);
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

    internal void SetInput(string id, int value)
    {
        HasEdits = true;
        _inputs[id] = value;
        Preview.SetBase(_simulation.GetKey(id), value);
    }

    internal void AddStat(StatDef def, Vector2 point)
    {
        List<StatDef> definitions = [.. _extra, def];
        Commit(definitions, CopyLinks());
        PlaceNode(def.Id, point);
    }

    internal void DeleteStat(string id)
    {
        List<StatDef> definitions = _extra.Where(d => d.Id != id).ToList();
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

    private StatCollection CreateSample()
    {
        _inputs.Clear();
        if (_data.BaseValues != null)
        {
            foreach ((string id, int value) in _data.BaseValues)
            {
                if (_original.TryGetKey(id, out _))
                {
                    _inputs.Add(id, value);
                }
            }
        }

        return CreatePreview(_original);
    }

    // Sweep isolated collections so sampling never writes to the live preview.
    internal int[] Sample(string source, string target, int start, int count, bool original)
    {
        StatRegistry registry = original ? _original : Registry;
        StatCollection values = CreatePreview(registry);
        StatKey input = registry.GetKey(source);
        StatKey output = registry.GetKey(target);
        int[] series = new int[count];
        for (int i = 0; i < count; i++)
        {
            values.SetBase(input, start + i);
            series[i] = values.Get(output);
        }
        return series;
    }

    private StatCollection CreatePreview(StatRegistry registry)
    {
        var preview = new StatCollection(registry);
        foreach ((string id, int value) in _inputs)
        {
            if (registry.TryGetKey(id, out StatKey key))
            {
                preview.SetBase(key, value);
            }
        }

        return preview;
    }

    // Keys belong to one registry. Preserve registration order and resolve fresh keys.
    private void Commit(List<StatDef> definitions, List<Link> links)
    {
        var candidate = new StatRegistry();
        for (int index = 0; index < _original.Count; index++)
        {
            candidate.Register(_original.GetDef(_original.GetKeyAt(index)));
        }

        foreach (StatDef def in definitions)
        {
            candidate.Register(def);
        }

        foreach (StatFormula formula in _original.Formulas)
        {
            StatKey[] inputs = formula.Inputs.Select(key => candidate.GetKeyAt(key.Index)).ToArray();
            candidate.AddFormula(candidate.GetKeyAt(formula.Target.Index), inputs, formula.Evaluate, formula.Name);
        }

        foreach (Link link in links)
        {
            link.Register(candidate);
        }

        try
        {
            candidate.Freeze();
        }
        catch (System.IO.InvalidDataException error)
        {
            throw new System.IO.InvalidDataException(StatGraphText.Current.FormatCycleError(error.Message), error);
        }
        Preview = CreatePreview(candidate);
        HasEdits = true;
        _simulation = candidate;
        _extra = definitions;
    }
}
