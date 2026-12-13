using System.Linq;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers <see cref="SelectionListModel"/> — the WPF-free view-model behind
/// <c>SelectFromListWindow</c> (check/uncheck/toggle-all and filter logic).
/// </summary>
public class SelectionListModelTests
{
    private static SelectionListModel Make(params string[] labels)
        => new(labels.Select(l => new SelectionListModel.Row(l, l, subLabel: null, isChecked: false)));

    [Fact]
    public void CheckAll_ChecksEveryVisibleRow()
    {
        var model = Make("Alpha", "Beta", "Gamma");
        model.SetVisibleChecked(_ => true);
        Assert.Equal(3, model.CheckedRows().Count);
    }

    [Fact]
    public void UncheckAll_ClearsEveryVisibleRow()
    {
        var model = Make("Alpha", "Beta");
        model.SetVisibleChecked(_ => true);
        model.SetVisibleChecked(_ => false);
        Assert.Empty(model.CheckedRows());
    }

    [Fact]
    public void ToggleAll_InvertsEveryVisibleRow()
    {
        var model = Make("Alpha", "Beta", "Gamma");
        model.Rows[1].Checked = true; // Beta starts checked

        model.SetVisibleChecked(r => !r.Checked);

        Assert.True(model.Rows[0].Checked);   // Alpha: false -> true
        Assert.False(model.Rows[1].Checked);  // Beta:  true  -> false
        Assert.True(model.Rows[2].Checked);   // Gamma: false -> true
    }

    [Fact]
    public void ApplyFilter_NarrowsVisibility()
    {
        var model = Make("Floor Plan", "Ceiling Plan", "Section");
        model.ApplyFilter("plan", regex: false);

        Assert.True(model.Rows[0].Visible);
        Assert.True(model.Rows[1].Visible);
        Assert.False(model.Rows[2].Visible);
    }

    [Fact]
    public void BulkCheck_OnlyAffectsVisibleRows()
    {
        var model = Make("Floor Plan", "Ceiling Plan", "Section");
        model.ApplyFilter("plan", regex: false); // hides "Section"

        model.SetVisibleChecked(_ => true);

        Assert.Equal(2, model.CheckedRows().Count);             // only the two visible plans
        Assert.DoesNotContain(model.CheckedRows(), r => r.Label == "Section");
    }

    [Fact]
    public void ApplyFilter_MatchesSubLabel()
    {
        var model = new SelectionListModel(new[]
        {
            new SelectionListModel.Row("View A", "View A", subLabel: "FloorPlan", isChecked: false),
            new SelectionListModel.Row("View B", "View B", subLabel: "Section",   isChecked: false),
        });

        model.ApplyFilter("floorplan", regex: false);

        Assert.True(model.Rows[0].Visible);
        Assert.False(model.Rows[1].Visible);
    }

    // ---- Grouping (TASK-15) -------------------------------------------------

    private static SelectionListModel MakeGrouped()
        => new(new[]
        {
            new SelectionListModel.Row("Alpha", "Alpha", subLabel: null, isChecked: false, elementIdValue: null, group: "Plans"),
            new SelectionListModel.Row("Beta",  "Beta",  subLabel: null, isChecked: false, elementIdValue: null, group: "Plans"),
            new SelectionListModel.Row("Gamma", "Gamma", subLabel: null, isChecked: false, elementIdValue: null, group: "Sections"),
            new SelectionListModel.Row("Delta", "Delta", subLabel: null, isChecked: false, elementIdValue: null, group: null),
        });

    [Fact]
    public void Groups_ReturnsDistinctGroupsInFirstSeenOrder()
    {
        var model = MakeGrouped();
        Assert.Equal(new[] { "Plans", "Sections" }, model.Groups());
    }

    [Fact]
    public void ApplyFilter_WithGroup_RestrictsToThatGroup()
    {
        var model = MakeGrouped();
        model.ApplyFilter(pattern: null, regex: false, group: "Plans");

        Assert.True(model.Rows[0].Visible);   // Alpha  (Plans)
        Assert.True(model.Rows[1].Visible);   // Beta   (Plans)
        Assert.False(model.Rows[2].Visible);  // Gamma  (Sections)
        Assert.False(model.Rows[3].Visible);  // Delta  (no group)
    }

    [Fact]
    public void ApplyFilter_NullGroup_ShowsEveryGroup()
    {
        var model = MakeGrouped();
        model.ApplyFilter(pattern: null, regex: false, group: null);

        Assert.All(model.Rows, r => Assert.True(r.Visible));
    }

    [Fact]
    public void ApplyFilter_TextAndGroup_ComposeWithAndSemantics()
    {
        var model = MakeGrouped();
        // "a" matches Alpha, Beta?, Gamma, Delta by fuzzy subsequence; constrain to the Plans group.
        model.ApplyFilter("alpha", regex: false, group: "Plans");

        Assert.True(model.Rows[0].Visible);   // Alpha: matches text AND in Plans
        Assert.False(model.Rows[1].Visible);  // Beta:  in Plans but text mismatch
        Assert.False(model.Rows[2].Visible);  // Gamma: text mismatch and wrong group
        Assert.False(model.Rows[3].Visible);  // Delta: no group
    }

    [Fact]
    public void ARowsCheckedAndSelectedState_NotifyTheView_SoARealisedRowFollowsTheModel()
    {
        // TASK-193: rows are virtualised, so a check-all or a range select changes the model and the realised rows
        // follow it through binding, instead of the window keeping a control per row.
        var row = Make("Alpha").Rows[0];
        var changed = new System.Collections.Generic.List<string?>();
        row.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        row.Checked = true;
        row.Checked = true; // no change, no event
        row.IsSelected = true;

        Assert.Equal(new[] { nameof(SelectionListModel.Row.Checked), nameof(SelectionListModel.Row.IsSelected) }, changed);
    }

    [Fact]
    public void VisibleRows_AreTheFilteredRows_InOrder()
    {
        var model = Make("Alpha", "Beta", "Alpine");
        model.ApplyFilter("Al", regex: false);
        Assert.Equal(new[] { "Alpha", "Alpine" }, model.VisibleRows().Select(r => r.Label));
    }
}
