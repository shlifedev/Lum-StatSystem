#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Groups directed links by category. A category can be both a supplier and a consumer
/// even though the underlying stat graph is acyclic.
/// </summary>
internal sealed class StatGroupMap(string? expanded, Action<string?> openGroup, Action<string> openStat) : VisualElement
{
    private const float WIDTH = 212;
    private const float HEIGHT = 58;
    private const float GAP = 84;
    private const float SPACING = 24;
    private readonly List<(string From, string To, Vector2 Start, Vector2 End, int Direction)> _edges = new();
    private string? _hover;
    private bool _vertical;

    internal string? Expanded { get; private set; } = expanded;
    internal int Count { get; private set; }
    internal Vector2 Extent { get; private set; }

    internal void Build(StatGraphSession session)
    {
        Clear();
        _edges.Clear();
        _hover = null;
        _vertical = session.IsVertical;
        style.position = Position.Absolute;
        generateVisualContent -= Draw;
        generateVisualContent += Draw;
        GraphRegistry registry = session.Registry;
        StatGraphText text = StatGraphText.Current;
        ILookup<string, StatKey> members = registry.OrderedKeys.ToLookup(k => registry.GetDef(k).Category);
        string[] categories = members.Select(g => g.Key).ToArray();
        Count = categories.Length;
        var links = registry.Dependencies
            .Select(e => (From: registry.GetDef(e.Source), To: registry.GetDef(e.Target)))
            .Where(e => e.From.Category != e.To.Category)
            .ToLookup(e => (From: e.From.Category, To: e.To.Category));
        if (Expanded != null && !members.Contains(Expanded))
        {
            Expanded = null;
        }

        // Keep the overview compact. Expansion shows only the chosen category's immediate neighbours.
        string[][] layers;
        if (Expanded is string center)
        {
            layers =
            [
                categories.Where(c => links.Contains((c, center))).ToArray(),
                [center],
                categories.Where(c => links.Contains((center, c))).ToArray()
            ];
        }
        else
        {
            int breadth = Mathf.CeilToInt(Mathf.Sqrt(Count * (_vertical ? 0.5f : 2f)));
            layers = categories.Chunk(breadth).ToArray();
        }

        float expandedHeight = Expanded == null ? HEIGHT : HEIGHT + 26 * members[Expanded].Count();
        float crossStep = (_vertical ? WIDTH : HEIGHT) + SPACING;
        float crossSize = Mathf.Max(layers.Max(l => l.Length) * crossStep - SPACING, _vertical ? WIDTH : expandedHeight);
        const float MARGIN = 48;
        float along = MARGIN;
        var sources = new Dictionary<string, (int Layer, Rect Bounds)>();
        var targets = new Dictionary<string, (int Layer, Rect Bounds)>();
        for (int i = 0; i < layers.Length; i++)
        {
            string[] layer = layers[i];
            if (layer.Length == 0)
            {
                continue;
            }
            float height = Expanded != null && i == 1 ? expandedHeight : HEIGHT;
            float across = 12 + (crossSize - (layer.Length - 1) * crossStep - (_vertical ? WIDTH : height)) / 2;
            foreach (string category in layer)
            {
                var rect = new Rect(_vertical ? across : along, _vertical ? along : across, WIDTH, height);
                if (Expanded == null || i != 2)
                {
                    sources.Add(category, (i, rect));
                }
                if (Expanded == null || i != 0)
                {
                    targets.Add(category, (i, rect));
                }
                AddCard(category, rect, i);
                across += crossStep;
            }
            along += (_vertical ? height : WIDTH) + GAP;
        }

        float total = along - GAP + MARGIN;
        Extent = _vertical ? new Vector2(crossSize + 24, total) : new Vector2(total, crossSize + 24);
        style.width = Extent.x;
        style.height = Extent.y;
        foreach (var group in links)
        {
            (string from, string to) = group.Key;
            if (Expanded != null && from != Expanded && to != Expanded)
            {
                continue;
            }
            (int first, Rect a) = sources[from];
            (int last, Rect b) = targets[to];
            int direction = Math.Sign(last - first);
            Vector2 axis = _vertical ? Vector2.up : Vector2.right;
            Vector2 start = a.center + axis * ((direction < 0 ? -1 : 1) * (_vertical ? a.height : a.width) / 2);
            Vector2 end = b.center + axis * ((direction > 0 ? -1 : 1) * (_vertical ? b.height : b.width) / 2);
            _edges.Add((from, to, start, end, direction));
        }

        void AddCard(string category, Rect rect, int layer)
        {
            bool active = category == Expanded;
            var card = new VisualElement();
            card.AddToClassList("group-card");
            card.EnableInClassList("expanded", active);
            card.style.left = rect.x;
            card.style.top = rect.y;
            card.style.width = rect.width;
            card.style.height = rect.height;
            string title = session.CategoryName(category);
            var button = new Button(() => openGroup(active ? null : category))
            {
                name = $"group-{category}",
                text = $"{(active ? "−" : "+")}   {title}",
                enableRichText = false,
                tooltip = title
            };
            button.AddToClassList("group-title");
            card.Add(button);
            string hint = $"{text.StatsButton} {members[category].Count()}";
            if (Expanded != null && !active)
            {
                var bundle = layer == 0 ? links[(category, Expanded)] : links[(Expanded, category)];
                hint += $"    ·    {(layer == 0 ? text.OutputsButton : text.InputsButton)} {bundle.Count()}";
                button.tooltip = string.Join("\n", bundle.Select(e => $"{e.From.Name} → {e.To.Name}"));
            }
            else
            {
                int incoming = links.Count(g => g.Key.To == category);
                int outgoing = links.Count(g => g.Key.From == category);
                hint += $"    ·    {text.InputsButton} {incoming}    {text.OutputsButton} {outgoing}";
            }
            var info = new Label(hint);
            info.AddToClassList("group-info");
            info.RegisterCallback<ClickEvent>(_ => openGroup(active ? null : category));
            card.Add(info);
            if (active)
            {
                foreach (StatKey key in members[category])
                {
                    StatDef<double> def = registry.GetDef(key);
                    var row = new Button(() => openStat(def.Id))
                    {
                        name = $"member-{def.Id}",
                        text = def.Name,
                        tooltip = def.Id,
                        enableRichText = false
                    };
                    row.AddToClassList("entry");
                    if (session.IsSimulating)
                    {
                        var value = new Label(session.Preview.Get(key).ToString());
                        value.AddToClassList("amount");
                        row.Add(value);
                    }
                    card.Add(row);
                }
            }
            card.RegisterCallback<PointerEnterEvent>(_ => Highlight(category));
            card.RegisterCallback<PointerLeaveEvent>(_ => Highlight(null));
            Add(card);
        }
    }

    private void Highlight(string? category)
    {
        _hover = category;
        MarkDirtyRepaint();
    }

    private void Draw(MeshGenerationContext context)
    {
        Painter2D pen = context.painter2D;
        Vector2 axis = _vertical ? Vector2.up : Vector2.right;
        foreach ((string from, string to, Vector2 start, Vector2 end, int direction) in _edges)
        {
            if (_hover != null && from != _hover && to != _hover)
            {
                continue;
            }

            bool muted = _hover == null && Expanded == null;
            pen.lineWidth = muted ? 1.5f : 2.5f;
            pen.strokeColor = muted ? new Color32(162, 162, 162, 125) : new Color32(218, 218, 218, 255);
            pen.fillColor = pen.strokeColor;
            pen.BeginPath();
            pen.MoveTo(start);
            // Same-lane links turn back outside the cards. Other links turn in the gap.
            Vector2 arrival = direction > 0 ? axis : -axis;
            Vector2 offset = direction == 0 ? axis * 30 : axis * (Vector2.Dot(end - start, axis) * 0.5f);
            pen.LineTo(start + offset);
            pen.LineTo(direction == 0 ? end + offset : end - offset);
            Vector2 normal = new(-arrival.y, arrival.x);
            pen.LineTo(end);
            pen.Stroke();
            pen.BeginPath();
            pen.MoveTo(end);
            pen.LineTo(end - arrival * 9 + normal * 4);
            pen.LineTo(end - arrival * 9 - normal * 4);
            pen.ClosePath();
            pen.Fill();
        }
    }
}
