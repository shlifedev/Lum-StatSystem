#nullable enable
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

internal sealed class StatGraphNode : VisualElement
{
    private readonly StatGraphSession _session;
    private readonly StatGraphExtensionHost _extensions;
    private readonly StatKey _key;
    private readonly GraphRule[] _rules;
    internal GraphFormula? Calculation { get; }
    private int InputCount => _rules.Length + (Calculation?.Inputs.Count ?? 0);
    private readonly Label[] _contributions;
    private readonly Label? _total;
    private readonly DoubleField? _input;
    internal string Id { get; }
    internal Label Formula { get; } = new() { pickingMode = PickingMode.Ignore };
    internal Color Tint { get; }
    internal float Width => InputCount == 0 ? 194 : 244;
    internal float Height => 54 + (_session.IsSimulating ? 39 : 0) + 30 * InputCount +
        (InputCount == 0 ? (_session.IsSimulating ? 0 : 30) : (_session.IsSimulating ? 39 : 0));
    internal float FormulaHeight => InputCount == 0 ? 0 : _session.IsVertical && _session.IsSimulating ? 40 : 54;
    private StatGraphSession.Placement Placement => _session.Positions[Id];
    internal Vector2? SavedPoint => _session.IsVertical ? Placement.Vertical : Placement.Horizontal;
    internal Vector2 Point => SavedPoint.GetValueOrDefault();
    internal Vector2 Output => Point + (_session.IsVertical
        ? new Vector2(Width * 0.5f, Height)
        : new Vector2(Width, Height * 0.5f));
    internal Vector2 Input(int row) => Point + (_session.IsVertical
        ? new Vector2(Width * (row + 1) / (InputCount + 1), -FormulaHeight)
        : new Vector2(0, 68 + (_session.IsSimulating ? 39 : 0) + row * 30));

    internal StatGraphNode(StatGraphSession session, string id, Action<string, double> change, StatGraphExtensionHost extensions)
    {
        _session = session;
        _extensions = extensions;
        Id = id;
        name = $"stat-{id}";
        _key = session.Registry.GetKey(id);
        StatDef<double> def = session.Registry.GetDef(_key);
        Tint = ColorFor(id);
        _rules = session.Registry.Scalings.Where(rule => rule.Target == _key).ToArray();
        Calculation = session.Registry.Formulas.FirstOrDefault(formula => formula.Target == _key);
        _contributions = new Label[InputCount];
        AddToClassList("node");
        EnableInClassList("derived", InputCount > 0);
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
        else
        {
            _extensions.AddHeader(def, head);
        }

        if (session.IsSimulating)
        {
            var numbers = Row("numbers");
            if (InputCount != 0)
            {
                numbers.Add(new Label(text.Base));
            }
            _input = new DoubleField { name = "base", isDelayed = true, tooltip = text.SimulationBaseTooltip };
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
        else if (InputCount == 0)
        {
            var row = Row("field");
            row.Add(Text(session.CategoryName(def.Category), "spacer"));
            row.Add(new Label(string.Format(text.BaseValueFormat, def.DefaultValue)));
        }

        for (int i = 0; i < InputCount; i++)
        {
            bool scaling = i < _rules.Length;
            StatKey source = scaling ? _rules[i].Source : Calculation!.Inputs[i - _rules.Length];
            StatDef<double> from = session.Registry.GetDef(source);
            var row = Row("field");
            row.Add(Text(StatLabel(from), "spacer"));
            Label amount = Text(scaling ? text.OperationName(_rules[i].Op) : $"ƒ {i - _rules.Length + 1}", "amount");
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
        if (session.IsSimulating && InputCount > 0)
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
                double current = session.Preview.GetBase(_key);
                change(id, session.Registry.IsInteger ? Math.Clamp(current + direction, int.MinValue, int.MaxValue) : current + direction);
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
        GraphPreview preview = _session.Preview;
        _input?.SetValueWithoutNotify(preview.GetBase(_key));
        if (InputCount == 0)
        {
            return;
        }

        StatGraphText text = StatGraphText.Current;
        string expression;
        if (_session.IsSimulating)
        {
            StatTextLabels labels = text.BreakdownLabels with { ShouldUseStatIds = _session.ShouldUseStatIds };
            expression = preview.Expression(_key, Calculation, labels);
            if (Calculation != null)
            {
                for (int i = 0; i < Calculation.Inputs.Count; i++)
                {
                    _contributions[_rules.Length + i].text = preview.Get(Calculation.Inputs[i]).ToString();
                }
            }
            for (int i = 0; i < _rules.Length; i++)
            {
                GraphRule rule = _rules[i];
                IFormattable? amount = preview.GetAmount(rule);
                _contributions[i].text = amount != null ? StatText.FormatAmount(rule.Op, amount, labels) : text.Inactive;
            }

            if (_total != null)
            {
                _total.text = preview.Get(_key).ToString();
            }
        }
        else
        {
            string sum = text.Base;
            if (Calculation != null)
            {
                string names = string.Join(", ", Calculation.Inputs.Select(k => StatLabel(_session.Registry.GetDef(k))));
                sum += $" + {Calculation.Name}({names})";
            }
            string percent = "";
            string product = "";
            string extra = "";
            foreach (GraphRule rule in _rules)
            {
                StatDef<double> from = _session.Registry.GetDef(rule.Source);
                string label = StatLabel(from);
                string unit = rule.Per == 1 && _session.Registry.IsInteger ? label : $"trunc({label} ÷ {rule.Per})";
                string sign = rule.Amount < 0 ? " − " : " + ";
                string term = $"{unit} × {Math.Abs(rule.Amount)}";
                if (rule.Op == EStatOperation.Percent)
                {
                    percent += sign + Paint(term + "%", ColorFor(from.Id));
                }
                else if (rule.Op == EStatOperation.Flat)
                {
                    sum += sign + Paint(term, ColorFor(from.Id));
                }
                else if (rule.Op == EStatOperation.Multiply)
                {
                    product += " × (1" + sign + Paint(term + "%", ColorFor(from.Id)) + ")";
                }
                else
                {
                    extra += " → " + Paint($"{text.OperationName(rule.Op)}({unit} × {rule.Amount})", ColorFor(from.Id));
                }
            }

            expression = percent.Length == 0 && product.Length == 0 ? sum : $"({sum})";
            if (percent.Length > 0)
            {
                expression += $" × (1{percent})";
            }
            expression += product + extra;
        }

        Formula.text = expression;
        Formula.tooltip = expression;
    }

    private string StatLabel(StatDef<double> def) => _session.ShouldUseStatIds ? def.Id : def.Name;

    private static string Paint(string value, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGBA(color)}>{value}</color>";

    private Color ColorFor(string id)
    {
        if (_session.IsTemporary(id))
        {
            return new Color32(205, 175, 255, 255);
        }

        StatKey key = _session.Registry.GetKey(id);
        if (_extensions.GetColor(_session.Registry.GetDef(key)) is Color color)
        {
            return color;
        }

        return (key.Index % 5) switch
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
