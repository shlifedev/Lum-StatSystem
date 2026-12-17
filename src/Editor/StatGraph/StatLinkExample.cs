#nullable enable
using System.IO;
using UnityEngine.UIElements;
using Link = Lumera.Stats.Editor.StatGraphSession.Link;

namespace Lumera.Stats.Editor;

/// <summary>
/// Evaluates one link with editable sample values, isolated from the rest of the graph.
/// </summary>
internal sealed class StatLinkExample : VisualElement
{
    private readonly StatDef _source;
    private readonly StatDef _target;
    private readonly IntegerField _input;
    private readonly IntegerField _baseValue;
    private readonly Label _steps = new();
    private readonly Label _result = new();
    private StatCollection? _sample;

    internal StatLinkExample(StatCollection preview, Link link)
    {
        StatKey source = preview.Registry.GetKey(link.Source);
        StatKey target = preview.Registry.GetKey(link.Target);
        _source = preview.Registry.GetDef(source);
        _target = preview.Registry.GetDef(target);
        StatGraphText text = StatGraphText.Current;
        name = "link-example";
        Add(new Label(text.ExampleHeader));
        var inputs = new VisualElement();
        inputs.AddToClassList("row");
        Add(inputs);
        _input = AddInput(inputs, _source.Name, preview.Get(source));
        _baseValue = AddInput(inputs, string.Format(text.ExampleTargetBaseFormat, _target.Name), preview.GetBase(target));
        _steps.name = "example-steps";
        _result.name = "example-result";
        Add(_steps);
        Add(_result);
    }

    private IntegerField AddInput(VisualElement row, string label, int value)
    {
        var field = new IntegerField(label)
        {
            value = value,
            tooltip = string.Format(StatGraphText.Current.ExampleOnlyTooltipFormat, label)
        };
        field.labelElement.enableRichText = false;
        field.RegisterValueChangedCallback(_ => Recalculate());
        row.Add(field);
        return field;
    }

    internal bool TrySetRule(Link link)
    {
        var registry = new StatRegistry();
        registry.Register(_source);
        registry.Register(_target);
        try
        {
            link.Register(registry);
        }
        catch (InvalidDataException error)
        {
            _sample = null;
            _steps.text = error.Message;
            _result.text = "";
            return false;
        }

        registry.Freeze();
        _sample = new StatCollection(registry);
        Recalculate();
        return true;
    }

    private void Recalculate()
    {
        if (_sample == null)
        {
            return;
        }

        StatGraphText text = StatGraphText.Current;
        StatScalingRule rule = _sample.Registry.Scalings[0];
        _sample.SetBase(rule.Source, _input.value);
        _sample.SetBase(rule.Target, _baseValue.value);
        int input = _sample.Get(rule.Source);
        StatBreakdown result = _sample.GetBreakdown(rule.Target);
        string steps = rule.Per == 1 ? input.ToString() : $"trunc({input} ÷ {rule.Per})";
        if (result.Contributions.Count == 0)
        {
            _steps.text = $"{steps}  →  {text.Inactive}";
            _result.text = $"{string.Format(text.BaseValueFormat, result.BaseValue)}  →  {result.FinalValue}";
            return;
        }

        long amount = result.Contributions[0].Amount;
        string effect = StatText.FormatAmount(rule.Op, amount, text.ShortLabels);
        string unit = rule.Op == EStatOperation.Percent ? "%" : "";
        _steps.text = $"{steps} × {rule.Amount}{unit}  →  {effect}";
        string term = amount < 0 ? $"− {-amount}" : $"+ {amount}";
        int value = result.BaseValue;
        string expression = rule.Op switch
        {
            EStatOperation.Percent => $"{value} × (1 {term}%)",
            EStatOperation.Multiply => $"{value} {effect}",
            EStatOperation.Diminishing => $"{value} × (1 − exp(−k))",
            EStatOperation.Override => string.Format(text.ExampleOverrideFormat, value, amount),
            EStatOperation.Min => $"max({value}, {amount})",
            EStatOperation.Max => $"min({value}, {amount})",
            _ => $"{value} {term}"
        };
        System.Int128 unbounded = result.OverrideValue ?? result.AfterDiminishing;
        if (unbounded != result.FinalValue && rule.Op is not (EStatOperation.Min or EStatOperation.Max))
        {
            expression += string.Format(text.ExampleClampedSuffixFormat, unbounded);
        }
        _result.text = $"{expression}  →  {result.FinalValue}";
    }
}
