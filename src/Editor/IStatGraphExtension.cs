#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumera.Stats.Editor;

/// <summary>
/// Implement alongside IStatGraphSource to customize the Unity window for that source.
/// Stat callbacks receive source definitions in display units, never temporary simulation stats.
/// </summary>
/// <remarks>
/// Return fresh, unattached elements or null. Release external subscriptions on DetachFromPanelEvent.
/// Keep state tied to the last successful load. A failed reload leaves the current graph in place.
/// </remarks>
public interface IStatGraphExtension
{
    /// <summary>
    /// Returns the tint for a stat, its wires and formula terms, or null for the default palette.
    /// The window caches the result until the next successful load.
    /// </summary>
    Color? GetNodeColor(StatDef<double> stat);

    /// <summary>
    /// Creates a compact badge or icon each time the node is built. The slot clips at 48 by 32.
    /// </summary>
    VisualElement? CreateNodeHeader(StatDef<double> stat);

    /// <summary>
    /// Creates a toolbar below the built-in controls after a successful load.
    /// Invoke requestReload from a control to open the standard reload confirmation.
    /// </summary>
    VisualElement? CreateToolbar(Action requestReload);

    /// <summary>
    /// Creates the right-hand panel when the selection changes or the source reloads.
    /// </summary>
    VisualElement? CreateInspector(StatDef<double> stat);

    /// <summary>
    /// Appends actions for the node under the pointer in both View and Simulation.
    /// </summary>
    void BuildContextMenu(StatDef<double> stat, DropdownMenu menu);
}
