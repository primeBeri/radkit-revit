using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace RadKit.Revit.SDK.Ui;

/// <summary>
/// Options for <see cref="IRadKitUiService.SelectFromList{T}"/> — RAD·kit's equivalent of
/// PyRevit's <c>forms.SelectFromList</c>. Generic over the item type so the same dialog can
/// pick views, view templates, filters, or any plain object.
/// </summary>
/// <typeparam name="T">The type of item presented in the list.</typeparam>
public sealed class SelectFromListOptions<T>
{
    /// <summary>The items to present. Required.</summary>
    public required IReadOnlyList<T> Items { get; init; }

    /// <summary>Maps an item to the primary display label. Defaults to <see cref="object.ToString"/>.</summary>
    public Func<T, string> DisplaySelector { get; init; } = static x => x?.ToString() ?? string.Empty;

    /// <summary>
    /// Optional secondary, dimmed sub-label shown beside each row
    /// (e.g. a view's type or element id). Return <see langword="null"/> for no sub-label.
    /// </summary>
    public Func<T, string?>? SubLabelSelector { get; init; }

    /// <summary>
    /// Optional predicate deciding which items start checked.
    /// Defaults to none checked when not supplied.
    /// </summary>
    public Func<T, bool>? IsPreChecked { get; init; }

    /// <summary>Window title. Defaults to <c>"Select"</c>.</summary>
    public string Title { get; init; } = "Select";

    /// <summary>Optional prompt shown above the list.</summary>
    public string? Prompt { get; init; }

    /// <summary>Text of the confirm button (PyRevit's <c>button_name</c>). Defaults to <c>"Select"</c>.</summary>
    public string ButtonText { get; init; } = "Select";

    /// <summary>
    /// When <see langword="true"/> (default), shows checkboxes plus Check-All / Uncheck-All /
    /// Toggle-All and returns every checked item. When <see langword="false"/>, the user picks a
    /// single row and the result contains that one item.
    /// </summary>
    public bool MultiSelect { get; init; } = true;

    /// <summary>When <see langword="true"/> (default), shows the filter box with a fuzzy/regex toggle.</summary>
    public bool ShowFilter { get; init; } = true;

    /// <summary>
    /// Optional mapping from an item to the Revit element it represents. When supplied, each row
    /// that maps to an element shows a Locate button that cancels the dialog and selects/zooms that
    /// element in the active document. Return <see langword="null"/> for items with no element.
    /// </summary>
    public Func<T, ElementId?>? ElementIdSelector { get; init; }

    /// <summary>
    /// Optional mapping from an item to a group name (PyRevit's <c>group_selector</c>). When supplied,
    /// the dialog shows a group drop-down that filters the list to the chosen group. Items in the same
    /// group share a label; return the same string for items that belong together.
    /// </summary>
    public Func<T, string>? GroupSelector { get; init; }

    /// <summary>Optional caption shown beside the group drop-down (PyRevit's <c>group_selector_title</c>).</summary>
    public string? GroupSelectorTitle { get; init; }

    /// <summary>
    /// Optional group selected when the dialog opens (PyRevit's <c>default_group</c>). When
    /// <see langword="null"/> or not among the groups, the dialog starts on the "(All groups)" entry.
    /// Ignored unless <see cref="GroupSelector"/> is supplied.
    /// </summary>
    public string? DefaultGroup { get; init; }
}
