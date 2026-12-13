using System;
using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// WPF-free view-model behind <see cref="SelectFromListWindow"/>. Holds the rows and the
/// check/filter operations so they can be unit-tested headless (the window is a thin shell
/// that renders this model and forwards user actions to it).
/// </summary>
internal sealed class SelectionListModel
{
    /// <summary>A single selectable row carrying an opaque item plus display state.</summary>
    internal sealed class Row
    {
        public Row(object item, string label, string? subLabel, bool isChecked,
            long? elementIdValue = null, string? group = null)
        {
            Item = item;
            Label = label;
            SubLabel = subLabel;
            Checked = isChecked;
            ElementIdValue = elementIdValue;
            Group = group;
        }

        /// <summary>The opaque underlying item. Core never inspects this beyond casting it back.</summary>
        public object Item { get; }

        /// <summary>Primary display label.</summary>
        public string Label { get; }

        /// <summary>Optional dimmed sub-label.</summary>
        public string? SubLabel { get; }

        /// <summary>Whether the row is checked (multi-select) — mutable.</summary>
        public bool Checked { get; set; }

        /// <summary>Whether the row currently passes the filter — mutable.</summary>
        public bool Visible { get; set; } = true;

        /// <summary>Raw element id this row maps to (for the Locate button), or null.</summary>
        public long? ElementIdValue { get; }

        /// <summary>Optional group this row belongs to (for the group drop-down), or null.</summary>
        public string? Group { get; }
    }

    /// <summary>All rows, in supplied order.</summary>
    public IReadOnlyList<Row> Rows { get; }

    public SelectionListModel(IEnumerable<Row> rows) => Rows = rows.ToList();

    /// <summary>
    /// Sets each row's <see cref="Row.Visible"/> by matching its label (or sub-label) against
    /// <paramref name="pattern"/> using <see cref="FuzzyFilter"/>, then (when <paramref name="group"/>
    /// is non-null) intersecting with rows whose <see cref="Row.Group"/> equals it. A row is visible
    /// only when it passes both the text filter and the group filter.
    /// </summary>
    public void ApplyFilter(string? pattern, bool regex, string? group = null)
    {
        foreach (var row in Rows)
        {
            bool textMatch = FuzzyFilter.Matches(row.Label, pattern, regex)
                          || (row.SubLabel is not null && FuzzyFilter.Matches(row.SubLabel, pattern, regex));
            bool groupMatch = group is null || row.Group == group;
            row.Visible = textMatch && groupMatch;
        }
    }

    /// <summary>The distinct, non-null row groups in first-seen order (for the group drop-down).</summary>
    public IReadOnlyList<string> Groups()
    {
        var seen = new HashSet<string>();
        var ordered = new List<string>();
        foreach (var row in Rows)
        {
            if (row.Group is not null && seen.Add(row.Group))
                ordered.Add(row.Group);
        }
        return ordered;
    }

    /// <summary>
    /// Applies <paramref name="decide"/> to the <see cref="Row.Checked"/> state of every currently
    /// visible row (used by Check-All / Uncheck-All / Toggle-All, which act on the filtered set).
    /// </summary>
    public void SetVisibleChecked(Func<Row, bool> decide)
    {
        foreach (var row in Rows)
        {
            if (row.Visible)
                row.Checked = decide(row);
        }
    }

    /// <summary>Returns the checked rows in order.</summary>
    public IReadOnlyList<Row> CheckedRows() => Rows.Where(r => r.Checked).ToList();
}
