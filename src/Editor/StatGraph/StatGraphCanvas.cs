#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Stores positions in graph space and keeps separate layouts for focused and overview modes.
/// </summary>
internal sealed class StatGraphCanvas : VisualElement
{
    private sealed class Wire(StatGraphNode from, StatGraphNode to, int row, Button label, int index, bool temporary)
    {
        internal readonly StatGraphNode From = from;
        internal readonly StatGraphNode To = to;
        internal readonly int Row = row;
        internal readonly Button Label = label;
        internal readonly int Index = index;
        internal readonly bool IsTemporary = temporary;
        internal Vector2 Middle;
    }

    private readonly StatGraphWindow _window;
    private readonly VisualElement _plane = new() { pickingMode = PickingMode.Ignore };
    private readonly Dictionary<string, StatGraphNode> _nodes = new();
    private readonly List<Wire> _wires = new();
    private StatGraphSession _session = null!;
    private StatGraphNode? _selected;
    private StatGraphNode? _moving;
    private StatGraphNode? _source;
    private StatGraphNode? _destination;
    private Vector2 _pan;
    private Vector2 _anchor;
    private Vector2 _mouse;
    private float _scale = 1;
    private int _pointer = -1;
    private bool _fitted = true;
    private Vector2 Direction => _session.IsVertical ? Vector2.up : Vector2.right;

    internal StatGraphCanvas(StatGraphWindow window)
    {
        _window = window;
        focusable = true;
        AddToClassList("canvas");
        _plane.AddToClassList("plane");
        Add(_plane);
        generateVisualContent += Draw;
        this.AddManipulator(new ContextualMenuManipulator(Menu));
        RegisterCallback<GeometryChangedEvent>(_ =>
        {
            if (_fitted)
            {
                Fit();
            }
        });
        RegisterCallback<WheelEvent>(evt =>
        {
            ZoomAt(_scale * Mathf.Pow(1.055f, -evt.delta.y), evt.localMousePosition);
            evt.StopPropagation();
        });
        RegisterCallback<PointerDownEvent>(Begin);
        RegisterCallback<PointerMoveEvent>(MovePointer);
        RegisterCallback<PointerUpEvent>(End);
        RegisterCallback<PointerCaptureOutEvent>(_ => Cancel());
        RegisterCallback<KeyDownEvent>(evt =>
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                Cancel();
            }
            else if (evt.keyCode == KeyCode.F && evt.target == this)
            {
                Fit();
            }
        });
    }

    internal void Rebuild(StatGraphSession session, bool fit)
    {
        Cancel();
        _session = session;
        _plane.Clear();
        _nodes.Clear();
        _wires.Clear();
        foreach (string id in session.Positions.Keys)
        {
            var node = new StatGraphNode(session, id, ChangeValue);
            _nodes.Add(id, node);
            _plane.Add(node.Formula);
            _plane.Add(node);
        }
        var rows = new Dictionary<string, int>();
        for (int i = 0; i < session.Registry.Scalings.Count; i++)
        {
            StatScalingRule rule = session.Registry.Scalings[i];
            string source = session.Id(rule.Source);
            string target = session.Id(rule.Target);
            int row = rows.GetValueOrDefault(target);
            rows[target] = row + 1;
            if (!_nodes.TryGetValue(source, out StatGraphNode? from) || !_nodes.TryGetValue(target, out StatGraphNode? to))
            {
                continue;
            }
            int index = i;
            bool temporary = session.GetOriginalRule(i) == null;
            StatGraphText text = StatGraphText.Current;
            string ruleText = RuleText(rule);
            var label = new Button(() => _window.EditLink(source, target, index))
            {
                name = $"rule-{i}",
                text = ruleText,
                tooltip = $"{session.Definition(source).Name} → {session.Definition(target).Name}\n" +
                    $"{text.OperationName(rule.Op)} · {ruleText}\n" +
                    (temporary ? text.WireEditDeleteTooltip : text.WireEditSandboxTooltip)
            };
            label.AddToClassList("wire");
            label.style.color = from.Tint;
            label.style.borderTopColor = label.style.borderBottomColor = from.Tint;
            label.style.borderLeftColor = label.style.borderRightColor = from.Tint;
            _plane.Add(label);
            _wires.Add(new Wire(from, to, row, label, index, temporary));
        }

        if (_nodes.Values.All(node => node.SavedPoint == null))
        {
            Arrange();
            return;
        }
        // Find space only for nodes added in another orientation or view.
        foreach (StatGraphNode node in _nodes.Values)
        {
            if (node.SavedPoint is Vector2 saved)
            {
                node.Move(saved);
                continue;
            }
            StatGraphNode? target = _wires.FirstOrDefault(w => w.From == node && w.To.SavedPoint != null)?.To;
            IEnumerable<StatGraphNode> placed = _nodes.Values.Where(n => n.SavedPoint != null);
            float edge = target != null ? placed.Min(n => Start(n)) - Length(node) - 164 :
                placed.Max(n => Start(n) + Length(n)) + 164;
            node.Move(_session.IsVertical ? new Vector2(0, edge + node.FormulaHeight) : new Vector2(edge, 0));
        }
        PositionWires();
        if (fit)
        {
            Fit();
        }
    }

    internal static string RuleText(StatScalingRule rule) => StatGraphText.Current.FormatRule(rule);

    private void ChangeValue(string id, int value)
    {
        _session.SetInput(id, value);
        foreach (StatGraphNode node in _nodes.Values)
        {
            node.Refresh();
        }
    }

    internal void Select(string id)
    {
        _selected?.RemoveFromClassList("selected");
        _selected = _nodes[id];
        _selected.AddToClassList("selected");
        MarkDirtyRepaint();
    }

    private void Menu(ContextualMenuPopulateEvent evt)
    {
        if (_session == null || !_session.IsSimulating)
        {
            return;
        }
        StatGraphNode? hit = Hit(evt.localMousePosition);
        Wire? wire = _wires.Find(w => w.Label == evt.target);
        if (hit == null)
        {
            wire ??= HitWire(evt.localMousePosition);
        }
        StatGraphText text = StatGraphText.Current;
        if (wire != null)
        {
            evt.StopPropagation();
            evt.menu.AppendAction(text.MenuEditLink, _ => _window.EditLink(wire.From.Id, wire.To.Id, wire.Index));
            if (wire.IsTemporary)
            {
                evt.menu.AppendAction(text.MenuDeleteLink, _ => _window.DeleteLink(wire.Index));
            }
            return;
        }
        if (hit != null)
        {
            if (_session.IsTemporary(hit.Id))
            {
                evt.menu.AppendAction(text.MenuDeleteTempStat, _ => _window.DeleteStat(hit.Id));
            }
            else if (_session.FocusId != hit.Id && _nodes.Count > 1 && !_wires.Any(w => w.From == hit || w.To == hit))
            {
                evt.menu.AppendAction(_session.FocusId == null ? text.MenuRemoveFromCanvas : text.MenuHideInView, _ =>
                {
                    _session.Positions.Remove(hit.Id);
                    _window.Refresh();
                });
            }
            return;
        }
        if (evt.target is Button)
        {
            return;
        }

        Vector2 point = ToGraph(evt.localMousePosition);
        evt.StopPropagation();
        evt.menu.AppendAction(text.MenuNewTempStat, _ => _window.NewStat(point));
        evt.menu.AppendSeparator();
        foreach (StatKey key in _session.Registry.OrderedKeys)
        {
            StatDef def = _session.Registry.GetDef(key);
            if (_nodes.ContainsKey(def.Id))
            {
                continue;
            }
            string category = _session.CategoryName(def.Category);
            evt.menu.AppendAction($"{text.MenuAddNode}/{category}/{def.Name}  ({def.Id})", _ => _window.AddNode(def.Id, point));
        }
    }

    // Drawing and hit detection share screen coordinates so the click tolerance stays constant at any zoom.
    private (Vector2 Start, Vector2 Mid, Vector2 End, Vector2 Handle) Curve(Wire wire)
    {
        Vector2 start = _pan + wire.From.Output * _scale;
        Vector2 end = _pan + wire.To.Input(wire.Row) * _scale;
        Vector2 mid = _pan + wire.Middle * _scale;
        float span = Mathf.Abs(Vector2.Dot(end - start, Direction));
        Vector2 handle = Direction * Mathf.Clamp(span * 0.25f, 12, 100);
        return (start, mid, end, handle);
    }

    private Wire? HitWire(Vector2 local)
    {
        Wire? nearest = null;
        float best = 6f;
        foreach (Wire wire in _wires)
        {
            (Vector2 start, Vector2 mid, Vector2 end, Vector2 handle) = Curve(wire);
            float distance = Mathf.Min(
                HandleUtility.DistancePointBezier(local, start, mid, start + handle, mid - handle),
                HandleUtility.DistancePointBezier(local, mid, end, mid + handle, end - handle));
            if (distance <= best)
            {
                best = distance;
                nearest = wire;
            }
        }
        return nearest;
    }

    private StatGraphNode? Hit(Vector2 local)
    {
        Vector2 point = ToGraph(local);
        foreach (StatGraphNode node in _nodes.Values.Reverse())
        {
            if (new Rect(node.Point, new Vector2(node.Width, node.Height)).Contains(point))
            {
                return node;
            }
        }
        return null;
    }

    private void Begin(PointerDownEvent evt)
    {
        if (evt.button != 0 || _pointer >= 0 || evt.target is not VisualElement target ||
            target is Button || target.GetFirstAncestorOfType<Button>() != null ||
            target is IntegerField || target.GetFirstAncestorOfType<IntegerField>() != null)
        {
            return;
        }
        Focus();
        Vector2 local = evt.localPosition;
        StatGraphNode? node = target as StatGraphNode ?? target.GetFirstAncestorOfType<StatGraphNode>();
        if (node != null)
        {
            _window.SelectStat(node.Id);
        }
        else if (HitWire(local) is Wire wire)
        {
            _window.EditLink(wire.From.Id, wire.To.Id, wire.Index);
            evt.StopPropagation();
            return;
        }
        if (target.name == "output" && _session.IsSimulating)
        {
            _source = node;
            _mouse = local;
        }
        else
        {
            _moving = node;
            _anchor = node == null ? local - _pan : ToGraph(local) - node.Point;
        }
        _pointer = evt.pointerId;
        this.CapturePointer(_pointer);
        evt.StopPropagation();
    }

    private void MovePointer(PointerMoveEvent evt)
    {
        if (_pointer != evt.pointerId)
        {
            return;
        }
        Vector2 local = evt.localPosition;
        if (_source != null)
        {
            _mouse = local;
            _destination?.RemoveFromClassList("destination");
            _destination = Hit(local);
            _destination?.AddToClassList("destination");
            MarkDirtyRepaint();
        }
        else if (_moving != null)
        {
            _fitted = false;
            _moving.Move(ToGraph(local) - _anchor);
            PositionWires();
        }
        else
        {
            _fitted = false;
            _pan = local - _anchor;
            TransformPlane();
        }
    }

    private void End(PointerUpEvent evt)
    {
        if (_pointer != evt.pointerId)
        {
            return;
        }
        StatGraphNode? source = _source;
        StatGraphNode? target = Hit(evt.localPosition);
        Cancel();
        if (source != null && target != null && source != target && contentRect.Contains(evt.localPosition))
        {
            _window.EditLink(source.Id, target.Id);
        }
    }

    private void Cancel()
    {
        int pointer = _pointer;
        _pointer = -1;
        _moving = null;
        _source = null;
        _destination?.RemoveFromClassList("destination");
        _destination = null;
        if (pointer >= 0 && this.HasPointerCapture(pointer))
        {
            this.ReleasePointer(pointer);
        }
        MarkDirtyRepaint();
    }

    internal void Arrange()
    {
        var depth = new Dictionary<string, int>();
        ReadOnlySpan<int> order = _session.Registry.EvalOrder;
        ILookup<string, Wire> inputs = _wires.ToLookup(w => w.To.Id);
        ILookup<string, Wire> outputs = _wires.ToLookup(w => w.From.Id);
        foreach (int index in order)
        {
            string id = _session.Id(_session.Registry.GetKeyAt(index));
            if (_nodes.ContainsKey(id))
            {
                depth[id] = inputs[id].Select(w => depth[w.From.Id] + 1).DefaultIfEmpty().Max();
            }
        }
        // Place short branches near their junction to reduce crossings through other layers.
        for (int i = order.Length - 1; i >= 0; i--)
        {
            string id = _session.Id(_session.Registry.GetKeyAt(order[i]));
            if (outputs.Contains(id))
            {
                depth[id] = outputs[id].Min(w => depth[w.To.Id]) - 1;
            }
        }

        float position = 0;
        foreach (IGrouping<int, StatGraphNode> layer in _nodes.Values.GroupBy(node => depth[node.Id]).OrderBy(group => group.Key))
        {
            float gap = _session.IsVertical ? 76 : 44;
            float across = -(layer.Sum(node => Breadth(node) + gap) - gap) / 2;
            float length = layer.Max(Length);
            foreach (StatGraphNode node in layer)
            {
                float along = position + (length - Length(node)) * 0.5f;
                Vector2 point = _session.IsVertical ? new Vector2(across, along) : new Vector2(along, across);
                node.Move(point + new Vector2(0, node.FormulaHeight));
                across += Breadth(node) + gap;
            }
            position += length + (_session.IsVertical ? 94 : 164);
        }
        PositionWires();
        Fit();
    }

    private float Start(StatGraphNode node) => _session.IsVertical ? node.Point.y - node.FormulaHeight : node.Point.x;
    private float Length(StatGraphNode node) => _session.IsVertical ? node.Height + node.FormulaHeight : node.Width;
    private float Breadth(StatGraphNode node) => _session.IsVertical ? node.Width : node.Height + node.FormulaHeight;
    private float Side(StatGraphNode node) => _session.IsVertical ? node.Point.x : node.Point.y - node.FormulaHeight;

    private void PositionWires()
    {
        var used = new List<Vector2>();
        bool vertical = _session.IsVertical;
        Vector2 cross = vertical ? Vector2.right : Vector2.up;
        foreach (Wire wire in _wires)
        {
            Vector2 start = wire.From.Output;
            Vector2 end = wire.To.Input(wire.Row);
            Vector2 mid = (start + end) / 2;
            float side = Vector2.Dot(mid, cross);
            float clearance = vertical ? 72 : 49;
            foreach (StatGraphNode node in _nodes.Values)
            {
                if (node == wire.From || node == wire.To)
                {
                    continue;
                }
                if (Start(node) > Vector2.Dot(start, Direction) && Start(node) + Length(node) < Vector2.Dot(end, Direction))
                {
                    side = Mathf.Min(side, Side(node) - clearance);
                }
            }
            if (Vector2.Dot(end - start, Direction) < (vertical ? 56 : 106))
            {
                side = Mathf.Min(Side(wire.From), Side(wire.To)) - clearance;
            }
            mid += cross * (side - Vector2.Dot(mid, cross));
            while (used.Any(p => Mathf.Abs(p.x - mid.x) < 100 && Mathf.Abs(p.y - mid.y) < 29))
            {
                mid -= cross * (vertical ? 102 : 31);
            }
            wire.Middle = mid;
            used.Add(mid);
            wire.Label.style.left = mid.x - 47;
            wire.Label.style.top = mid.y - 12;
        }
        MarkDirtyRepaint();
    }

    internal void Fit()
    {
        _fitted = true;
        if (_nodes.Count == 0 || contentRect.width <= 1 || contentRect.height <= 1)
        {
            return;
        }
        Vector2 low = new(float.MaxValue, float.MaxValue);
        Vector2 high = new(float.MinValue, float.MinValue);
        foreach (StatGraphNode node in _nodes.Values)
        {
            low = Vector2.Min(low, node.Point - new Vector2(20, node.FormulaHeight + 12));
            high = Vector2.Max(high, node.Point + new Vector2(node.Width + 20, node.Height + 12));
        }
        foreach (Wire wire in _wires)
        {
            low = Vector2.Min(low, wire.Middle - new Vector2(48, 14));
            high = Vector2.Max(high, wire.Middle + new Vector2(48, 14));
        }
        Vector2 extent = high - low;
        _scale = Mathf.Clamp(Mathf.Min((contentRect.width - 16) / extent.x, (contentRect.height - 16) / extent.y), 0.1f, 1);
        _pan = contentRect.center - (low + high) * (0.5f * _scale);
        TransformPlane();
    }

    internal void ActualSize() => ZoomAt(1, contentRect.center);
    internal void Zoom(float factor) => ZoomAt(_scale * factor, contentRect.center);
    private Vector2 ToGraph(Vector2 local) => (local - _pan) / _scale;

    private void ZoomAt(float scale, Vector2 pivot)
    {
        _fitted = false;
        Vector2 position = ToGraph(pivot);
        _scale = Mathf.Clamp(scale, 0.1f, 2);
        _pan = pivot - position * _scale;
        TransformPlane();
    }

    private void TransformPlane()
    {
        _plane.style.translate = new Translate(_pan.x, _pan.y);
        _plane.style.scale = new Scale(new Vector3(_scale, _scale, 1));
        _window.ZoomChanged(_scale);
        MarkDirtyRepaint();
    }

    private void Draw(MeshGenerationContext context)
    {
        Painter2D pen = context.painter2D;
        pen.lineWidth = 1;
        pen.strokeColor = new Color32(52, 52, 52, 255);
        float step = Mathf.Max(16, 28 * _scale);
        pen.BeginPath();
        for (float x = _pan.x % step; x < contentRect.width; x += step)
        {
            pen.MoveTo(new Vector2(x, 0));
            pen.LineTo(new Vector2(x, contentRect.height));
        }
        for (float y = _pan.y % step; y < contentRect.height; y += step)
        {
            pen.MoveTo(new Vector2(0, y));
            pen.LineTo(new Vector2(contentRect.width, y));
        }
        pen.Stroke();
        // Keep the selection visible at low zoom without changing node or port geometry.
        if (_selected != null)
        {
            Vector2 topLeft = _pan + _selected.Point * _scale;
            Vector2 bottomRight = topLeft + new Vector2(_selected.Width, _selected.Height) * _scale;
            pen.strokeColor = new Color32(235, 235, 235, 255);
            pen.lineWidth = 3;
            pen.lineJoin = LineJoin.Round;
            pen.BeginPath();
            pen.MoveTo(topLeft);
            pen.LineTo(new Vector2(bottomRight.x, topLeft.y));
            pen.LineTo(bottomRight);
            pen.LineTo(new Vector2(topLeft.x, bottomRight.y));
            pen.ClosePath();
            pen.Stroke();
        }
        pen.lineWidth = 2;
        foreach (Wire wire in _wires)
        {
            (Vector2 start, Vector2 mid, Vector2 end, Vector2 handle) = Curve(wire);
            pen.strokeColor = wire.From.Tint;
            pen.BeginPath();
            pen.MoveTo(start);
            Segment(start, mid);
            Segment(mid, end);
            pen.Stroke();

            // Show the flow direction just before the target port.
            Vector2 tip = end - Direction * (5 * _scale);
            Vector2 normal = new(-Direction.y, Direction.x);
            float size = Mathf.Clamp(8 * _scale, 4, 10);
            pen.fillColor = wire.From.Tint;
            pen.BeginPath();
            pen.MoveTo(tip);
            pen.LineTo(tip - Direction * size + normal * (size * 0.55f));
            pen.LineTo(tip - Direction * size - normal * (size * 0.55f));
            pen.ClosePath();
            pen.Fill();

            void Segment(Vector2 a, Vector2 b)
            {
                if (!wire.IsTemporary)
                {
                    pen.BezierCurveTo(a + handle, b - handle, b);
                    return;
                }

                // Draw temporary links as evenly spaced dashes in screen space.
                int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a, b) / 5), 8, 256);
                for (int i = 1; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    float u = 1 - t;
                    Vector2 p = u * u * u * a + 3 * u * u * t * (a + handle) +
                        3 * u * t * t * (b - handle) + t * t * t * b;
                    if (i % 2 == 0)
                    {
                        pen.MoveTo(p);
                    }
                    else
                    {
                        pen.LineTo(p);
                    }
                }
            }
        }
        if (_source != null)
        {
            pen.strokeColor = _source.Tint;
            pen.BeginPath();
            pen.MoveTo(_pan + _source.Output * _scale);
            pen.LineTo(_mouse);
            pen.Stroke();
        }
    }
}
