using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lumera.Stats.Playground.Samples;
using Lumera.Stats;
using Lumera.Stats.Editor;
using Scope = Lumera.Stats.Editor.StatGraphSession.EScope;
using Link = Lumera.Stats.Editor.StatGraphSession.Link;

namespace Lumera.Stats.Playground;

internal sealed record Node(StatDef<double> Def, int Index, double Base, double Value, bool Visible, bool Temporary,
    int? Depth, string Formula, string Breakdown);
internal sealed record Edge(string From, string To, string Label, string Value, int Op, double Per, double Amount,
    string? Original, int OriginalOp, double OriginalPer, double OriginalAmount, int EditOp, double EditPer, double EditAmount);
internal sealed record Graph(Node[] Nodes, Edge[] Edges, string[] Order, string? Focus, bool Edited,
    bool Simulation, bool Incoming, bool Outgoing, int Inputs, int Outputs, string First, bool Integer);
internal sealed record Labels(StatGraphText Text, string[] Ops, string[] Tips, string[] AmountLabels, string[] Sources);

[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Serialization)]
[JsonSerializable(typeof(Graph))]
[JsonSerializable(typeof(Labels))]
internal partial class WebJson : JsonSerializerContext;

[SupportedOSPlatform("browser")]
public static partial class StatGraph
{
    private static readonly IStatGraphSource[] SOURCES =
        [new SampleStatGraphSource(), new Game01MapleStory(), new Game02WowClassic(), new Game03Elin()];
    private static StatGraphSession _session = new(SOURCES[0].Load());
    private static StatGraphText Text => StatGraphText.Current;

    public static void Main()
    {
    }

    [JSExport]
    public static string Language(int index)
    {
        StatGraphText.Current = StatGraphText.Create((EStatGraphLanguage)index);
        EStatOperation[] ops = Enum.GetValues<EStatOperation>();
        var labels = new Labels(Text, ops.Select(Text.OperationName).ToArray(), ops.Select(Text.OperationHelp).ToArray(),
            ops.Select(Text.AmountLabel).ToArray(), SOURCES.Select(s => s.Name).ToArray());
        return JsonSerializer.Serialize(labels, WebJson.Default.Labels);
    }

    [JSExport]
    public static void Load(int index) => _session = new StatGraphSession(SOURCES[index].Load());

    [JSExport]
    public static void Mode(bool simulation)
    {
        _session.SetMode(simulation);
        _session.SetFocus(_session.FocusId, _session.Scope);
    }

    [JSExport]
    public static void Focus(string id, int scope) => _session.SetFocus(id, (Scope)scope);

    [JSExport]
    public static void Reset() => _session.Reset();

    [JSExport]
    public static void SetInput(string id, double value) => _session.SetInput(id, value);

    [JSExport]
    public static string Snapshot(string selected, bool ids)
    {
        GraphRegistry registry = _session.Registry;
        GraphPreview values = _session.Preview;
        StatTextLabels labels = Text.BreakdownLabels with { ShouldUseStatIds = ids };
        Node[] nodes = registry.OrderedKeys.Select(key =>
        {
            StatDef<double> def = registry.GetDef(key);
            string id = def.Id;
            GraphFormula? formula = registry.Formulas.FirstOrDefault(f => f.Target == key);
            string expression = "";
            double value = def.DefaultValue;
            double input = def.DefaultValue;
            if (_session.IsSimulating)
            {
                input = values.GetBase(key);
                value = values.Get(key);
                expression = values.Breakdown(key, labels, out bool formulaOnly);
                if (formula != null)
                {
                    string arguments = string.Join(", ", formula.Inputs.Select(k =>
                        ids ? $"{_session.Id(k)}={values.Get(k)}" : values.Get(k).ToString()));
                    string call = $"{formula.Name}({arguments})";
                    expression = formulaOnly
                        ? $"{call} → {value}" : $"{call} · {expression}";
                }
            }
            return new Node(def, key.Index, input, value, _session.Positions.ContainsKey(id),
                _session.IsTemporary(id), _session.GetDistance(id), formula?.Name ?? "", expression);
        }).ToArray();
        Edge[] edges = registry.Dependencies.Select((pair, index) =>
        {
            string from = _session.Id(pair.Source);
            string to = _session.Id(pair.Target);
            if (index >= registry.Scalings.Count)
            {
                GraphFormula f = registry.Formulas.First(item => item.Target == pair.Target);
                string argument = _session.IsSimulating ? values.Get(pair.Source).ToString()
                    : $"ƒ {Array.IndexOf(f.Inputs.ToArray(), pair.Source) + 1}";
                return new Edge(from, to, $"ƒ {f.Name}", argument, -1, 0, 0, null, -1, 0, 0, -1, 0, 0);
            }
            GraphRule rule = registry.Scalings[index];
            GraphRule? original = _session.GetOriginalRule(index);
            GraphRule edit = _session.GetSimulationRule(index);
            string amount = Text.OperationName(rule.Op);
            if (_session.IsSimulating)
            {
                amount = values.GetAmount(rule) is IFormattable a ? StatText.FormatAmount(rule.Op, a, labels) : Text.Inactive;
            }
            return new Edge(from, to, Text.FormatRule(rule), amount, (int)rule.Op, rule.Per, rule.Amount,
                original.HasValue ? Text.FormatRule(original.Value) : null, (int)(original?.Op ?? default),
                original?.Per ?? 0, StatGraphSession.DisplayAmount(original?.Op ?? default, original?.Amount ?? 0), (int)edit.Op, edit.Per, StatGraphSession.DisplayAmount(edit.Op, edit.Amount));
        }).ToArray();
        if (!registry.TryGetKey(selected, out _))
        {
            selected = _session.FocusId ?? _session.FirstId;
        }
        string[] order = registry.EvalOrder.ToArray().Select(i => _session.Id(registry.GetKeyAt(i))).ToArray();
        var graph = new Graph(nodes, edges, order, _session.FocusId, _session.HasEdits, _session.IsSimulating,
            _session.IsTracing(selected, Scope.Incoming), _session.IsTracing(selected, Scope.Outgoing),
            _session.GetDistances(selected, Scope.Incoming).Count - 1, _session.GetDistances(selected, Scope.Outgoing).Count - 1,
            _session.FirstId, registry.IsInteger);
        return JsonSerializer.Serialize(graph, WebJson.Default.Graph);
    }

    [JSExport]
    public static double[] Sample(string from, string to, int start, int count, bool original)
    {
        if (count is < 2 or > 513 || (long)start + count - 1 > int.MaxValue)
        {
            throw new InvalidDataException(string.Format(Text.RangeHint, 512));
        }
        return _session.Sample(from, to, start, count, original);
    }

    [JSExport]
    public static string Edit(int index, string from, string to, double per, double amount, int operation)
    {
        try
        {
            _session.ChangeLink(index, new Link { Source = from, Target = to, Per = per, Amount = StatGraphSession.StoredAmount((EStatOperation)operation, amount), Op = (EStatOperation)operation });
            if (!_session.IsSimulating)
            {
                Mode(true);
            }
            return "";
        }
        catch (Exception error)
        {
            return error.Message;
        }
    }

    [JSExport]
    public static void DeleteLink(int index)
    {
        if (_session.IsSimulating && _session.GetOriginalRule(index) == null)
        {
            _session.ChangeLink(index, null);
        }
    }

    [JSExport]
    public static string Example(string from, string to, double per, double amount, int operation, double input, double basis)
    {
        try
        {
            var link = new Link { Source = from, Target = to, Per = per, Amount = StatGraphSession.StoredAmount((EStatOperation)operation, amount), Op = (EStatOperation)operation };
            GraphPreview sample = _session.Registry.Example(link);
            sample.SetBase(sample.Registry.GetKey(from), input);
            sample.SetBase(sample.Registry.GetKey(to), basis);
            (string steps, string result) = sample.Example();
            return $"{steps}\n{result}";
        }
        catch (Exception error)
        {
            return error.Message;
        }
    }

    [JSExport]
    public static string AddStat(string id, string name, string category, double basis)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Text.ErrorEmptyName;
        }
        if (id.Length is 0 or > 64 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '-' && c != '.'))
        {
            return Text.ErrorInvalidId;
        }
        if (_session.Registry.TryGetKey(id, out _))
        {
            return string.Format(Text.ErrorDuplicateIdFormat, id);
        }
        _session.AddStat(new StatDef<double> { Id = id, Name = name, Category = category, DefaultValue = basis,
            MinValue = _session.Registry.Minimum, Order = int.MaxValue }, default);
        return "";
    }

    [JSExport]
    public static void Place(string id)
    {
        _session.PlaceNode(id, default);
    }

    [JSExport]
    public static void DeleteStat(string id)
    {
        if (_session.IsSimulating && _session.IsTemporary(id))
        {
            _session.DeleteStat(id);
        }
    }
}
