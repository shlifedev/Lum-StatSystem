#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lumera.Stats.Editor;

/// <summary>
/// Keeps the simulation local to one window. A replacement registry must freeze successfully before it takes effect.
/// </summary>
internal sealed class StatGraphSession
{
    internal enum EScope
    {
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
    }

    private readonly StatGraphData _data;
    private readonly StatRegistry _original;
    private StatRegistry _simulation;
    private List<StatDef> _extra = new();
    private List<Link> _links = new();
    private readonly Dictionary<string, int> _inputs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Placement> _layout = new();
    private readonly Dictionary<string, Placement> _simulationLayout = new();
    private readonly Dictionary<string, Placement> _focusLayout = new();

    private readonly Dictionary<string, int> _distances = new();

    internal bool IsVertical { get; set; }
    internal EScope Scope { get; private set; }
    internal bool IsSimulating { get; private set; }
    internal bool HasEdits { get; private set; }
    internal string? FocusId { get; private set; }
    internal StatRegistry Registry => IsSimulating ? _simulation : _original;
    internal Dictionary<string, Placement> Positions => FocusId != null ? _focusLayout : IsSimulating ? _simulationLayout : _layout;
    internal StatCollection Preview { get; private set; }
    internal int OriginalRuleCount => _original.Scalings.Count;

    internal string FirstId => _original.OrderedKeys.Select(key => _original.GetDef(key).Id).First(_layout.ContainsKey);

    internal StatGraphSession(StatGraphData data)
    {
        _data = data;
        _original = data.Registry;
        if (_original == null || !_original.IsFrozen || _original.Count == 0)
        {
            throw new InvalidOperationException("The source must supply a frozen registry with at least one stat.");
        }

        _simulation = _original;
        Preview = CreateSample();
        foreach (StatScalingRule rule in _original.Scalings)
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

    internal string CategoryName(string id) =>
        _data.CategoryNames?.GetValueOrDefault(id) ?? (id.Length == 0 ? "Uncategorized" : id);

    internal string Id(StatKey key) => Registry.GetDef(key).Id;
    internal StatDef Definition(string id) => Registry.GetDef(Registry.GetKey(id));
    internal bool IsTemporary(string id) => !_original.TryGetKey(id, out _);

    // Count each stat once at its shortest distance, even when several rules connect the same pair.
    internal Dictionary<string, int> GetDistances(string id, EScope scope)
    {
        bool incoming = scope == EScope.Incoming;
        ILookup<StatKey, StatKey> edges = Registry.Scalings.ToLookup(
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

    internal int? GetDistance(string id) => _distances.TryGetValue(id, out int steps) ? steps : null;

    // Focus leaves the overview layout intact. Hidden stats still contribute to calculations.
    internal void SetFocus(string? id, EScope scope = EScope.Direct)
    {
        _focusLayout.Clear();
        _distances.Clear();
        FocusId = null;
        Scope = EScope.Direct;
        if (id == null || !Registry.TryGetKey(id, out StatKey center))
        {
            return;
        }

        FocusId = id;
        Scope = scope;
        if (scope != EScope.Direct)
        {
            foreach ((string key, int steps) in GetDistances(id, scope))
            {
                _distances.Add(key, steps);
                _focusLayout.Add(key, new Placement());
            }
            return;
        }

        _focusLayout.Add(id, new Placement());
        foreach (StatScalingRule rule in Registry.Scalings)
        {
            if (rule.Target == center || rule.Source == center)
            {
                _focusLayout.TryAdd(Id(rule.Source == center ? rule.Target : rule.Source), new Placement());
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
        Commit(definitions, _links);
        PlaceNode(def.Id, point);
    }

    internal void DeleteStat(string id)
    {
        List<StatDef> definitions = _extra.Where(d => d.Id != id).ToList();
        List<Link> links = _links.Where(l => l.Source != id && l.Target != id).ToList();
        Commit(definitions, links);
        _inputs.Remove(id);
        _simulationLayout.Remove(id);
        _focusLayout.Remove(id);
        if (FocusId == id || Scope != EScope.Direct)
        {
            SetFocus(FocusId, Scope);
        }
    }

    internal void ChangeLink(int index, Link? link)
    {
        List<Link> links = [.. _links];
        Link? removed = null;
        if (link is not Link next)
        {
            removed = links[index - OriginalRuleCount];
            links.RemoveAt(index - OriginalRuleCount);
        }
        else if (index < 0)
        {
            links.Add(next);
        }
        else
        {
            links[index - OriginalRuleCount] = next;
        }

        Commit(_extra, links);
        if (FocusId != null && index < 0 && link is Link added)
        {
            _simulationLayout.TryAdd(added.Source, new Placement());
            _simulationLayout.TryAdd(added.Target, new Placement());
        }
        if (Scope != EScope.Direct && (removed != null || index < 0))
        {
            SetFocus(FocusId, Scope);
        }
        else if (FocusId != null && removed is Link old && (old.Source == FocusId || old.Target == FocusId))
        {
            StatKey source = Registry.GetKey(old.Source);
            StatKey target = Registry.GetKey(old.Target);
            if (!Registry.Scalings.Any(rule => rule.Source == source && rule.Target == target))
            {
                _focusLayout.Remove(old.Source == FocusId ? old.Target : old.Source);
            }
        }
    }

    internal void Reset()
    {
        HasEdits = false;
        _extra.Clear();
        _links.Clear();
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

        foreach (StatScalingRule rule in _original.Scalings)
        {
            StatKey source = candidate.GetKeyAt(rule.Source.Index);
            StatKey target = candidate.GetKeyAt(rule.Target.Index);
            candidate.AddScaling(source, target, rule.Per, rule.Amount, rule.Op);
        }

        foreach (Link link in links)
        {
            candidate.AddScaling(candidate.GetKey(link.Source), candidate.GetKey(link.Target), link.Per, link.Amount, link.Op);
        }

        if (candidate.Scalings.Count != OriginalRuleCount + links.Count)
        {
            throw new System.IO.InvalidDataException("Enter a nonzero amount to create a link with this operation.");
        }

        candidate.Freeze();
        Preview = CreatePreview(candidate);
        HasEdits = true;
        _simulation = candidate;
        _extra = definitions;
        _links = links;
    }
}
