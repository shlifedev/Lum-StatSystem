#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Inspects a direct dependency while evaluating the entire registry for every sampled base value.
/// </summary>
internal sealed class StatGraphAnalysis
{
    private const int MAX_STEPS = 512;
    private readonly VisualElement _view;
    private readonly Action<string, string, int> _edit;
    private readonly Action<string> _status;
    private readonly StatCurvePlot _plot;
    private readonly IntegerField _low;
    private readonly IntegerField _high;
    private readonly DoubleField _per;
    private readonly DoubleField _amount;
    private readonly SliderInt _cursor;
    private readonly Toggle _compare;
    private readonly Button _pair;
    private readonly Button _rule;
    private StatGraphSession _session = null!;
    private readonly List<(string Source, string Target, int Index)> _links = new();
    private (string Source, string Target, int Index) _link;
    private string _selected = "";
    private bool _gain;
    private bool _settingRange;
    private double[] _values = [];
    private double[]? _original;
    private bool CanCompare => _session.IsSimulating && !_session.IsTemporary(_link.Source) && !_session.IsTemporary(_link.Target);

    internal StatGraphAnalysis(VisualElement view, Action<string, string, int> edit, Action<string> status)
    {
        _view = view;
        _edit = edit;
        _status = status;
        _cursor = view.Q<SliderInt>("cursor");
        _compare = view.Q<Toggle>("compare");
        _pair = view.Q<Button>("pair");
        _rule = view.Q<Button>("rule");
        _low = view.Q<IntegerField>("low");
        _high = view.Q<IntegerField>("high");
        _per = view.Q<DoubleField>("per");
        _amount = view.Q<DoubleField>("amount");
        _plot = new StatCurvePlot(view.Q("plot"), index => _cursor.value = _low.value + index);
        _pair.clicked += ChooseLink;
        _rule.clicked += () => _edit(_link.Source, _link.Target, _link.Index);
        view.Q<Button>("curve").clicked += () => SetGain(false);
        view.Q<Button>("gain").clicked += () => SetGain(true);
        _cursor.RegisterValueChangedCallback(evt =>
        {
            if (_settingRange)
            {
                return;
            }
            if (_session.IsSimulating)
            {
                try
                {
                    _session.SetInput(_link.Source, evt.newValue);
                }
                catch (InvalidDataException error)
                {
                    _cursor.SetValueWithoutNotify(evt.previousValue);
                    _status(error.Message);
                    return;
                }
            }
            ReadPoint();
        });
        _compare.RegisterValueChangedCallback(_ => Sample());
        _low.RegisterValueChangedCallback(evt => SetRange(_low, evt.previousValue));
        _high.RegisterValueChangedCallback(evt => SetRange(_high, evt.previousValue));
        _per.RegisterValueChangedCallback(_ => ChangeRule());
        _amount.RegisterValueChangedCallback(_ => ChangeRule());
    }

    internal void Reset()
    {
        _selected = "";
        _link = default;
        _gain = false;
        _compare.SetValueWithoutNotify(true);
    }

    internal void Bind(StatGraphSession session, string selected)
    {
        _session = session;
        StatGraphText text = StatGraphText.Current;
        _view.Q<Button>("curve").text = text.Curve;
        _view.Q<Button>("gain").text = text.Gain;
        _compare.text = text.Compare;
        Label("range-label", text.InputRange);
        Label("per-label", text.FieldPer);
        Label("no-links", text.NoLinks);
        _links.Clear();
        int index = 0;
        foreach ((StatKey source, StatKey target) in session.Registry.Dependencies)
        {
            _links.Add((session.Id(source), session.Id(target), index++));
        }

        int match = selected == _selected ? _links.IndexOf(_link) : -1;
        if (match < 0)
        {
            match = _links.FindIndex(link => link.Source == selected || link.Target == selected);
        }
        _selected = selected;
        Show("no-links", match < 0);
        Show("series", match >= 0);
        _view.Q(className: "analysis-bar").SetEnabled(match >= 0);
        _status(text.AnalysisHint);
        if (match < 0)
        {
            return;
        }
        Select(match);
    }

    private string Caption(int index)
    {
        var link = _links[index];
        return $"{_session.Definition(link.Source).Name} → {_session.Definition(link.Target).Name}";
    }

    private void ChooseLink()
    {
        var menu = new GenericMenu();
        foreach (var link in _links)
        {
            string detail = link.Index < _session.Registry.Scalings.Count
                ? StatGraphText.Current.FormatRule(_session.Registry.Scalings[link.Index])
                : "ƒ";
            menu.AddItem(new GUIContent($"{Caption(link.Index)}   {detail}  [{link.Index + 1}]"),
                link == _link, () => Select(link.Index));
        }
        menu.DropDown(_pair.worldBound);
    }

    private void Select(int index)
    {
        bool changed = _link.Source != _links[index].Source;
        _link = _links[index];
        _pair.text = $"{Caption(index)}   ▾";
        _pair.tooltip = $"{_link.Source} → {_link.Target}";
        int value = int.CreateSaturating(_session.Preview.GetBase(_session.Preview.Registry.GetKey(_link.Source)));
        if (changed)
        {
            int start = (int)Math.Clamp(value is >= 0 and <= 50 ? 0L : (long)value - 25, int.MinValue, int.MaxValue - 50);
            _low.SetValueWithoutNotify(start);
            _high.SetValueWithoutNotify(start + 50);
        }
        bool scaling = index < _session.Registry.Scalings.Count;
        Show("coefficient", scaling && _session.IsSimulating);
        _rule.SetEnabled(scaling);
        _rule.tooltip = "";
        if (!scaling)
        {
            StatKey target = _session.Registry.GetKey(_link.Target);
            _rule.text = $"ƒ  {_session.Registry.Formulas.First(f => f.Target == target).Name}";
        }
        else
        {
            UpdateRule();
        }
        Show("compare", CanCompare);
        Sample(value);
    }

    private void UpdateRule()
    {
        GraphRule rule = _session.Registry.Scalings[_link.Index];
        _per.SetValueWithoutNotify(rule.Per);
        _amount.SetValueWithoutNotify(StatGraphSession.DisplayAmount(rule.Op, rule.Amount));
        Label("amount-label", StatGraphText.Current.AmountLabel(rule.Op));
        _rule.text = StatGraphText.Current.FormatRule(rule);
        _rule.tooltip = StatGraphText.Current.OperationName(rule.Op);
    }

    private void ChangeRule()
    {
        try
        {
            _session.ChangeLink(_link.Index, new StatGraphSession.Link
            {
                Source = _link.Source,
                Target = _link.Target,
                Per = _per.value,
                Amount = StatGraphSession.StoredAmount(_session.Registry.Scalings[_link.Index].Op, _amount.value),
                Op = _session.Registry.Scalings[_link.Index].Op
            });
            UpdateRule();
            Sample();
        }
        catch (InvalidDataException error)
        {
            UpdateRule();
            _status(error.Message);
        }
    }

    private void SetRange(IntegerField field, int previous)
    {
        long steps = (long)_high.value - _low.value;
        if (steps <= 0 && field == _low && _low.value < int.MaxValue)
        {
            long width = (long)_high.value - previous;
            _high.SetValueWithoutNotify((int)Math.Min(int.MaxValue, _low.value + width));
        }
        else if (steps <= 0 && field == _high && _high.value > int.MinValue)
        {
            long width = (long)previous - _low.value;
            _low.SetValueWithoutNotify((int)Math.Max(int.MinValue, _high.value - width));
        }
        else if (steps is < 1 or > MAX_STEPS)
        {
            field.SetValueWithoutNotify(previous);
            _status(string.Format(StatGraphText.Current.RangeHint, MAX_STEPS));
            return;
        }
        Sample();
    }

    private void Sample(int? point = null)
    {
        StatGraphText text = StatGraphText.Current;
        bool compare = CanCompare && _compare.value;
        int count = _high.value - _low.value + 1;
        int start = _low.value;
        try
        {
            _values = _session.Sample(_link.Source, _link.Target, start, count, false);
            _original = compare ? _session.Sample(_link.Source, _link.Target, start, count, true) : null;
        }
        catch (Exception error)
        {
            // User-defined formulas may be undefined for part of a requested interval.
            _values = [];
            Show("plot", false);
            _view.Q(className: "readout").style.display = DisplayStyle.None;
            _status(error.GetBaseException().Message);
            return;
        }
        Show("plot", true);
        _view.Q(className: "readout").style.display = DisplayStyle.Flex;
        _status(text.AnalysisHint);
        Show("baseline", compare);
        Show("before", compare);
        Show("difference", compare);
        string originalRule = _session.GetOriginalRule(_link.Index) is GraphRule rule
            ? text.FormatRule(rule) : "";
        Label("baseline", $"− −  {text.OriginalButton}  {originalRule}");
        Label("current", $"━━  {(_session.IsSimulating ? text.SimulationButton : text.OriginalButton)}  {_rule.text}");
        SetGain(_gain, point);
    }

    private void SetGain(bool gain, int? point = null)
    {
        _gain = gain;
        _view.Q("gain").EnableInClassList("selected", gain);
        _view.Q("curve").EnableInClassList("selected", !gain);
        if (_values.Length == 0)
        {
            return;
        }
        int selected = point ?? _cursor.value;
        _settingRange = true;
        _cursor.lowValue = _low.value + (gain ? 1 : 0);
        _cursor.highValue = _high.value;
        _cursor.SetValueWithoutNotify(Math.Clamp(selected, _cursor.lowValue, _cursor.highValue));
        _settingRange = false;
        _plot.SetSeries(_low.value, _values, _original, gain);
        ReadPoint();
    }

    private void ReadPoint()
    {
        int value = _cursor.value;
        int index = value - _low.value;
        StatGraphText text = StatGraphText.Current;
        string name = _session.Definition(_link.Source).Name;
        Label("point", _gain ? $"{name}  {value - 1} → {value}" : $"{name}  {value}");
        double current = _plot.Value(_values, index);
        string mode = _session.IsSimulating ? text.SimulationButton : text.OriginalButton;
        Label("after", $"{mode}  {Format(current)}");
        if (_original != null)
        {
            double before = _plot.Value(_original, index);
            Label("before", $"{text.OriginalButton}  {Format(before)}");
            Label("difference", $"{text.Difference}  {current - before:+0.########;-0.########;0}");
        }
        _plot.Select(index);
    }

    private string Format(double value) => _gain ? value.ToString("+0.########;-0.########;0") : value.ToString();
    private void Label(string name, string content) => _view.Q<Label>(name).text = content;
    private void Show(string name, bool show) => _view.Q(name).style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
}
