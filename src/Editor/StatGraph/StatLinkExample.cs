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
    private readonly GraphRegistry _registry;
    private readonly DoubleField _input;
    private readonly DoubleField _baseValue;
    private readonly Label _steps = new();
    private readonly Label _result = new();
    private GraphPreview? _sample;

    internal StatLinkExample(GraphPreview preview, Link link)
    {
        StatKey source = preview.Registry.GetKey(link.Source);
        StatKey target = preview.Registry.GetKey(link.Target);
        _registry = preview.Registry;
        StatGraphText text = StatGraphText.Current;
        name = "link-example";
        Add(new Label(text.ExampleHeader));
        var inputs = new VisualElement();
        inputs.AddToClassList("row");
        Add(inputs);
        _input = AddInput(inputs, _registry.GetDef(source).Name, preview.Get(source));
        _baseValue = AddInput(inputs, string.Format(text.ExampleTargetBaseFormat, _registry.GetDef(target).Name), preview.GetBase(target));
        _steps.name = "example-steps";
        _result.name = "example-result";
        Add(_steps);
        Add(_result);
    }

    private DoubleField AddInput(VisualElement row, string label, double value)
    {
        var field = new DoubleField(label)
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
        try
        {
            _sample = _registry.Example(link);
        }
        catch (InvalidDataException error)
        {
            _sample = null;
            _steps.text = error.Message;
            _result.text = "";
            return false;
        }

        Recalculate();
        return true;
    }

    private void Recalculate()
    {
        if (_sample == null)
        {
            return;
        }

        try
        {
            GraphRule rule = _sample.Registry.Scalings[0];
            _sample.SetBase(rule.Source, _input.value);
            _sample.SetBase(rule.Target, _baseValue.value);
            (_steps.text, _result.text) = _sample.Example();
        }
        catch (System.Exception error) when (error is InvalidDataException or System.ArithmeticException)
        {
            _steps.text = error.Message;
            _result.text = "";
        }
    }
}
