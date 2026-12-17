#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using EScope = Lumera.Stats.Editor.StatGraphSession.EScope;
using Link = Lumera.Stats.Editor.StatGraphSession.Link;

namespace Lumera.Stats.Editor;

/// <summary>
/// Displays the selected source’s stat graph. Closing the window discards simulation inputs and temporary changes.
/// </summary>
public sealed class StatGraphWindow : EditorWindow
{
    private const string LAYOUT = "Packages/com.lumera.stats/Editor/StatGraph/StatGraphWindow.uxml";
    private StatGraphSession _session = null!;
    private StatGraphCanvas _canvas = null!;
    private VisualElement _root = null!;
    private VisualElement _shade = null!;
    private ScrollView _form = null!;
    private ToolbarSearchField _search = null!;
    private string _selected = "";
    private PopupField<IStatGraphSource> _source = null!;
    private Action? _accept;
    private Action? _delete;

    [MenuItem("Tools/Lumera/Stat Graph")]
    private static void Open() => GetWindow<StatGraphWindow>().Show();

    private void CreateGUI()
    {
        titleContent = new GUIContent("Stat Graph");
        minSize = new Vector2(680, 420);
        rootVisualElement.Clear();
        AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LAYOUT).CloneTree(rootVisualElement);
        _root = rootVisualElement.Q("stat-graph");
        _shade = _root.Q("shade");
        _form = _root.Q<ScrollView>("form");
        _search = _root.Q<ToolbarSearchField>("search");
        _canvas = new StatGraphCanvas(this);
        _root.Q("viewport").Add(_canvas);
        _search.RegisterValueChangedCallback(_ => PopulateList());
        _root.Q<Button>("overview").clicked += () => Browse(null);
        _root.Q<Button>("horizontal").clicked += () => SetDirection(false);
        _root.Q<Button>("vertical").clicked += () => SetDirection(true);
        _root.Q<Button>("incoming").clicked += () => Trace(EScope.Incoming);
        _root.Q<Button>("outgoing").clicked += () => Trace(EScope.Outgoing);
        _root.Q<Button>("list").clicked += () =>
        {
            VisualElement sidebar = _root.Q("sidebar");
            Show(sidebar, sidebar.resolvedStyle.display == DisplayStyle.None);
        };
        _root.Q<Button>("zoom-in").clicked += () => _canvas.Zoom(1.2f);
        _root.Q<Button>("zoom-out").clicked += () => _canvas.Zoom(1 / 1.2f);
        _root.Q<Button>("zoom").clicked += _canvas.ActualSize;
        _root.Q<Button>("fit").clicked += _canvas.Fit;
        _root.Q<Button>("arrange").clicked += _canvas.Arrange;
        _root.Q<Button>("order").clicked += ShowOrder;
        _root.Q<Button>("reload").clicked += () => Confirm("Reload Definitions", "Discard temporary changes and reload the selected source?", () => TryLoad());
        _root.Q<Button>("reset").clicked += () => Confirm("Reset Simulation", "Remove temporary stats and links and restore the starting values?", () =>
        {
            _session.Reset();
            _selected = _session.FirstId;
            Refresh(true);
        });
        _root.Q<Toggle>("simulate").RegisterValueChangedCallback(evt =>
        {
            _session.SetMode(evt.newValue);
            Browse(_session.FocusId, _session.Scope);
        });
        _root.Q<Button>("apply").clicked += () => Apply(_accept);
        _root.Q<Button>("delete").clicked += () => Apply(_delete);
        _root.Q<Button>("cancel").clicked += CloseDialog;
        _shade.RegisterCallback<KeyDownEvent>(evt =>
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                CloseDialog();
                evt.StopPropagation();
            }
        }, TrickleDown.TrickleDown);
        var sources = new List<IStatGraphSource>();
        foreach (Type type in TypeCache.GetTypesDerivedFrom<IStatGraphSource>().OrderBy(static t => t.FullName, StringComparer.Ordinal))
        {
            if (type.IsAbstract || type.ContainsGenericParameters || type == typeof(SampleStatGraphSource))
            {
                continue;
            }

            try
            {
                sources.Add((IStatGraphSource)Activator.CreateInstance(type)!);
            }
            catch (Exception error)
            {
                Debug.LogError($"Could not create stat source {type.FullName}. {error.GetBaseException().Message}");
            }
        }

        sources.Add(new SampleStatGraphSource());
        _source = new PopupField<IStatGraphSource>(sources, 0, static item => item.Name, static item => item.Name)
        {
            name = "source",
            tooltip = "Select a source. Switching sources discards temporary changes."
        };
        _root.Q("sidebar").Insert(0, _source);
        _source.RegisterValueChangedCallback(evt =>
        {
            if (_session != null && _session.HasEdits &&
                !EditorUtility.DisplayDialog("Switch Source", "Discard temporary changes and load the new source?", "Switch", "Cancel"))
            {
                _source.SetValueWithoutNotify(evt.previousValue);
                return;
            }

            if (!TryLoad() && _session != null)
            {
                _source.SetValueWithoutNotify(evt.previousValue);
            }
        });
        TryLoad();
    }

    private bool TryLoad()
    {
        try
        {
            StatGraphData data = _source.value.Load();
            _session = new StatGraphSession(data) { IsVertical = _session?.IsVertical ?? false };
        }
        catch (Exception ex)
        {
            Status($"Could not load stat definitions. {ex.Message}");
            if (_session == null)
            {
                SetDataEnabled(false);
            }

            return false;
        }

        SetDataEnabled(true);
        _search.SetValueWithoutNotify("");
        _selected = _session.FirstId;
        _root.Q<Toggle>("simulate").SetValueWithoutNotify(false);
        Refresh(true);
        return true;
    }

    private void SetDataEnabled(bool enabled)
    {
        foreach (VisualElement child in _root.Q("sidebar").Children())
        {
            child.SetEnabled(enabled || child == _source);
        }

        _root.Q("viewport").SetEnabled(enabled);
        foreach (VisualElement child in _root.Q(className: "bar").Children())
        {
            child.SetEnabled(enabled || child.name is "reload" or "list");
        }
    }

    private void SetDirection(bool vertical)
    {
        if (_session.IsVertical == vertical)
        {
            return;
        }
        _session.IsVertical = vertical;
        Refresh(true);
    }

    private void Trace(EScope scope)
    {
        bool active = _session.FocusId == _selected && _session.Scope == scope;
        Browse(_selected, active ? EScope.Direct : scope);
    }

    private void Browse(string? id, EScope scope = EScope.Direct)
    {
        _session.SetFocus(id, scope);
        if (_session.FocusId != null)
        {
            _selected = _session.FocusId;
        }
        Refresh(true);
    }

    internal void Refresh(bool fit = false)
    {
        if (!_session.Positions.ContainsKey(_selected))
        {
            _selected = _session.FocusId ?? _session.Positions.Keys.First();
        }
        Show(_root.Q("reset"), _session.IsSimulating);
        _root.Q("horizontal").EnableInClassList("selected", !_session.IsVertical);
        _root.Q("vertical").EnableInClassList("selected", _session.IsVertical);
        _canvas.Rebuild(_session, fit);
        PopulateList();
        RestoreStatus();
    }

    private void Status(string message) => _root.Q<Label>("status").text = message;
    internal void ZoomChanged(float scale) => _root.Q<Button>("zoom").text = $"{scale * 100:0}%";

    private void RestoreStatus()
    {
        string scope = "Overview";
        if (_session.FocusId is string id)
        {
            string name = _session.Definition(id).Name;
            scope = _session.Scope switch
            {
                EScope.Incoming => $"{name} · Direct and indirect inputs",
                EScope.Outgoing => $"{name} · Direct and indirect outputs",
                _ => _session.Positions.Count == 1 ? $"{name} · No linked stats" : $"{name} · Direct links"
            };
        }
        Status(_session.IsSimulating
            ? $"{scope}  ·  Right-click to add a node  ·  Drag + to link  ·  Right-click a dashed link to delete it"
            : $"{scope}  ·  {_source.value.Name}  ·  Read-only");
    }

    private void PopulateList()
    {
        ScrollView list = _root.Q<ScrollView>("stats");
        _root.Q("overview").EnableInClassList("selected", _session.FocusId == null);
        list.Clear();
        Button? selected = null;
        string query = _search.value.Trim();
        IEnumerable<StatDef> defs = _session.Registry.OrderedKeys.Select(_session.Registry.GetDef)
            .Where(d => d.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || d.Id.Contains(query, StringComparison.OrdinalIgnoreCase));
        foreach (IGrouping<string, StatDef> group in defs.GroupBy(d => d.Category))
        {
            var heading = new Label(_session.CategoryName(group.Key));
            heading.AddToClassList("category");
            list.Add(heading);
            foreach (StatDef def in group)
            {
                var row = new Button(() => Browse(def.Id))
                {
                    name = $"browse-{def.Id}",
                    text = (_session.IsTemporary(def.Id) ? "Temp · " : "") + def.Name,
                    tooltip = $"{def.Id} · Show direct links",
                    enableRichText = false
                };
                row.AddToClassList("entry");
                if (_session.FocusId == def.Id)
                {
                    row.AddToClassList("selected");
                    selected = row;
                }
                list.Add(row);
            }
        }
        if (list.contentContainer.childCount == 0)
        {
            list.Add(new Label("No matching stats"));
        }
        SelectStat(_selected);
        if (selected != null)
        {
            list.schedule.Execute(() =>
            {
                if (selected.panel != null)
                {
                    list.ScrollTo(selected);
                }
            });
        }
    }

    internal void SelectStat(string id)
    {
        _selected = id;
        StatDef def = _session.Definition(id);
        _root.Q<Label>("details").text = $"{def.Name}\n{def.Id}\nBase {def.DefaultValue}   Range {def.MinValue} to {def.MaxValue?.ToString() ?? "∞"}";
        _canvas.Select(id);
        UpdateTraceButton("incoming", "Inputs", EScope.Incoming);
        UpdateTraceButton("outgoing", "Outputs", EScope.Outgoing);
    }

    private void UpdateTraceButton(string name, string title, EScope scope)
    {
        Button button = _root.Q<Button>(name);
        Dictionary<string, int> distances = _session.GetDistances(_selected, scope);
        int count = distances.Count - 1;
        bool active = _session.FocusId == _selected && _session.Scope == scope;
        button.text = $"{title} {count}";
        button.EnableInClassList("selected", active);
        button.SetEnabled(count > 0 || active);
        button.tooltip = active ? "Show direct links only" : string.Join("\n", distances
            .Where(pair => pair.Value > 0)
            .Select(pair => $"Depth {pair.Value} · {_session.Definition(pair.Key).Name}"));
    }

    internal void AddNode(string id, Vector2 point)
    {
        _session.PlaceNode(id, point);
        _selected = id;
        _search.SetValueWithoutNotify("");
        Refresh();
    }

    internal void NewStat(Vector2 point)
    {
        var nameField = new TextField("Name") { maxLength = 30 };
        var id = new TextField("ID") { maxLength = 64 };
        List<string> categories = _session.Registry.OrderedKeys.Select(key => _session.Registry.GetDef(key).Category).Distinct().ToList();
        var category = new PopupField<string>("Category", categories, 0, _session.CategoryName, _session.CategoryName);
        var initial = new IntegerField("Base Value");
        Dialog("Add Temporary Stat", "Add", () =>
        {
            string key = id.value.Trim();
            if (key.Length == 0 || key.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '.' && c != '-'))
            {
                throw new InvalidDataException("Enter an ID using only A–Z, a–z, digits, underscores, periods, or hyphens.");
            }
            _session.AddStat(new StatDef
            {
                Name = nameField.value.Trim(),
                Id = key,
                Category = category.value,
                DefaultValue = initial.value,
                MinValue = int.MinValue,
                MaxValue = null,
                Order = int.MaxValue
            }, point);
            _selected = key;
            _search.SetValueWithoutNotify("");
            Refresh();
        });
        _form.Add(nameField);
        _form.Add(id);
        _form.Add(category);
        _form.Add(initial);
        nameField.Focus();
    }

    internal void DeleteStat(string id) => Confirm("Delete Temporary Stat", $"Delete {_session.Definition(id).Name} and its temporary links?", () =>
    {
        bool center = _session.FocusId == id;
        _session.DeleteStat(id);
        Refresh(center);
    });

    internal void EditLink(string source, string target, int index = -1)
    {
        bool editing = index >= 0;
        StatScalingRule rule = editing ? _session.Registry.Scalings[index] : default;
        string caption = $"{_session.Definition(source).Name} → {_session.Definition(target).Name}";
        if (!_session.IsSimulating || editing && index < _session.OriginalRuleCount)
        {
            Dialog(caption, "Close", null);
            _form.Add(new Label($"Source rule · Read-only\n{StatGraphCanvas.RuleText(rule)}"));
            return;
        }

        var per = new IntegerField("Per") { value = editing ? rule.Per : 1 };
        var amount = new IntegerField("Amount") { value = editing ? rule.Amount : 1 };
        EStatOperation[] operations = Enum.GetValues<EStatOperation>();
        var op = new PopupField<string>("Operation", operations.Select(StatText.GetOperationName).ToList(),
            editing ? Array.IndexOf(operations, rule.Op) : 0);
        Dialog(caption, editing ? "Apply" : "Link", () =>
        {
            _session.ChangeLink(index, new Link
            {
                Source = source,
                Target = target,
                Per = per.value,
                Amount = amount.value,
                Op = operations[op.index]
            });
            _selected = target;
            Refresh();
        }, editing ? () => DeleteLink(index) : null);
        _form.Add(per);
        _form.Add(amount);
        _form.Add(op);
        var help = new Label();
        _form.Add(help);
        op.RegisterValueChangedCallback(_ => RefreshHelp());
        RefreshHelp();

        void RefreshHelp()
        {
            help.text = operations[op.index] switch
            {
                EStatOperation.Percent => "Add the percentages together. An amount of 20 adds 20% per step.",
                EStatOperation.Multiply => "An amount of 20 gives a factor of 1.2 for one step. Multiply the factors from separate links.",
                EStatOperation.Diminishing => "Use a positive amount. An amount of 20 adds 0.2 to the coefficient k per step.",
                EStatOperation.Override => "Replace the result with the scaled amount before applying bounds.",
                EStatOperation.Min => "Use the highest minimum.",
                EStatOperation.Max => "Use the lowest maximum.",
                _ => "Add the amount for each full step of the source stat."
            };
        }

        amount.Focus();
    }

    internal void DeleteLink(int index)
    {
        _session.ChangeLink(index, null);
        Refresh();
    }

    private void ShowOrder()
    {
        Dialog("Evaluation Order", "Close", null);
        int order = 1;
        foreach (int index in _session.Registry.EvalOrder)
        {
            StatDef def = _session.Registry.GetDef(_session.Registry.GetKeyAt(index));
            _form.Add(new Label($"{order++}.  {def.Name}   ({def.Id})"));
        }
    }

    private void Confirm(string title, string message, Action action)
    {
        Dialog(title, "OK", action);
        _form.Add(new Label(message));
    }

    private static void Show(VisualElement element, bool visible) =>
        element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

    private void Dialog(string title, string button, Action? accept, Action? delete = null)
    {
        _accept = accept;
        _delete = delete;
        _form.Clear();
        _root.Q<Label>("caption").text = title;
        _root.Q<Button>("apply").text = button;
        Show(_root.Q("cancel"), accept != null);
        Show(_root.Q("delete"), delete != null);
        Show(_root.Q("error"), false);
        Show(_shade, true);
        _root.Q<Button>("apply").Focus();
    }

    private void Apply(Action? action)
    {
        try
        {
            action?.Invoke();
            CloseDialog();
        }
        catch (Exception ex)
        {
            Label error = _root.Q<Label>("error");
            error.text = ex.Message;
            Show(error, true);
        }
    }

    private void CloseDialog()
    {
        Show(_shade, false);
        _form.Clear();
        _accept = null;
        _delete = null;
        _canvas.Focus();
    }
}
