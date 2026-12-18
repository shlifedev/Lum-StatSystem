#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Owns extension UI for one window. Project callbacks must not interrupt a graph rebuild.
/// </summary>
internal sealed class StatGraphExtensionHost(VisualElement toolbar, ScrollView inspector)
{
    private readonly Dictionary<string, Color?> _colors = new(StringComparer.Ordinal);
    private IStatGraphExtension? _extension;
    private string? _inspectedId;

    internal void Bind(IStatGraphExtension? extension, Action requestReload)
    {
        toolbar.Clear();
        inspector.Clear();
        _inspectedId = null;
        _colors.Clear();
        _extension = extension;
        if (extension != null)
        {
            AddContent(toolbar, () => extension.CreateToolbar(requestReload));
        }
        toolbar.style.display = toolbar.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        inspector.style.display = DisplayStyle.None;
    }

    internal void Inspect(StatDef<double>? stat)
    {
        if (_extension == null || _inspectedId == stat?.Id)
        {
            return;
        }

        _inspectedId = stat?.Id;
        inspector.Clear();
        inspector.scrollOffset = Vector2.zero;
        if (stat != null)
        {
            AddContent(inspector, () => _extension.CreateInspector(stat));
        }
        inspector.style.display = inspector.childCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
    }

    internal bool Contains(VisualElement target) => toolbar.Contains(target) || inspector.Contains(target);

    internal Color? GetColor(StatDef<double> stat)
    {
        if (_extension == null)
        {
            return null;
        }
        if (!_colors.TryGetValue(stat.Id, out Color? color))
        {
            try
            {
                color = _extension.GetNodeColor(stat);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            _colors.Add(stat.Id, color);
        }
        return color;
    }

    internal void AddHeader(StatDef<double> stat, VisualElement head)
    {
        if (_extension == null)
        {
            return;
        }
        try
        {
            if (_extension.CreateNodeHeader(stat) is VisualElement content)
            {
                var slot = new VisualElement();
                slot.AddToClassList("extension-header");
                slot.Add(content);
                head.Add(slot);
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }

    private static void AddContent(VisualElement parent, Func<VisualElement?> create)
    {
        try
        {
            if (create() is VisualElement content)
            {
                parent.Add(content);
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }

    internal void AppendMenu(StatDef<double> stat, ContextualMenuPopulateEvent evt)
    {
        if (_extension == null)
        {
            return;
        }

        int count = evt.menu.MenuItems().Count;
        try
        {
            _extension.BuildContextMenu(stat, evt.menu);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
        if (evt.menu.MenuItems().Count > count)
        {
            evt.StopPropagation();
        }
    }
}
