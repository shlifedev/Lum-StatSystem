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
    private StatGraphAnalysis _analysis = null!;
    private bool _analyzing;
    private VisualElement _root = null!;
    private VisualElement _sidebar = null!;
    private VisualElement _analysisView = null!;
    private Label _status = null!;
    private StatGraphExtensionHost _extensions = null!;
    private VisualElement _shade = null!;
    private ScrollView _form = null!;
    private ToolbarSearchField _search = null!;
    private string _selected = "";
    private readonly HashSet<string> _collapsedCategories = new(StringComparer.Ordinal);
    private StatGroupMap? _groups;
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
        _sidebar = _root.Q("sidebar");
        _analysisView = _root.Q("analysis-view");
        _status = _root.Q<Label>("status");
        _extensions = new StatGraphExtensionHost(_root.Q("extension-toolbar"), _root.Q<ScrollView>("extension-inspector"));
        _shade = _root.Q("shade");
        _form = _shade.Q<ScrollView>("form");
        _search = _root.Q<ToolbarSearchField>("search");
        foreach (Button button in _root.Query<Button>(className: "icon-only").ToList())
        {
            button.generateVisualContent += StatGraphIcons.Draw;
        }
        _language = _root.Q<Button>("language");
        _flag = new StatGraphFlagIcon();
        _language.Add(_flag);
        _language.clicked += OpenLanguageMenu;
        _canvas = new StatGraphCanvas(this, _extensions);
        _root.Q("viewport").Add(_canvas);
        _analyzing = false;
        _analysis = new StatGraphAnalysis(_analysisView, EditLink, Status);
        _root.Q<Button>("nodes").clicked += () => SetAnalysis(false);
        _root.Q<Button>("analysis").clicked += () => SetAnalysis(true);
        // With no focused control Unity targets the panel itself, outside the cloned UXML.
        VisualElement panelRoot = _root.panel.visualTree;
        panelRoot.RegisterCallback<KeyDownEvent>(OnViewKey);
        _root.RegisterCallback<DetachFromPanelEvent>(_ => panelRoot.UnregisterCallback<KeyDownEvent>(OnViewKey));
        _root.RegisterCallback<GeometryChangedEvent>(evt =>
            _root.EnableInClassList("compact", evt.newRect.width < 850));
        _search.RegisterValueChangedCallback(_ => PopulateList());
        _root.Q<Button>("overview").clicked += () => Browse(null);
        _root.Q<Button>("groups").clicked += () =>
        {
            if (_groups != null && _groups.Expanded == null)
            {
                Browse(null);
            }
            else
            {
                ShowGroups(null);
            }
        };
        _root.Q<Button>("formula-ids").clicked += () =>
        {
            _session.ShouldUseStatIds = !_session.ShouldUseStatIds;
            Refresh();
        };
        _root.Q<Button>("original").clicked += () => SetMode(false);
        _root.Q<Button>("simulation").clicked += () => SetMode(true);
        _root.Q<Button>("direction").clicked += () =>
        {
            _session.IsVertical = !_session.IsVertical;
            Refresh(true);
        };
        _root.Q<Button>("incoming").clicked += () => Trace(EScope.Incoming);
        _root.Q<Button>("outgoing").clicked += () => Trace(EScope.Outgoing);
        _root.Q<Button>("list").clicked += () =>
        {
            bool visible = _sidebar.resolvedStyle.display == DisplayStyle.None;
            Show(_sidebar, visible);
            _root.Q("list").EnableInClassList("selected", visible);
        };
        _root.Q<Button>("zoom-in").clicked += () => _canvas.Zoom(1.2f);
        _root.Q<Button>("zoom-out").clicked += () => _canvas.Zoom(1 / 1.2f);
        _root.Q<Button>("zoom").clicked += _canvas.ActualSize;
        _root.Q<Button>("fit").clicked += _canvas.Fit;
        _root.Q<Button>("arrange").clicked += _canvas.Arrange;
        _root.Q<Button>("order").clicked += ShowOrder;
        _root.Q<Button>("reload").clicked += RequestReload;
        _root.Q<Button>("reset").clicked += () =>
        {
            StatGraphText text = StatGraphText.Current;
            Confirm(text.ResetTitle, text.ResetMessage, () =>
            {
                _session.Reset();
                _analysis.Reset();
                _selected = _session.FirstId;
                Refresh(true);
            });
        };
        _shade.Q<Button>("apply").clicked += () => Apply(_accept);
        _shade.Q<Button>("delete").clicked += () => Apply(_delete);
        _shade.Q<Button>("cancel").clicked += CloseDialog;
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
        _sidebar.Insert(0, _source);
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

        _root.Q<Button>("nodes").tooltip = $"{text.Nodes} (G)";
        _root.Q<Button>("analysis").tooltip = $"{text.Analysis} (G)";
        _root.Q<Button>("list").tooltip = text.StatsTooltip;
        SetButton(_root.Q<Button>("original"), text.ViewButton, text.OriginalTooltip);
        SetButton(_root.Q<Button>("simulation"), text.SimulationButton, text.SimulationTooltip);
        _root.Q<Button>("reset").tooltip = text.ResetTitle;
        _root.Q<Button>("order").tooltip = text.OrderTooltip;
        _root.Q<Button>("arrange").tooltip = text.ArrangeButton;
        _root.Q<Button>("formula-ids").tooltip = text.FormulaIdsTooltip;
        _root.Q<Button>("zoom-out").tooltip = text.ZoomOutTooltip;
        _root.Q<Button>("zoom").tooltip = text.ZoomResetTooltip;
        _root.Q<Button>("zoom-in").tooltip = text.ZoomInTooltip;
        _root.Q<Button>("fit").tooltip = $"{text.FitButton}\n{text.FitTooltip}";
        _root.Q<Button>("reload").tooltip = $"{text.ReloadButton}\n{text.ReloadTooltip}";

        _root.Q<Label>("notice-title").text = text.NoticeTitle;
        _root.Q<Label>("notice-body").text = text.NoticeBody;

        _source.tooltip = text.SourceTooltip;
        SetButton(_sidebar.Q<Button>("overview"), text.Overview, text.OverviewTooltip);
        SetButton(_sidebar.Q<Button>("groups"), text.Groups, text.GroupsHint);

        _shade.Q<Button>("delete").text = text.DeleteButton;
        _shade.Q<Button>("cancel").text = text.CancelButton;

        if (_session == null)
        {
            _root.Q<Button>("direction").tooltip = text.SwitchToVerticalTooltip;
        }
    }

    private static void SetButton(Button button, string label, string tooltip)
    {
        button.text = label;
        button.tooltip = tooltip;
    }

    private void RequestReload()
    {
        StatGraphText text = StatGraphText.Current;
        Confirm(text.ReloadTitle, text.ReloadMessage, () => TryLoad());
    }

    private bool TryLoad()
    {
        try
        {
            StatGraphData data = _source.value.Load();
            _session = new StatGraphSession(data)
            {
                IsVertical = _session?.IsVertical ?? false,
                ShouldUseStatIds = _session?.ShouldUseStatIds ?? false
            };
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

        _extensions.Bind(_source.value as IStatGraphExtension, RequestReload);
        _groups = null;
        _analysis.Reset();
        _loadError = null;
        _loadErrorRegistryInvalid = false;
        SetDataEnabled(true);
        _collapsedCategories.Clear();
        _search.SetValueWithoutNotify("");
        _selected = _session.FirstId;
        Refresh(true);
        return true;
    }

    private void SetDataEnabled(bool enabled)
    {
        foreach (VisualElement child in _sidebar.Children())
        {
            child.SetEnabled(enabled || child == _source);
        }

        _canvas.SetEnabled(enabled);
        foreach (VisualElement child in _root.Q(className: "bar").Children())
        {
            child.SetEnabled(enabled || child.name is "reload" or "list" or "language");
        }
    }

    private void OnViewKey(KeyDownEvent evt)
    {
        if (evt.keyCode != KeyCode.G || evt.actionKey || evt.altKey || evt.shiftKey || focusedWindow != this ||
            _session == null || _shade.resolvedStyle.display != DisplayStyle.None)
        {
            return;
        }
        if (evt.target is VisualElement target && (target is IntegerField || target.GetFirstAncestorOfType<IntegerField>() != null ||
            target is DoubleField || target.GetFirstAncestorOfType<DoubleField>() != null ||
            target == _search || _search.Contains(target) || _extensions.Contains(target)))
        {
            return;
        }
        SetAnalysis(!_analyzing);
        evt.StopPropagation();
    }

    private void SetAnalysis(bool active)
    {
        if (_analyzing == active)
        {
            return;
        }
        _analyzing = active;
        _root.EnableInClassList("analyzing", active);
        _root.Q("nodes").EnableInClassList("selected", !active);
        _root.Q("analysis").EnableInClassList("selected", active);
        Show(_root.Q("simulation-notice"), !active && _session.IsSimulating);
        if (active)
        {
            _analysis.Bind(_session, _selected);
        }
        else
        {
            Refresh();
        }
        _root.Q<Button>(active ? "analysis" : "nodes").Focus();
    }

    private void SetMode(bool simulation)
    {
        if (_session.IsSimulating == simulation)
        {
            return;
        }

        _session.SetMode(simulation);
        if (_groups != null)
        {
            Refresh(true);
            return;
        }
        Browse(_session.FocusId, _session.Scope);
    }

    private void Trace(EScope scope)
    {
        bool active = _session.IsTracing(_selected, scope);
        Browse(_selected, active ? EScope.Direct : scope);
    }

    private void ShowGroups(string? category)
    {
        _session.SetFocus(null);
        _groups = new StatGroupMap(category, ShowGroups, id => Browse(id));
        Refresh(true);
    }

    private void Browse(string? id, EScope scope = EScope.Default)
    {
        _groups = null;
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
        _root.EnableInClassList("simulating", _session.IsSimulating);
        Show(_root.Q("reset"), _session.IsSimulating);
        Show(_root.Q("simulation-notice"), !_analyzing && _session.IsSimulating);
        _root.Q("original").EnableInClassList("selected", !_session.IsSimulating);
        _root.Q("simulation").EnableInClassList("selected", _session.IsSimulating);
        StatGraphText text = StatGraphText.Current;
        Button direction = _root.Q<Button>("direction");
        direction.tooltip = _session.IsVertical ? text.SwitchToHorizontalTooltip : text.SwitchToVerticalTooltip;
        direction.EnableInClassList("vertical", _session.IsVertical);
        direction.MarkDirtyRepaint();
        _root.Q("arrange").SetEnabled(_groups == null);
        VisualElement ids = _root.Q("formula-ids");
        ids.SetEnabled(_groups == null);
        ids.EnableInClassList("selected", _session.ShouldUseStatIds);
        Show(_sidebar.Q("details"), _groups == null);
        Show(_sidebar.Q("relations"), _groups == null);
        _canvas.Rebuild(_session, fit, _groups);
        PopulateList();
        RestoreStatus();
        if (_analyzing)
        {
            _analysis.Bind(_session, _selected);
        }
    }

    internal void Status(string message) => _status.text = message;
    internal void ZoomChanged(float scale) => _root.Q<Button>("zoom").text = $"{scale * 100:0}%";

    private void RestoreStatus()
    {
        StatGraphText text = StatGraphText.Current;
        if (_groups != null)
        {
            Status($"{text.Groups} · {_groups.Count}   /   {text.StatsButton} · {_session.Registry.Count}     {text.GroupsHint}");
            return;
        }
        string scope = text.Overview;
        if (_session.FocusId is string id)
        {
            string name = _session.Definition(id).Name;
            scope = _session.Scope switch
            {
                EScope.Default when _session.HasExpandedInputs => string.Format(text.ScopeExpandedFormat, name),
                EScope.Incoming => string.Format(text.ScopeIncomingFormat, name),
                EScope.Outgoing => string.Format(text.ScopeOutgoingFormat, name),
                _ => _session.Positions.Count == 1
                    ? string.Format(text.ScopeNoLinksFormat, name)
                    : string.Format(text.ScopeDirectLinksFormat, name)
            };
        }
        Status(_session.IsSimulating
            ? string.Format(text.StatusSimulationFormat, scope)
            : string.Format(text.StatusReadOnlyFormat, scope, _source.value.Name));
    }

    private void PopulateList()
    {
        StatGraphText text = StatGraphText.Current;
        ScrollView list = _sidebar.Q<ScrollView>("stats");
        _sidebar.Q("overview").EnableInClassList("selected", _groups == null);
        _sidebar.Q("groups").EnableInClassList("selected", _groups != null);
        list.Clear();
        string query = _search.value.Trim();
        IEnumerable<StatDef<double>> defs = _session.Registry.OrderedKeys.Select(_session.Registry.GetDef)
            .Where(d => d.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || d.Id.Contains(query, StringComparison.OrdinalIgnoreCase));
        foreach (IGrouping<string, StatDef<double>> group in defs.GroupBy(d => d.Category))
        {
            string category = group.Key;
            string title = _session.CategoryName(category);
            bool folded = query.Length == 0 && _collapsedCategories.Contains(category);
            var heading = new VisualElement();
            heading.AddToClassList("row");
            heading.AddToClassList("category");
            heading.EnableInClassList("expanded", _groups?.Expanded == category);
            var fold = new Button(() =>
            {
                if (!_collapsedCategories.Remove(category))
                {
                    _collapsedCategories.Add(category);
                }
                PopulateList();
            })
            {
                name = $"fold-{category}",
                text = $"{(folded ? "▸" : "▾")}  {title}",
                tooltip = $"{title} · {text.FoldCategoryTooltip}",
                enableRichText = false
            };
            fold.AddToClassList("category-name");
            fold.SetEnabled(query.Length == 0);
            heading.Add(fold);
            var open = new Button(() => ShowGroups(_groups?.Expanded == category ? null : category))
            {
                name = "open-group",
                tooltip = $"{title} · {text.GroupsHint}"
            };
            open.AddToClassList("icon-only");
            open.generateVisualContent += StatGraphIcons.Draw;
            heading.Add(open);
            list.Add(heading);
            if (folded)
            {
                continue;
            }
            foreach (StatDef<double> def in group)
            {
                var row = new Button(() => Browse(def.Id))
                {
                    name = $"browse-{def.Id}",
                    text = (_session.IsTemporary(def.Id) ? text.TempPrefix : "") + def.Name,
                    tooltip = string.Format(_session.IsSimulating ? text.ScopeExpandedFormat : text.ShowDirectLinksTooltipFormat, def.Id),
                    enableRichText = false
                };
                row.AddToClassList("entry");
                if (_session.FocusId == def.Id)
                {
                    row.AddToClassList("selected");
                    row.RegisterCallbackOnce<GeometryChangedEvent>(_ => list.ScrollTo(row));
                }
                list.Add(row);
            }
        }
        if (list.contentContainer.childCount == 0)
        {
            list.Add(new Label(text.NoMatchingStats));
        }
        if (_groups == null)
        {
            SelectStat(_selected);
        }
        else
        {
            _extensions.Inspect(null);
        }
    }

    internal void SelectStat(string id)
    {
        StatGraphText text = StatGraphText.Current;
        _selected = id;
        StatDef<double> def = _session.Definition(id);
        _sidebar.Q<Label>("details").text = string.Format(text.DetailsFormat,
            def.Name, def.Id, def.DefaultValue, def.MinValue, def.MaxValue?.ToString() ?? "∞");
        _canvas.Select(id);
        _extensions.Inspect(_session.IsTemporary(id) ? null : def);
        UpdateTraceButton("incoming", text.InputsButton, EScope.Incoming);
        UpdateTraceButton("outgoing", text.OutputsButton, EScope.Outgoing);
    }

    private void UpdateTraceButton(string name, string title, EScope scope)
    {
        StatGraphText text = StatGraphText.Current;
        Button button = _sidebar.Q<Button>(name);
        Dictionary<string, int> distances = _session.GetDistances(_selected, scope);
        int count = distances.Count - 1;
        bool active = _session.IsTracing(_selected, scope);
        button.text = $"{title} {count}";
        button.EnableInClassList("selected", active);
        button.SetEnabled(count > 0 || active);
        button.tooltip = active ? text.ShowDirectLinksOnlyTooltip : string.Join("\n", distances
            .Where(pair => pair.Value > 0)
            .Select(pair => string.Format(text.DepthTooltipFormat, pair.Value, _session.Definition(pair.Key).Name)));
    }

    private void AddDialog(string title, Action add)
    {
        StatGraphText text = StatGraphText.Current;
        Dialog(title, _session.IsSimulating ? text.AddButton : text.AddInSimulationButton, add);
        if (!_session.IsSimulating)
        {
            var notice = new Label(text.SwitchForAddNotice);
            notice.AddToClassList("switch-notice");
            _form.Add(notice);
        }
    }

    internal void AddNode(string id, Vector2 point)
    {
        if (_session.IsSimulating)
        {
            Place();
            return;
        }

        AddDialog($"{StatGraphText.Current.MenuAddNode} — {_session.Definition(id).Name}", Place);

        void Place()
        {
            _session.PlaceNode(id, point);
            _selected = id;
            _search.SetValueWithoutNotify("");
            Refresh();
        }
    }

    internal void NewStat(Vector2 point)
    {
        StatGraphText text = StatGraphText.Current;
        var nameField = new TextField(text.FieldName) { maxLength = 30 };
        var id = new TextField(text.FieldId) { maxLength = 64 };
        List<string> categories = _session.Registry.OrderedKeys.Select(key => _session.Registry.GetDef(key).Category).Distinct().ToList();
        var category = new PopupField<string>(text.FieldCategory, categories, 0, _session.CategoryName, _session.CategoryName);
        var initial = new DoubleField(text.FieldBaseValue);
        AddDialog(text.AddTempStatTitle, () =>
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
            if (_session.Preview.Registry.TryGetKey(key, out _))
            {
                throw new InvalidDataException(string.Format(active.ErrorDuplicateIdFormat, key));
            }
            _session.AddStat(new StatDef<double>
            {
                Name = displayName,
                Id = key,
                Category = category.value,
                DefaultValue = initial.value,
                MinValue = _session.Registry.Minimum,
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
        GraphRule rule = editing ? _session.GetSimulationRule(index) : default;
        GraphRule? original = editing ? _session.GetOriginalRule(index) : null;
        string caption = $"{_session.Definition(source).Name} → {_session.Definition(target).Name}";
        var per = new DoubleField(text.FieldPer) { value = editing ? rule.Per : 1 };
        var amount = new DoubleField() { value = editing ? StatGraphSession.DisplayAmount(rule.Op, rule.Amount) : 1 };
        EStatOperation[] operations = Enum.GetValues<EStatOperation>();
        var op = new PopupField<string>(text.FieldOperation, operations.Select(text.OperationName).ToList(),
            editing ? Array.IndexOf(operations, rule.Op) : 0);
        Link ReadLink() => new()
        {
            Source = source,
            Target = target,
            Per = per.value,
            Amount = StatGraphSession.StoredAmount(operations[op.index], amount.value),
            Op = operations[op.index]
        };

        Dialog(caption, editing ? text.ApplyInSimulationButton : text.LinkInSimulationButton, () =>
        {
            _session.ChangeLink(index, ReadLink());
            if (!_analyzing)
            {
                _selected = target;
            }
            if (_session.IsSimulating)
            {
                Refresh();
            }
            else
            {
                SetMode(true);
            }
        }, editing && original == null ? () => DeleteLink(index) : null);
        if (original is GraphRule sourceRule)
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
                amount.value = StatGraphSession.DisplayAmount(sourceRule.Op, sourceRule.Amount);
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
            amount.label = text.AmountLabel(link.Op);
            help.text = text.OperationHelp(link.Op);
            Show(_shade.Q("error"), false);
            _shade.Q<Button>("apply").SetEnabled(example.TrySetRule(link));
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
            StatDef<double> def = _session.Registry.GetDef(_session.Registry.GetKeyAt(index));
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
        _shade.Q<Label>("caption").text = title;
        Button apply = _shade.Q<Button>("apply");
        apply.text = button;
        apply.SetEnabled(true);
        Show(_shade.Q("cancel"), accept != null);
        Show(_shade.Q("delete"), delete != null);
        Show(_shade.Q("error"), false);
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
            Label error = _shade.Q<Label>("error");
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
        (_analyzing ? _analysisView : _canvas).Focus();
    }
}
