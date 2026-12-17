#nullable enable
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

internal sealed class StatGraphNode : VisualElement
{
    private readonly StatGraphSession _session;
    private readonly StatKey _key;
    private readonly StatScalingRule[] _inputs;
    private readonly Label[] _contributions;
    private readonly Label? _total;
    private readonly IntegerField? _input;
    internal string Id { get; }
    internal Label Formula { get; } = new() { pickingMode = PickingMode.Ignore };
    internal Color Tint { get; }
    internal float Width => _inputs.Length == 0 ? 194 : 244;
    internal float Height => 54 + (_session.IsSimulating ? 39 : 0) + 30 * _inputs.Length +
        (_inputs.Length == 0 ? (_session.IsSimulating ? 0 : 30) : (_session.IsSimulating ? 39 : 0));
    internal float FormulaHeight => _inputs.Length == 0 ? 0 : _session.IsVertical && _session.IsSimulating ? 40 : 54;
    private StatGraphSession.Placement Placement => _session.Positions[Id];
    internal Vector2? SavedPoint => _session.IsVertical ? Placement.Vertical : Placement.Horizontal;
    internal Vector2 Point => SavedPoint.GetValueOrDefault();
    internal Vector2 Output => Point + (_session.IsVertical
        ? new Vector2(Width * 0.5f, Height)
        : new Vector2(Width, Height * 0.5f));
    internal Vector2 Input(int row) => Point + (_session.IsVertical
        ? new Vector2(Width * (row + 1) / (_inputs.Length + 1), -FormulaHeight)
        : new Vector2(0, 68 + (_session.IsSimulating ? 39 : 0) + row * 30));

    internal StatGraphNode(StatGraphSession session, string id, Action<string, int> change)
    {
        _session = session;
        Id = id;
        name = $"stat-{id}";
        _key = session.Registry.GetKey(id);
        StatDef def = session.Registry.GetDef(_key);
        Tint = ColorFor(id);
        _inputs = session.Registry.Scalings.Where(rule => rule.Target == _key).ToArray();
        _contributions = new Label[_inputs.Length];
        AddToClassList("node");
        EnableInClassList("derived", _inputs.Length > 0);
        Formula.AddToClassList("formula");
        Formula.EnableInClassList("vertical", session.IsVertical);
        Formula.style.width = session.IsVertical ? Width : Width + 52;
        Formula.style.height = FormulaHeight;
        var head = Row("head");
        head.style.borderTopColor = Tint;
        var title = new VisualElement();
        title.AddToClassList("spacer");
        title.Add(Text(def.Name, "name"));
        title.Add(Text(id, "id"));
        head.Add(title);
        StatGraphText text = StatGraphText.Current;
        tooltip = $"{def.Name} ({id})";
        if (session.FocusId == id)
        {
            head.AddToClassList("focus-head");
            head.Add(Text(text.BadgeFocus, "focus-badge"));
        }
        else if (session.GetDistance(id) is int steps)
        {
            string relation = steps == 1 ? text.BadgeDirect : string.Format(text.BadgeStepsFormat, steps);
            head.Add(Text(relation, "distance"));
        }
        if (session.IsTemporary(id))
        {
            head.Add(Text(text.BadgeTemp, "badge"));
        }

        if (session.IsSimulating)
        {
            var numbers = Row("numbers");
            if (_inputs.Length != 0)
            {
                numbers.Add(new Label(text.Base));
            }
            _input = new IntegerField { name = "base", isDelayed = true, tooltip = text.SandboxBaseTooltip };
            _input.RegisterValueChangedCallback(evt => change(id, evt.newValue));
            numbers.Add(Step(-1));
            numbers.Add(_input);
            numbers.Add(Step(1));
            var port = Text("+", "port");
            port.name = "output";
            port.tooltip = text.OutputPortTooltip;
            port.style.backgroundColor = Tint;
            Vector2 offset = Output - Point;
            port.style.left = offset.x - 10;
            port.style.top = offset.y - 10;
            Add(port);
        }
        else if (_inputs.Length == 0)
        {
            var row = Row("field");
            row.Add(Text(session.CategoryName(def.Category), "spacer"));
            row.Add(new Label(string.Format(text.BaseValueFormat, def.DefaultValue)));
        }

        for (int i = 0; i < _inputs.Length; i++)
        {
            StatScalingRule rule = _inputs[i];
            StatDef from = session.Registry.GetDef(rule.Source);
            var row = Row("field");
            row.Add(Text(from.Name, "spacer"));
            Label amount = Text(text.OperationName(rule.Op), "amount");
            amount.style.color = ColorFor(from.Id);
            _contributions[i] = amount;
            row.Add(amount);
            if (!session.Positions.ContainsKey(from.Id))
            {
                row.tooltip = string.Format(text.HiddenContributorTooltipFormat, from.Name);
                continue;
            }
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList("dot");
            dot.style.backgroundColor = ColorFor(from.Id);
            Vector2 offset = Input(i) - Point;
            dot.style.left = offset.x - 6;
            dot.style.top = offset.y - 6;
            Add(dot);
        }
        if (session.IsSimulating && _inputs.Length > 0)
        {
            var row = Row("field");
            row.AddToClassList("final");
            row.Add(Text(text.Final, "spacer"));
            _total = Text("", "amount");
            _total.style.color = Tint;
            row.Add(_total);
        }
        Refresh();

        Button Step(int direction)
        {
            var step = new Button(() =>
            {
                int current = session.Preview.GetBase(_key);
                change(id, (int)Math.Clamp((long)current + direction, int.MinValue, int.MaxValue));
            }) { text = direction == 1 ? "+" : "−" };
            step.AddToClassList("tool");
            step.AddToClassList("step");
            return step;
        }
    }

    internal void Move(Vector2 point)
    {
        if (_session.IsVertical)
        {
            Placement.Vertical = point;
        }
        else
        {
            Placement.Horizontal = point;
        }
        style.left = point.x;
        style.top = point.y;
        Formula.style.left = point.x - (_session.IsVertical ? 0 : 26);
        Formula.style.top = point.y - FormulaHeight - (_session.IsVertical ? 0 : 9);
    }

    internal void Refresh()
    {
        StatCollection preview = _session.Preview;
        _input?.SetValueWithoutNotify(preview.GetBase(_key));
        if (_inputs.Length == 0)
        {
            return;
        }

        StatGraphText text = StatGraphText.Current;
        string expression;
        if (_session.IsSimulating)
        {
            StatBreakdown breakdown = preview.GetBreakdown(_key);
            StatTextLabels labels = text.BreakdownLabels;
            expression = StatText.FormatBreakdown(breakdown, " · ", labels);
            for (int i = 0; i < _inputs.Length; i++)
            {
                StatScalingRule rule = _inputs[i];
                long? amount = rule.GetAmount(preview.Get(rule.Source));
                _contributions[i].text = amount.HasValue ? StatText.FormatAmount(rule.Op, amount.Value, labels) : text.Inactive;
            }

            if (_total != null)
            {
                _total.text = breakdown.FinalValue.ToString();
            }
        }
        else
        {
            string sum = text.Base;
            string percent = "";
            string extra = "";
            foreach (StatScalingRule rule in _inputs)
            {
                StatDef from = _session.Registry.GetDef(rule.Source);
                string unit = rule.Per == 1 ? from.Name : $"trunc({from.Name} ÷ {rule.Per})";
                string sign = rule.Amount < 0 ? " − " : " + ";
                string term = $"{unit} × {Math.Abs((long)rule.Amount)}";
                if (rule.Op == EStatOperation.Percent)
                {
                    percent += sign + Paint(term + "%", ColorFor(from.Id));
                }
                else if (rule.Op == EStatOperation.Flat)
                {
                    sum += sign + Paint(term, ColorFor(from.Id));
                }
                else
                {
                    extra += " · " + Paint($"{text.OperationName(rule.Op)}({unit} × {rule.Amount})", ColorFor(from.Id));
                }
            }

            expression = (percent.Length == 0 ? sum : $"({sum}) × (1{percent})") + extra;
        }

        Formula.text = expression;
        Formula.tooltip = expression;
    }

    private static string Paint(string value, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{value}</color>";

    private Color ColorFor(string id)
    {
        if (_session.IsTemporary(id))
        {
            return new Color32(205, 175, 255, 255);
        }

        return (_session.Registry.GetKey(id).Index % 5) switch
        {
            0 => new Color32(255, 135, 141, 255),
            1 => new Color32(129, 228, 191, 255),
            2 => new Color32(255, 190, 119, 255),
            3 => new Color32(145, 199, 245, 255),
            _ => new Color32(216, 211, 130, 255)
        };
    }

    private VisualElement Row(string styleClass)
    {
        var row = new VisualElement();
        row.AddToClassList("row");
        row.AddToClassList(styleClass);
        Add(row);
        return row;
    }

    private static Label Text(string value, string styleClass)
    {
        var label = new Label(value) { enableRichText = false };
        label.AddToClassList(styleClass);
        return label;
    }
}
