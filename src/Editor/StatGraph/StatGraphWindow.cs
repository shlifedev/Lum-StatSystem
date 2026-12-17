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
    private Button _language = null!;
    private StatGraphFlagIcon _flag = null!;
    private string? _loadError;
    private bool _loadErrorRegistryInvalid;
    private Action? _accept;
    private Action? _delete;

    [MenuItem("Tools/Lumera/Stat Graph")]
    private static void Open() => GetWindow<StatGraphWindow>().Show();

    private void CreateGUI()
    {
        minSize = new Vector2(680, 420);
        rootVisualElement.Clear();
        AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LAYOUT).CloneTree(rootVisualElement);
        _root = rootVisualElement.Q("stat-graph");
        _shade = _root.Q("shade");
        _form = _root.Q<ScrollView>("form");
        _search = _root.Q<ToolbarSearchField>("search");
        _language = _root.Q<Button>("language");
        _flag = new StatGraphFlagIcon();
        _language.Add(_flag);
        _language.clicked += OpenLanguageMenu;
        _canvas = new StatGraphCanvas(this);
        _root.Q("viewport").Add(_canvas);
        _search.RegisterValueChangedCallback(_ => PopulateList());
        _root.Q<Button>("overview").clicked += () => Browse(null);
        _root.Q<Button>("original").clicked += () => SetMode(false);
        _root.Q<Button>("sandbox").clicked += () => SetMode(true);
        _root.Q<Button>("direction").clicked += () =>
        {
            _session.IsVertical = !_session.IsVertical;
            Refresh(true);
        };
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
        _root.Q<Button>("reload").clicked += () =>
        {
            StatGraphText text = StatGraphText.Current;
            Confirm(text.ReloadTitle, text.ReloadMessage, () => TryLoad());
        };
        _root.Q<Button>("reset").clicked += () =>
        {
            StatGraphText text = StatGraphText.Current;
            Confirm(text.ResetTitle, text.ResetMessage, () =>
            {
                _session.Reset();
                _selected = _session.FirstId;
                Refresh(true);
            });
        };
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
            name = "source"
        };
        _root.Q("sidebar").Insert(0, _source);
        _source.RegisterValueChangedCallback(evt =>
        {
            StatGraphText text = StatGraphText.Current;
            if (_session != null && _session.HasEdits &&
                !EditorUtility.DisplayDialog(text.SwitchSourceTitle, text.SwitchSourceMessage, text.SwitchSourceConfirm, text.CancelButton))
            {
                _source.SetValueWithoutNotify(evt.previousValue);
                return;
            }

            if (!TryLoad() && _session != null)
            {
                _source.SetValueWithoutNotify(evt.previousValue);
            }
        });
        ApplyLocalization();
        TryLoad();
    }

    private void OpenLanguageMenu()
    {
        EStatGraphLanguage current = StatGraphPreferences.instance.Language;
        var menu = new GenericMenu();
        foreach ((EStatGraphLanguage language, string autonym) in StatGraphText.GetLanguages())
        {
            EStatGraphLanguage choice = language;
            menu.AddItem(new GUIContent(autonym), choice == current, () => SetLanguage(choice));
        }
        menu.DropDown(_language.worldBound);
    }

    private void SetLanguage(EStatGraphLanguage language)
    {
        if (StatGraphPreferences.instance.Language == language)
        {
            return;
        }

        StatGraphPreferences.instance.Language = language;
        ApplyLocalization();
        if (_session != null)
        {
            Refresh(false);
        }
        else if (_loadError != null)
        {
            StatGraphText text = StatGraphText.Current;
            string detail = _loadErrorRegistryInvalid ? text.ErrorRegistryRequired : _loadError;
            Status(string.Format(text.LoadErrorFormat, detail));
        }
    }

    private void ApplyLocalization()
    {
        EStatGraphLanguage language = StatGraphPreferences.instance.Language;
        StatGraphText text = StatGraphText.Current;
        titleContent = new GUIContent(text.WindowTitle);
        _flag.SetLanguage(language);
        _language.tooltip = text.LanguageTooltip;

        SetButton("list", text.StatsButton, text.StatsTooltip);
        SetButton("original", text.OriginalButton, text.OriginalTooltip);
        SetButton("sandbox", text.SandboxButton, text.SandboxTooltip);
        _root.Q<Button>("reset").text = text.ResetButton;
        SetButton("order", text.OrderButton, text.OrderTooltip);
        _root.Q<Button>("arrange").text = text.ArrangeButton;
        _root.Q<Button>("zoom-out").tooltip = text.ZoomOutTooltip;
        _root.Q<Button>("zoom").tooltip = text.ZoomResetTooltip;
        _root.Q<Button>("zoom-in").tooltip = text.ZoomInTooltip;
        SetButton("fit", text.FitButton, text.FitTooltip);
        SetButton("reload", text.ReloadButton, text.ReloadTooltip);

        _root.Q<Label>("notice-title").text = text.NoticeTitle;
        _root.Q<Label>("notice-body").text = text.NoticeBody;

        _source.tooltip = text.SourceTooltip;
        SetButton("overview", text.Overview, text.OverviewTooltip);

        _root.Q<Button>("delete").text = text.DeleteButton;
        _root.Q<Button>("cancel").text = text.CancelButton;

        if (_session == null)
        {
            SetButton("direction", text.HorizontalButton, text.SwitchToVerticalTooltip);
        }
    }

    private void SetButton(string name, string label, string tooltip)
    {
        Button button = _root.Q<Button>(name);
        button.text = label;
        button.tooltip = tooltip;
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
            StatGraphText text = StatGraphText.Current;
            _loadError = ex.Message;
            _loadErrorRegistryInvalid = ex.Message == text.ErrorRegistryRequired;
            Status(string.Format(text.LoadErrorFormat, ex.Message));
            if (_session == null)
            {
                SetDataEnabled(false);
            }

            return false;
        }

        _loadError = null;
        _loadErrorRegistryInvalid = false;
        SetDataEnabled(true);
        _search.SetValueWithoutNotify("");
        _selected = _session.FirstId;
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
            child.SetEnabled(enabled || child.name is "reload" or "list" or "language");
        }
    }

    private void SetMode(bool sandbox)
    {
        if (_session.IsSimulating == sandbox)
        {
            return;
        }

        _session.SetMode(sandbox);
        Browse(_session.FocusId, _session.Scope);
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
        Show(_root.Q("sandbox-notice"), _session.IsSimulating);
        _root.Q("original").EnableInClassList("selected", !_session.IsSimulating);
        _root.Q("sandbox").EnableInClassList("selected", _session.IsSimulating);
        StatGraphText text = StatGraphText.Current;
        Button direction = _root.Q<Button>("direction");
        direction.text = _session.IsVertical ? text.VerticalButton : text.HorizontalButton;
        direction.tooltip = _session.IsVertical ? text.SwitchToHorizontalTooltip : text.SwitchToVerticalTooltip;
        _canvas.Rebuild(_session, fit);
        PopulateList();
        RestoreStatus();
    }

    private void Status(string message) => _root.Q<Label>("status").text = message;
    internal void ZoomChanged(float scale) => _root.Q<Button>("zoom").text = $"{scale * 100:0}%";

    private void RestoreStatus()
    {
        StatGraphText text = StatGraphText.Current;
        string scope = text.Overview;
        if (_session.FocusId is string id)
        {
            string name = _session.Definition(id).Name;
            scope = _session.Scope switch
            {
                EScope.Incoming => string.Format(text.ScopeIncomingFormat, name),
                EScope.Outgoing => string.Format(text.ScopeOutgoingFormat, name),
                _ => _session.Positions.Count == 1
                    ? string.Format(text.ScopeNoLinksFormat, name)
                    : string.Format(text.ScopeDirectLinksFormat, name)
            };
        }
        Status(_session.IsSimulating
            ? string.Format(text.StatusSandboxFormat, scope)
            : string.Format(text.StatusReadOnlyFormat, scope, _source.value.Name));
    }

    private void PopulateList()
    {
        StatGraphText text = StatGraphText.Current;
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
                    text = (_session.IsTemporary(def.Id) ? text.TempPrefix : "") + def.Name,
                    tooltip = string.Format(text.ShowDirectLinksTooltipFormat, def.Id),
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
            list.Add(new Label(text.NoMatchingStats));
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
        StatGraphText text = StatGraphText.Current;
        _selected = id;
        StatDef def = _session.Definition(id);
        _root.Q<Label>("details").text = string.Format(text.DetailsFormat,
            def.Name, def.Id, def.DefaultValue, def.MinValue, def.MaxValue?.ToString() ?? "∞");
        _canvas.Select(id);
        UpdateTraceButton("incoming", text.InputsButton, EScope.Incoming);
        UpdateTraceButton("outgoing", text.OutputsButton, EScope.Outgoing);
    }

    private void UpdateTraceButton(string name, string title, EScope scope)
    {
        StatGraphText text = StatGraphText.Current;
        Button button = _root.Q<Button>(name);
        Dictionary<string, int> distances = _session.GetDistances(_selected, scope);
        int count = distances.Count - 1;
        bool active = _session.FocusId == _selected && _session.Scope == scope;
        button.text = $"{title} {count}";
        button.EnableInClassList("selected", active);
        button.SetEnabled(count > 0 || active);
        button.tooltip = active ? text.ShowDirectLinksOnlyTooltip : string.Join("\n", distances
            .Where(pair => pair.Value > 0)
            .Select(pair => string.Format(text.DepthTooltipFormat, pair.Value, _session.Definition(pair.Key).Name)));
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
        StatGraphText text = StatGraphText.Current;
        var nameField = new TextField(text.FieldName) { maxLength = 30 };
        var id = new TextField(text.FieldId) { maxLength = 64 };
        List<string> categories = _session.Registry.OrderedKeys.Select(key => _session.Registry.GetDef(key).Category).Distinct().ToList();
        var category = new PopupField<string>(text.FieldCategory, categories, 0, _session.CategoryName, _session.CategoryName);
        var initial = new IntegerField(text.FieldBaseValue);
        Dialog(text.AddTempStatTitle, text.AddButton, () =>
        {
            StatGraphText active = StatGraphText.Current;
            string displayName = nameField.value.Trim();
            if (displayName.Length == 0)
            {
                throw new InvalidDataException(active.ErrorEmptyName);
            }
            string key = id.value.Trim();
            if (key.Length == 0 || key.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '.' && c != '-'))
            {
                throw new InvalidDataException(active.ErrorInvalidId);
            }
            if (_session.Registry.TryGetKey(key, out _))
            {
                throw new InvalidDataException(string.Format(active.ErrorDuplicateIdFormat, key));
            }
            _session.AddStat(new StatDef
            {
                Name = displayName,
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

    internal void DeleteStat(string id)
    {
        StatGraphText text = StatGraphText.Current;
        Confirm(text.DeleteTempStatTitle, string.Format(text.DeleteTempStatMessageFormat, _session.Definition(id).Name), () =>
        {
            bool center = _session.FocusId == id;
            _session.DeleteStat(id);
            Refresh(center);
        });
    }

    internal void EditLink(string source, string target, int index = -1)
    {
        StatGraphText text = StatGraphText.Current;
        bool editing = index >= 0;
        StatScalingRule rule = editing ? _session.GetSandboxRule(index) : default;
        StatScalingRule? original = editing ? _session.GetOriginalRule(index) : null;
        string caption = $"{_session.Definition(source).Name} → {_session.Definition(target).Name}";
        var per = new IntegerField(text.FieldPer) { value = editing ? rule.Per : 1 };
        var amount = new IntegerField(text.FieldAmount) { value = editing ? rule.Amount : 1 };
        EStatOperation[] operations = Enum.GetValues<EStatOperation>();
        var op = new PopupField<string>(text.FieldOperation, operations.Select(text.OperationName).ToList(),
            editing ? Array.IndexOf(operations, rule.Op) : 0);
        Link ReadLink() => new()
        {
            Source = source,
            Target = target,
            Per = per.value,
            Amount = amount.value,
            Op = operations[op.index]
        };

        Dialog(caption, editing ? text.ApplyInSandboxButton : text.LinkInSandboxButton, () =>
        {
            _session.ChangeLink(index, ReadLink());
            _selected = target;
            if (_session.IsSimulating)
            {
                Refresh();
            }
            else
            {
                SetMode(true);
            }
        }, editing && original == null ? () => DeleteLink(index) : null);
        if (original is StatScalingRule sourceRule)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            var label = new Label(text.OriginalRuleLabel);
            label.AddToClassList("rule-label");
            row.Add(label);
            var summary = new Label(StatGraphCanvas.RuleText(sourceRule));
            summary.AddToClassList("spacer");
            row.Add(summary);
            row.Add(new Button(() =>
            {
                per.value = sourceRule.Per;
                amount.value = sourceRule.Amount;
                op.index = Array.IndexOf(operations, sourceRule.Op);
            }) { text = text.UseOriginalButton, tooltip = text.UseOriginalTooltip });
            _form.Add(row);
        }
        _form.Add(per);
        _form.Add(amount);
        _form.Add(op);
        var help = new Label();
        _form.Add(help);
        var example = new StatLinkExample(_session.Preview, ReadLink());
        _form.Add(example);
        per.RegisterValueChangedCallback(_ => RefreshExample());
        amount.RegisterValueChangedCallback(_ => RefreshExample());
        op.RegisterValueChangedCallback(_ => RefreshExample());
        RefreshExample();

        void RefreshExample()
        {
            Link link = ReadLink();
            help.text = text.OperationHelp(link.Op);
            Show(_root.Q("error"), false);
            _root.Q<Button>("apply").SetEnabled(example.TrySetRule(link));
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
        StatGraphText text = StatGraphText.Current;
        Dialog(text.EvaluationOrderTitle, text.CloseButton, null);
        int order = 1;
        foreach (int index in _session.Registry.EvalOrder)
        {
            StatDef def = _session.Registry.GetDef(_session.Registry.GetKeyAt(index));
            _form.Add(new Label($"{order++}.  {def.Name}   ({def.Id})"));
        }
    }

    private void Confirm(string title, string message, Action action)
    {
        Dialog(title, StatGraphText.Current.OkButton, action);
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
        Button apply = _root.Q<Button>("apply");
        apply.text = button;
        apply.SetEnabled(true);
        Show(_root.Q("cancel"), accept != null);
        Show(_root.Q("delete"), delete != null);
        Show(_root.Q("error"), false);
        Show(_shade, true);
        apply.Focus();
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
