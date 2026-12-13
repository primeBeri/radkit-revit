using System;
using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.Ribbon;

/// <summary>
/// The user-visible panel-ordering rule: panels are created strictly in
/// <c>(Tab, Order, Name)</c> sequence, because Revit has no post-creation panel reorder API
/// (RIBN-02). Extracted Revit-free from <c>RibbonBuilder.BuildAll</c> so the rule is pinned by
/// headless tests (<c>PanelOrderingTests</c>) — a regression here silently reshuffles every
/// user's ribbon (TASK-075, QC-21).
/// </summary>
internal static class PanelOrdering
{
    /// <summary>
    /// Sorts flattened panel entries by tab name, then panel order, then panel name — all with
    /// the default comparers <c>OrderBy</c> would use, and LINQ's stable sort (equal keys keep
    /// their source sequence order).
    /// </summary>
    public static List<T> Sort<T>(
        IEnumerable<T> items,
        Func<T, string> tabName,
        Func<T, int> panelOrder,
        Func<T, string> panelName)
        => items
            .OrderBy(tabName)
            .ThenBy(panelOrder)
            .ThenBy(panelName)
            .ToList();
}
