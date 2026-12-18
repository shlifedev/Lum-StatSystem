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
    private sealed class Wire(StatGraphNode from, StatGraphNode to, int row, TextElement label, int index, bool temporary)
    {
        internal readonly StatGraphNode From = from;
        internal readonly StatGraphNode To = to;
        internal readonly int Row = row;
        internal readonly TextElement Label = label;
        internal readonly int Index = index;
        internal readonly bool IsTemporary = temporary;
        internal Vector2 Middle;
        internal readonly Vector2[] Points = new Vector2[6];
        internal int PointCount;
    }

    private readonly StatGraphWindow _window;
    private readonly StatGraphExtensionHost _extensions;
    private readonly VisualElement _plane = new() { pickingMode = PickingMode.Ignore };
    private readonly Dictionary<string, StatGraphNode> _nodes = new();
    private readonly List<Wire> _wires = new();
    private StatGraphSession _session = null!;
    private StatGroupMap? _groups;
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

    internal StatGraphCanvas(StatGraphWindow window, StatGraphExtensionHost extensions)
    {
        _window = window;
        _extensions = extensions;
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

    internal void Rebuild(StatGraphSession session, bool fit, StatGroupMap? groups)
    {
        Cancel();
        _session = session;
        _plane.Clear();
        _nodes.Clear();
        _wires.Clear();
        _selected = null;
        _groups = groups;
        if (groups != null)
        {
            groups.Build(session);
            _plane.Add(groups);
            Fit();
            return;
        }
        foreach (string id in session.Positions.Keys)
        {
            var node = new StatGraphNode(session, id, ChangeValue, _extensions);
            _nodes.Add(id, node);
            _plane.Add(node.Formula);
            _plane.Add(node);
        }
        var rows = new Dictionary<string, int>();
        int edgeIndex = 0;
        foreach ((StatKey input, StatKey output) in session.Registry.Dependencies)
        {
            int index = edgeIndex++;
            string source = session.Id(input);
            string target = session.Id(output);
            int row = rows.GetValueOrDefault(target);
            rows[target] = row + 1;
            if (!_nodes.TryGetValue(source, out StatGraphNode? from) || !_nodes.TryGetValue(target, out StatGraphNode? to))
            {
                continue;
            }

            string caption = $"{session.Definition(source).Name} → {session.Definition(target).Name}";
            TextElement label;
            bool temporary = false;
            if (index < session.Registry.Scalings.Count)
            {
                GraphRule rule = session.Registry.Scalings[index];
                temporary = session.GetOriginalRule(index) == null;
                StatGraphText text = StatGraphText.Current;
                string ruleText = RuleText(rule);
                label = new Button(() => _window.EditLink(source, target, index))
                {
                    name = $"rule-{index}",
                    text = ruleText,
                    tooltip = $"{caption}\n{text.OperationName(rule.Op)} · {ruleText}\n" +
                        (temporary ? text.WireEditDeleteTooltip : text.WireEditSimulationTooltip)
                };
            }
            else
            {
                GraphFormula formula = to.Calculation!;
                label = new Label($"ƒ  {formula.Name}")
                {
                    enableRichText = false,
                    tooltip = $"{caption}\n{formula.Name} · {StatGraphText.Current.OriginalButton}"
                };
                label.AddToClassList("formula-input");
            }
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

    internal static string RuleText(GraphRule rule) => StatGraphText.Current.FormatRule(rule);

    private void ChangeValue(string id, double value)
    {
        try
        {
            _session.SetInput(id, value);
        }
        catch (System.IO.InvalidDataException error)
        {
            _window.Status(error.Message);
        }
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
        if (_groups != null || _session == null)
        {
            return;
        }
        StatGraphNode? hit = Hit(evt.localMousePosition);
        Wire? wire = _wires.Find(w => w.Label == evt.target);
        if (hit == null)
        {
            wire ??= HitWire(evt.localMousePosition);
        }
        if (hit != null && wire == null && !_session.IsTemporary(hit.Id))
        {
            _extensions.AppendMenu(_session.Definition(hit.Id), evt);
        }
        if (!_session.IsSimulating && (hit != null || wire != null))
        {
            return;
        }
        StatGraphText text = StatGraphText.Current;
        if (wire != null)
        {
            evt.StopPropagation();
            if (wire.Index >= _session.Registry.Scalings.Count)
            {
                return;
            }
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
        if (_nodes.Count == _session.Registry.Count)
        {
            evt.menu.AppendAction(text.MenuAddNode, _ => { }, DropdownMenuAction.Status.Disabled);
            return;
        }
        foreach (StatKey key in _session.Registry.OrderedKeys)
        {
            StatDef<double> def = _session.Registry.GetDef(key);
            if (_nodes.ContainsKey(def.Id))
            {
                continue;
            }
            string category = _session.CategoryName(def.Category);
            evt.menu.AppendAction($"{text.MenuAddNode}/{category}/{def.Name}  ({def.Id})", _ => _window.AddNode(def.Id, point));
        }
    }

    // Use the same segments for rendering and picking, with a six-point hit radius at any zoom.
    private Wire? HitWire(Vector2 local)
    {
        Wire? nearest = null;
        float best = 6f / _scale;
        Vector2 point = ToGraph(local);
        foreach (Wire wire in _wires)
        {
            for (int i = 1; i < wire.PointCount; i++)
            {
                float distance = HandleUtility.DistancePointToLineSegment(point, wire.Points[i - 1], wire.Points[i]);
                if (distance <= best)
                {
                    best = distance;
                    nearest = wire;
                }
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
            target is DoubleField || target.GetFirstAncestorOfType<DoubleField>() != null)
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
            if (wire.Index < _session.Registry.Scalings.Count)
            {
                _window.EditLink(wire.From.Id, wire.To.Id, wire.Index);
            }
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
        var labels = new List<Vector2>(_wires.Count);
        var bends = new List<(float Along, float Low, float High)>();
        var blocked = new List<(float Low, float High)>();
        bool vertical = _session.IsVertical;
        Vector2 along = Direction;
        Vector2 across = vertical ? Vector2.right : Vector2.up;
        float halfLabel = vertical ? 13 : 47;
        float clearance = vertical ? 53 : 21;
        foreach (Wire wire in _wires)
        {
            Vector2 start = wire.From.Output;
            Vector2 end = wire.To.Input(wire.Row);
            float first = Vector2.Dot(start, along);
            float last = Vector2.Dot(end, along);
            float from = Vector2.Dot(start, across);
            float to = Vector2.Dot(end, across);

            // Prefer the target row for horizontal links and the source column for vertical links.
            // The badge sits on a straight run with room for the port and arrowhead.
            wire.PointCount = 0;
            wire.Points[wire.PointCount++] = start;
            if (!TryElbow(vertical) && !TryElbow(!vertical))
            {
                RouteAround();
            }
            wire.Points[wire.PointCount++] = end;
            labels.Add(wire.Middle);
            wire.Label.style.left = wire.Middle.x - 47;
            wire.Label.style.top = wire.Middle.y - 12;

            bool TryElbow(bool labelAtSource)
            {
                float labelAlong = labelAtSource ? first + halfLabel + 20 : last - halfLabel - 22;
                Vector2 label = along * labelAlong + across * (labelAtSource ? from : to);
                float low = labelAtSource ? labelAlong + halfLabel + 6 : first + 18;
                float high = labelAtSource ? last - 18 : labelAlong - halfLabel - 6;
                if (high < low || OverlapsLabel(label))
                {
                    return false;
                }

                float near = Mathf.Min(from, to);
                float far = Mathf.Max(from, to);
                float bend = (low + high) / 2;
                for (int i = 0; i <= (high - low) / 8; i++)
                {
                    float candidate = (low + high) / 2 + AlternatingOffset(i) * 8;
                    if (candidate >= low && candidate <= high &&
                        !bends.Any(b => Mathf.Abs(candidate - b.Along) < 7 && near < b.High && far > b.Low))
                    {
                        bend = candidate;
                        break;
                    }
                }

                foreach (StatGraphNode node in _nodes.Values)
                {
                    if (node == wire.From || node == wire.To)
                    {
                        continue;
                    }
                    float left = Start(node) - 8;
                    float right = Start(node) + Length(node) + 8;
                    if (left >= last || right <= first)
                    {
                        continue;
                    }
                    float top = Side(node) - clearance;
                    float bottom = Side(node) + Breadth(node) + clearance;
                    if (left < bend && right > bend ? near < bottom && far > top :
                        left >= bend ? to > top && to < bottom : from > top && from < bottom)
                    {
                        return false;
                    }
                }

                if (from != to)
                {
                    wire.Points[wire.PointCount++] = along * bend + across * from;
                    wire.Points[wire.PointCount++] = along * bend + across * to;
                    bends.Add((bend, near, far));
                }
                wire.Middle = label;
                return true;
            }

            void RouteAround()
            {
                // Long links and backwards drags need a clear lane outside intervening nodes.
                blocked.Clear();
                float exit = first + 22;
                float entry = last - 22;
                foreach (StatGraphNode node in _nodes.Values)
                {
                    if (Start(node) <= Mathf.Max(exit, entry) + halfLabel &&
                        Start(node) + Length(node) >= Mathf.Min(exit, entry) - halfLabel)
                    {
                        blocked.Add((Side(node) - clearance, Side(node) + Breadth(node) + clearance));
                    }
                }
                float center = (from + to) / 2;
                for (int i = 0; ; i++)
                {
                    float track = center + AlternatingOffset(i) * (vertical ? 102 : 31);
                    Vector2 label = along * ((first + last) / 2) + across * track;
                    if (blocked.Any(b => track > b.Low && track < b.High) || OverlapsLabel(label))
                    {
                        continue;
                    }
                    wire.Points[wire.PointCount++] = along * exit + across * from;
                    wire.Points[wire.PointCount++] = along * exit + across * track;
                    wire.Points[wire.PointCount++] = along * entry + across * track;
                    wire.Points[wire.PointCount++] = along * entry + across * to;
                    wire.Middle = label;
                    break;
                }
            }
        }
        MarkDirtyRepaint();

        bool OverlapsLabel(Vector2 point) =>
            labels.Any(p => Mathf.Abs(p.x - point.x) < 100 && Mathf.Abs(p.y - point.y) < 29);

        static int AlternatingOffset(int step) => step % 2 == 0 ? step / 2 : -(step + 1) / 2;
    }

    internal void Fit()
    {
        _fitted = true;
        if ((_groups == null && _nodes.Count == 0) || contentRect.width <= 1 || contentRect.height <= 1)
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
            for (int i = 1; i < wire.PointCount - 1; i++)
            {
                low = Vector2.Min(low, wire.Points[i]);
                high = Vector2.Max(high, wire.Points[i]);
            }
            low = Vector2.Min(low, wire.Middle - new Vector2(48, 14));
            high = Vector2.Max(high, wire.Middle + new Vector2(48, 14));
        }
        if (_groups != null)
        {
            low = Vector2.zero;
            high = _groups.Extent;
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
        pen.strokeColor = _session != null && _session.IsSimulating
            ? new Color32(47, 60, 69, 255)
            : new Color32(52, 52, 52, 255);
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
            pen.strokeColor = wire.From.Tint;
            pen.BeginPath();
            Vector2 end = _pan + wire.Points[0] * _scale;
            pen.MoveTo(end);
            for (int i = 1; i < wire.PointCount; i++)
            {
                Vector2 start = end;
                end = _pan + wire.Points[i] * _scale;
                if (!wire.IsTemporary)
                {
                    pen.LineTo(end);
                    continue;
                }

                float length = Vector2.Distance(start, end);
                Vector2 axis = (end - start).normalized;
                for (float offset = 0; offset < length; offset += 10)
                {
                    pen.MoveTo(start + axis * offset);
                    pen.LineTo(start + axis * Mathf.Min(offset + 5, length));
                }
            }
            pen.Stroke();

            Vector2 direction = (wire.Points[wire.PointCount - 1] - wire.Points[wire.PointCount - 2]).normalized;
            Vector2 tip = end - direction * (5 * _scale);
            Vector2 normal = new(-direction.y, direction.x);
            float size = Mathf.Clamp(8 * _scale, 4, 10);
            pen.fillColor = wire.From.Tint;
            pen.BeginPath();
            pen.MoveTo(tip);
            pen.LineTo(tip - direction * size + normal * (size * 0.55f));
            pen.LineTo(tip - direction * size - normal * (size * 0.55f));
            pen.ClosePath();
            pen.Fill();
        }
        if (_source != null)
        {
            pen.strokeColor = _source.Tint;
            pen.BeginPath();
            Vector2 start = _pan + _source.Output * _scale;
            Vector2 offset = Direction * (Vector2.Dot(_mouse - start, Direction) * 0.5f);
            pen.MoveTo(start);
            pen.LineTo(start + offset);
            pen.LineTo(_mouse - offset);
            pen.LineTo(_mouse);
            pen.Stroke();
        }
    }
}
