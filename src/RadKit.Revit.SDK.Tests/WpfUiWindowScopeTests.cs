using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.UI;
using RadKit.Revit.Core.Updates;
using RadKit.Revit.Core.Versioning;
using RadKit.Revit.SDK.Ui;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-375: every Core window takes WPF-UI's controls dictionary at window scope (the owner chose WPF-UI's look, with
/// compact list rows, on 2026-12-17). Its plain combo boxes, text boxes and check boxes take WPF-UI's templates; its
/// buttons no longer merge a dictionary each; the read-only views (a selection list's row labels, the Output pane, the
/// Log grid) keep their own look.
/// </summary>
public sealed class WpfUiWindowScopeTests
{
    // ---- Every Core window applies the dictionary ----

    [Fact]
    public void EveryCoreWindow_AppliesWpfUisControlsAtWindowScope()
    {
        var ui = Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.Core");
        var window = new Regex(@"\bclass\s+\w+\s*:\s*(System\.Windows\.)?Window\b");
        var windows = Directory.EnumerateFiles(ui, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Where(file => window.IsMatch(File.ReadAllText(file)))
            .ToList();
        Assert.True(windows.Count >= 9, $"found only {windows.Count} Core windows: the scan has gone wrong");

        var missing = windows.Where(file => !File.ReadAllText(file).Contains("WpfUiControls.Apply(this)", StringComparison.Ordinal))
            .Select(file => Path.GetFileName(file)).ToList();
        Assert.True(missing.Count == 0,
            "Every Core window calls WpfUiControls.Apply(this) before it adds a control, so its controls take WPF-UI's " +
            "look (TASK-375, .claude/rules/wpf.md). Missing in: " + string.Join(", ", missing));
    }

    public static TheoryData<string> Dialogs => new()
    {
        "Alert", "Confirm", "Ask", "Choose", "Progress", "SelectMany", "SelectOne", "AvailableModules", "Updates",
    };

    [StaTheory]
    [MemberData(nameof(Dialogs))]
    public void ADialog_MergesTheDictionaryOnce_AtWindowScope_AndNoButtonMergesItsOwn(string dialog)
    {
        var w = Open(dialog);
        try
        {
            Assert.Single(w.Resources.MergedDictionaries, d => d.Source?.OriginalString.EndsWith("Wpf.Ui.xaml", StringComparison.Ordinal) == true);
            var buttons = Visual<Wpf.Ui.Controls.Button>(w).ToList();
            Assert.NotEmpty(buttons);
            Assert.All(buttons, b => Assert.Empty(b.Resources.MergedDictionaries));
        }
        finally { w.Close(); }
    }

    [StaTheory]
    [InlineData("Ask")]
    [InlineData("SelectMany")]
    [InlineData("Log")]
    public void AnEditableTextBoxOrComboBox_TakesWpfUisTemplate_NotACodeBuiltOne(string dialog)
    {
        var w = Open(dialog);
        try
        {
            var inputs = Visual<Control>(w).Where(c => c is ComboBox || c is TextBox { IsReadOnly: false }).ToList();
            Assert.NotEmpty(inputs);
            Assert.All(inputs, c => Assert.Equal(DependencyProperty.UnsetValue, c.ReadLocalValue(Control.TemplateProperty)));
            Assert.All(inputs, c => Assert.True(SetsATemplate(c.Style), $"{c.GetType().Name}'s template is not WPF-UI's"));
        }
        finally { w.Close(); }
    }

    // ---- Compact rows ----

    [StaFact]
    public void ATickListsRows_AreCompact_WithA16PixelBox_AndPlainLabels()
    {
        var w = Show(List(multiSelect: true, elementIds: false)); // a Locate button makes a row 26 px, today as before
        try
        {
            var rows = Visual<Border>(w).Where(b => b.DataContext is SelectionListModel.Row && b.Padding.Top == 3).ToList();
            Assert.NotEmpty(rows);
            // Today's (Aero2) rows were 22 px; WPF-UI's check box alone makes them 38 (its MinHeight is 32).
            Assert.All(rows, r => Assert.True(r.ActualHeight <= 22, $"a row is {r.ActualHeight} px tall, over today's 22"));

            var box = Visual<CheckBox>(w).First(c => c.DataContext is SelectionListModel.Row);
            var bullet = Assert.IsAssignableFrom<FrameworkElement>(box.Template.FindName("ControlBorderIconPresenter", box));
            Assert.Equal(16, bullet.ActualWidth);

            // A row's label is a read-only TextBox (selectable text), not an input: WPF-UI's input style (MinHeight 24,
            // an accent underline) stays off it.
            var labels = Visual<TextBox>(w).Where(t => t.IsReadOnly).ToList();
            Assert.NotEmpty(labels);
            Assert.All(labels, l => Assert.Null(l.Template.FindName("AccentBorder", l)));
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void UpdateModulesCheckBoxes_AreCompact()
    {
        var w = Open("Updates");
        try
        {
            var boxes = Visual<CheckBox>(w).ToList();
            Assert.Equal(2, boxes.Count);
            Assert.All(boxes, b => Assert.Equal(16, Assert.IsAssignableFrom<FrameworkElement>(
                b.Template.FindName("ControlBorderIconPresenter", b)).ActualWidth));
            Assert.All(boxes, b => Assert.True(b.ActualHeight <= 18, $"a check box is {b.ActualHeight} px tall; WPF-UI's own is 32"));
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void ARowsBoxSitsSixPixelsFromItsLabel()
    {
        // WPF-UI's template gives a check box without content MinWidth 30, which would leave a 16 px box in a 30 px slot.
        var w = Open("SelectMany");
        try
        {
            var box = Visual<CheckBox>(w).First(c => c.DataContext is SelectionListModel.Row);
            var label = Visual<TextBox>(w).First(t => t.IsReadOnly && t.DataContext == box.DataContext);
            var boxRight = box.TranslatePoint(new Point(box.ActualWidth, 0), w).X;
            var labelLeft = label.TranslatePoint(new Point(0, 0), w).X;
            Assert.InRange(labelLeft - boxRight, 4, 8);
        }
        finally { w.Close(); }
    }

    // ---- Scrolling: content stays clear of the bar ----

    [StaTheory]
    [InlineData("SelectMany")]
    [InlineData("Choose")]
    public void AScrollingDialogsContent_EndsWhereItsScrollbarBegins(string dialog)
    {
        // WPF-UI's ScrollViewer lays its bar over the content, for its own bar that is transparent until hovered. These
        // two dialogs keep RAD·kit's opaque themed bar (DialogChrome.ThemeScrollBars), which would cover a row's Locate
        // button or a command link's right edge, and take the clicks meant for them.
        var w = Show(dialog == "Choose"
            ? new ChooseWindow("Test", "Which one?", Enumerable.Range(0, 40).Select(i => new UiChoice($"Choice {i}")).ToList()) { Width = 440 }
            : new SelectFromListWindow(new SelectionListModel(Enumerable.Range(0, 200).Select(i =>
                new SelectionListModel.Row(i, $"Sheet {i}", null, isChecked: false, elementIdValue: 100 + i))),
                "Test", null, "OK", multiSelect: true, showFilter: true)
            { Width = 540, Height = 580 });
        try
        {
            var bar = Visual<ScrollBar>(w).Single(b => b.Orientation == Orientation.Vertical && b.IsVisible);
            var barLeft = bar.TranslatePoint(new Point(0, 0), w).X;
            var content = dialog == "Choose"
                ? Visual<Wpf.Ui.Controls.Button>(w).Where(b => b.Content is StackPanel).ToList()
                : Visual<Wpf.Ui.Controls.Button>(w).Where(b => b.DataContext is SelectionListModel.Row).ToList();
            Assert.NotEmpty(content);
            Assert.All(content, c =>
            {
                var right = c.TranslatePoint(new Point(c.ActualWidth, 0), w).X;
                Assert.True(right <= barLeft + 0.5, $"content ends at {right:0.#}, under the scrollbar from {barLeft:0.#}");
            });
        }
        finally { w.Close(); }
    }

    [StaFact]
    public void TheLogLevelFilter_ShowsEachChoiceUncut_InWpfUisComboBox()
    {
        // WPF-UI's ComboBox keeps 51 px for its padding and arrow (the code-built one kept 18), so the box sized for the
        // old template cut "All (Verbose)" short (73 px for 78 in Revit 2026).
        var host = Open("Log");
        try
        {
            var level = Visual<ComboBox>(host).First();
            Assert.Equal(LogFilterModel.LevelChoices, level.Items.Cast<string>());
            foreach (var choice in LogFilterModel.LevelChoices)
            {
                level.SelectedItem = choice;
                Idle();
                var shown = Visual<TextBlock>(level).Single(tb => tb.Text == choice);
                var slot = Assert.IsAssignableFrom<FrameworkElement>(level.Template.FindName("PART_ContentPresenter", level));
                Assert.True(shown.ActualWidth <= slot.ActualWidth + 0.5,
                    $"\"{choice}\" is {shown.ActualWidth:0.#} px wide in a {slot.ActualWidth:0.#} px slot, so its end is cut off");
            }
        }
        finally { host.Close(); }
    }

    // ---- Read-only views keep their own look ----

    [StaFact]
    public void TheLogGrid_TakesNoWpfUiStyle_UnderTheWindowsDictionary()
    {
        var host = Open("Log");
        try
        {
            var grid = Visual<DataGrid>(host).Single();
            Assert.Equal(0, SetterCount(grid.Style));
            var presenter = Visual<DataGridColumnHeadersPresenter>(host).Single();
            Assert.Equal(0, SetterCount(presenter.Style));
        }
        finally { host.Close(); }
    }

    [StaFact]
    public void TheOutputPanesText_TakesNoWpfUiStyle_UnderTheWindowsDictionary()
    {
        var rich = OutputPane.MakeReadOnlyRichTextBox(wrapLines: true);
        var host = Show(Hosted(rich, 300, 200));
        try
        {
            Assert.Equal(0, SetterCount(rich.Style));
            Assert.Equal(0, rich.MinHeight); // WPF-UI's input style sets 34
        }
        finally { host.Close(); }
    }

    // ---- Helpers ----

    /// <summary>Setters in <paramref name="style"/> and every style it is based on: WPF-UI's implicit styles are empty
    /// wrappers <c>BasedOn</c> the real one.</summary>
    private static int SetterCount(Style? style)
    {
        var count = 0;
        for (var s = style; s is not null; s = s.BasedOn)
            count += s.Setters.Count;
        return count;
    }

    /// <summary>The control's implicit style, from WPF-UI's dictionary, is what supplies its template.</summary>
    private static bool SetsATemplate(Style? style)
    {
        for (var s = style; s is not null; s = s.BasedOn)
            if (s.Setters.OfType<Setter>().Any(x => x.Property == Control.TemplateProperty))
                return true;
        return false;
    }

    private static Window Open(string dialog)
    {
        Window w = dialog switch
        {
            "Alert" => new AlertWindow("Done.", "Test", "OK", cancelText: null),
            "Confirm" => new AlertWindow("Sure?", "Test", "Yes", "No"),
            "Ask" => new AskValueWindow("Test", "Name:", DialogChrome.TextBox("Sheet A101")),
            "Choose" => new ChooseWindow("Test", "Which one?", [new UiChoice("One"), new UiChoice("Two", "detail")]),
            "Progress" => new ProgressWindow("Working", cancellable: true, indeterminate: false),
            "SelectMany" => List(multiSelect: true),
            "SelectOne" => List(multiSelect: false),
            "AvailableModules" => new AvailableModulesWindow([Module("alpha"), Module("beta", notes: "Fixes.")], "Two modules."),
            "Log" => LogHost(),
            "Updates" => new UpdatesWindow(new UpdateSelection(new UpdatePlan([UpdateRowFor("alpha"), UpdateRowFor("beta")],
                [], ModulesCompared: true)), "Two updates.", _ => []),
            _ => throw new ArgumentOutOfRangeException(nameof(dialog)),
        };
        return Show(w);
    }

    [StaFact]
    public void TheUpdatesResults_ReplaceTickedRowsWithoutAnError()
    {
        // TASK-392: the results view clears the ticked check boxes out of the window. They lost the window's WPF-UI style
        // on the way out, and the tick's held animation threw ('defaultDestinationValue'): logged as "Update failed".
        var w = (UpdatesWindow)Open("Updates");
        try
        {
            var boxes = Visual<CheckBox>(w).ToList();
            Assert.Contains(boxes, box => box.IsChecked == true);
            var update = Visual<Wpf.Ui.Controls.Button>(w).Single(b => b.Content as string == "Update");
            update.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Idle();
            Assert.DoesNotContain(Visual<CheckBox>(w), boxes.Contains); // the results replaced the rows
        }
        finally { w.Close(); }
    }

    private static Window Show(Window w)
    {
        w.ShowActivated = false;
        w.WindowStartupLocation = WindowStartupLocation.Manual;
        w.Show();
        Idle();
        return w;
    }

    private static SelectFromListWindow List(bool multiSelect, bool elementIds = true)
    {
        var groups = new[] { "Levels", "Doors" };
        var model = new SelectionListModel(Enumerable.Range(0, 12).Select(i =>
            new SelectionListModel.Row(i, $"Row {i}", "sub", isChecked: i % 3 == 0, elementIdValue: elementIds ? 100 + i : null, group: groups[i % 2])));
        return new SelectFromListWindow(model, "Test", "Pick:", "OK", multiSelect, showFilter: true, groupSelectorTitle: "Category")
        { Width = 540, Height = 580 };
    }

    private static AvailableModule Module(string id, string? notes = null) => new(new ModuleCatalogueEntry
    {
        Id = id,
        Version = SemVersion.Parse("1.2.0"),
        RevitYear = 2026,
        AssetRef = $"{id}-1.2.0-revit2026.zip",
        SourceName = "Office share",
        Notes = notes,
    }, Refusal: null);

    private static UpdateRow UpdateRowFor(string id) => new()
    {
        Name = id,
        InstalledVersion = "1.0.0",
        OfferedVersion = "1.1.0",
        SourceName = "share",
        Module = new AvailableUpdate(id, "1.0.0", new ModuleCatalogueEntry
        {
            Id = id,
            Version = SemVersion.Parse("1.1.0"),
            RevitYear = 2026,
            AssetRef = $"{id}-1.1.0-revit2026.zip",
            SourceName = "share",
        }, Guid.NewGuid(), ModuleState.Active),
    };

    /// <summary>A window with WPF-UI's dictionary around <paramref name="content"/>, as the Output window hosts its panes.</summary>
    private static Window Hosted(UIElement content, double width = 700, double height = 400)
    {
        var host = new Window { Width = width, Height = height };
        WpfUiControls.Apply(host);
        host.Content = content;
        return host;
    }

    /// <summary>The Log pane, hosted; it stops listening to the log when its window closes.</summary>
    private static Window LogHost()
    {
        var pane = new LogPane();
        var host = Hosted(pane);
        host.Closed += (_, _) => pane.Detach();
        return host;
    }

    private static void Idle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

    private static IEnumerable<T> Visual<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                yield return match;
            foreach (var deeper in Visual<T>(child))
                yield return deeper;
        }
    }
}
