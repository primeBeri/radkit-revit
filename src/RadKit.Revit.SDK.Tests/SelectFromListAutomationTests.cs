using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-382: what UI Automation (screen readers, the Revit smoke legs) sees of <see cref="SelectFromListWindow"/>'s rows.
/// WPF's default item peer named each row after its type (<c>SelectionListModel+Row</c>) and offered no selection, so a
/// screen reader read the type name and a smoke leg could not choose a row in a single-select list.
/// </summary>
public sealed class SelectFromListAutomationTests
{
    private static SelectionListModel Model() => new(new[] { "Areas", "Levels", "Rooms" }.Select((label, i) =>
        new SelectionListModel.Row(i, label, subLabel: i == 1 ? "3 levels" : null, isChecked: false)));

    private static SelectFromListWindow Open(SelectionListModel model, bool multiSelect)
    {
        var window = new SelectFromListWindow(model, "Test", prompt: null, buttonText: "OK", multiSelect, showFilter: true)
        {
            Width = 400,
            Height = 400,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        window.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        return window;
    }

    private static AutomationPeer ListPeer(Window w)
    {
        var list = Descendants<ItemsControl>(w).Single(c => c.GetType().Name == "RowList");
        return UIElementAutomationPeer.CreatePeerForElement(list);
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                yield return match;
            foreach (var deeper in Descendants<T>(child))
                yield return deeper;
        }
    }

    [StaFact]
    public void EachRow_IsAListItemNamedWithItsLabel_InBothModes()
    {
        foreach (var multiSelect in new[] { false, true })
        {
            var w = Open(Model(), multiSelect);
            try
            {
                var list = ListPeer(w);
                Assert.Equal(AutomationControlType.List, list.GetAutomationControlType());
                var rows = list.GetChildren();
                Assert.Equal(["Areas", "Levels", "Rooms"], rows.Select(r => r.GetName()));
                Assert.All(rows, r => Assert.Equal(AutomationControlType.ListItem, r.GetAutomationControlType()));
                Assert.Equal("3 levels", rows[1].GetHelpText());
            }
            finally { w.Close(); }
        }
    }

    [StaFact]
    public void InASingleSelectList_ARowCanBeChosenThroughAutomation_AsAClickChoosesIt()
    {
        var model = Model();
        var w = Open(model, multiSelect: false);
        try
        {
            var list = ListPeer(w);
            var rows = list.GetChildren();
            var levels = Assert.IsAssignableFrom<ISelectionItemProvider>(rows[1].GetPattern(PatternInterface.SelectionItem));
            var rooms = Assert.IsAssignableFrom<ISelectionItemProvider>(rows[2].GetPattern(PatternInterface.SelectionItem));

            levels.Select();
            Assert.True(levels.IsSelected);
            Assert.True(model.Rows[1].IsSelected);

            rooms.Select();
            Assert.False(model.Rows[1].IsSelected);
            Assert.True(model.Rows[2].IsSelected);

            var selection = Assert.IsAssignableFrom<ISelectionProvider>(list.GetPattern(PatternInterface.Selection));
            Assert.False(selection.CanSelectMultiple);
            Assert.Single(selection.GetSelection());

            // As a click: the chosen row can be replaced, never cleared, and there is only ever one.
            Assert.True(selection.IsSelectionRequired);
            Assert.Throws<InvalidOperationException>(rooms.RemoveFromSelection);
            Assert.Throws<InvalidOperationException>(levels.AddToSelection);
            rooms.AddToSelection();
            Assert.True(model.Rows[2].IsSelected);
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void InAMultiSelectList_ARowIsCheckedThroughItsCheckBox_NotSelected()
    {
        var w = Open(Model(), multiSelect: true);
        try
        {
            var row = ListPeer(w).GetChildren()[0];
            Assert.Null(row.GetPattern(PatternInterface.SelectionItem));
            Assert.Contains(row.GetChildren() ?? [], c => c.GetPattern(PatternInterface.Toggle) is not null);
        }
        finally { w.Close(); }
    }
}
