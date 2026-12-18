using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-193: <see cref="SelectFromListWindow"/> at scale. Opening it with 2,000 rows took 21 s in Revit 2026: every row
/// was built up front, and each row's Locate button parsed its own copy of WPF-UI's controls dictionary. These pin the
/// structure that fixes it; the timings are measured in Revit (TASK-193 AC#1).
/// </summary>
public sealed class SelectFromListWindowTests
{
    private const int Many = 2_000;

    private static SelectionListModel Sheets(int n = Many) => new(Enumerable.Range(0, n).Select(i =>
        new SelectionListModel.Row(i, $"A{i:0000} - Sheet {i}", $"Rev {i % 7}", isChecked: false, elementIdValue: 1000 + i)));

    private static SelectFromListWindow Open(SelectionListModel model, bool multiSelect = true)
    {
        var window = new SelectFromListWindow(model, "Test", prompt: null, buttonText: "OK", multiSelect, showFilter: true)
        {
            Width = 540,
            Height = 580,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
        };
        window.Show();
        Idle();
        return window;
    }

    [StaFact]
    public void TheNoFilterEntry_IsDistinctFromAGroupNamedAll()
    {
        // TASK-048: the drop-down reserved "All" at index 0, so a real group named "All" appeared twice.
        var model = new SelectionListModel(new[] { "All", "Doors" }.Select((g, i) =>
            new SelectionListModel.Row(i, $"Row {i}", subLabel: null, isChecked: false, elementIdValue: null, group: g)));
        var w = new SelectFromListWindow(model, "Test", prompt: null, buttonText: "OK", multiSelect: true, showFilter: true,
            groupSelectorTitle: "Group:")
        { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual };
        w.Show();
        Idle();
        try
        {
            var combo = Descendants<ComboBox>(w).Single();
            Assert.Equal(["(All groups)", "All", "Doors"], combo.Items.Cast<object>().Select(i => i.ToString()));
            Assert.Equal(0, combo.SelectedIndex);
        }
        finally { w.Close(); }
    }

    private static void Idle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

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

    private static List<Wpf.Ui.Controls.Button> LocateButtons(Window w)
        => Descendants<Wpf.Ui.Controls.Button>(w).Where(b => (b.ToolTip as string)?.Contains("select element") == true).ToList();

    [StaFact]
    public void TwoThousandRows_RealiseOnlyTheRowsInView()
    {
        var w = Open(Sheets());
        try
        {
            var realised = LocateButtons(w).Count;
            Assert.InRange(realised, 1, 100);
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void TheRowsLocateButtons_ParseNoWpfUiDictionaryOfTheirOwn()
    {
        // Since TASK-375 the window holds the one dictionary; before that the rows shared one (TASK-193).
        var w = Open(Sheets(50));
        try
        {
            var buttons = LocateButtons(w).ToList();
            Assert.NotEmpty(buttons);
            Assert.All(buttons, b => Assert.Empty(b.Resources.MergedDictionaries));
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void TheFilter_WaitsForTheTypingToPause_ThenApplies()
    {
        var model = Sheets();
        var w = Open(model);
        try
        {
            var box = Descendants<TextBox>(w).First(t => !t.IsReadOnly);
            box.Text = "A15";
            // Debounced: TextChanged has run, and only started the timer. Asserted before any pump, as a pump that lays out
            // 2,000 rows can outlast FilterDelay on a slow runner and let the timer fire first (TASK-385).
            Assert.Equal(Many, model.VisibleRows().Count);

            var deadline = DateTime.UtcNow.AddSeconds(2);
            while (model.VisibleRows().Count == Many && DateTime.UtcNow < deadline)
                Idle();
            Assert.True(model.VisibleRows().Count < Many, "the filter never applied");
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void CheckAll_RightAfterTyping_ActsOnTheFilterJustTyped()
    {
        // A bulk button pressed before the debounce fires must not check the rows the old filter showed.
        var model = Sheets(200);
        var w = Open(model);
        try
        {
            Descendants<TextBox>(w).First(t => !t.IsReadOnly).Text = "A015";
            var checkAll = Descendants<Wpf.Ui.Controls.Button>(w).First(b => b.ToolTip as string == "Check all");
            checkAll.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Idle();

            var expected = Sheets(200);
            expected.ApplyFilter("A015", regex: false);
            Assert.True(expected.VisibleRows().Count is > 0 and < 200);
            Assert.Equal(expected.VisibleRows().Select(r => r.Label), model.CheckedRows().Select(r => r.Label));
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void TickedRows_FilteredOut_LeaveTheListWithoutAnError()
    {
        // TASK-392: WPF-UI's check box holds an animation on its tick's Tag. A ticked row the list removed (the filter
        // gives it a new ItemsSource; in Revit, scrolling a row out of view did the same) left the window, and with it the
        // window's WPF-UI style: the box dropped its template, the animation read Tag's default (null) and threw, on
        // Revit's dispatcher, which ended Revit.
        var model = new SelectionListModel(Enumerable.Range(0, 300).Select(i =>
            new SelectionListModel.Row(i, $"Category {i}", subLabel: null, isChecked: true, elementIdValue: null)));
        var w = Open(model);
        try
        {
            var first = Descendants<CheckBox>(w).First();
            Descendants<TextBox>(w).First(t => !t.IsReadOnly).Text = "Category 29";
            var deadline = DateTime.UtcNow.AddSeconds(10); // bounds a hang only (testing.md)
            while (Window.GetWindow(first) is not null && DateTime.UtcNow < deadline)
                Idle();
            Assert.Null(Window.GetWindow(first));
            Assert.True(first.IsChecked);
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void CheckingARowsModel_ChecksItsRealisedCheckBox()
    {
        var model = Sheets(20);
        var w = Open(model);
        try
        {
            model.Rows[3].Checked = true;
            Idle();
            var box = Descendants<CheckBox>(w).Single(c => c.DataContext == model.Rows[3]);
            Assert.True(box.IsChecked);
        }
        finally { w.Close(); }
    }
}
