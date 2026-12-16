using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using RadKit.Revit.Core.UI;
using RadKit.Revit.SDK.Ui;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-277: the UI-service dialogs' scrollbars paint from RAD·kit's theme brushes. Aero2's scrollbar paints from
/// SystemColors, so it stayed light in Revit's dark theme. Each case opens a dialog with more rows than fit, gives the
/// window distinctive Rad brushes, and reads what the scrollbar actually draws.
/// </summary>
public sealed class DialogScrollBarTests
{
    // Frozen: each case may run on its own STA thread, and an unfrozen brush belongs to the one that made it (TASK-371).
    private static readonly SolidColorBrush Track = Frozen(Color.FromRgb(0x10, 0x20, 0x30));
    private static readonly SolidColorBrush Thumb = Frozen(Color.FromRgb(0xC0, 0x40, 0x20));

    private static SolidColorBrush Frozen(Color colour)
    {
        var brush = new SolidColorBrush(colour);
        brush.Freeze();
        return brush;
    }

    public static TheoryData<string> Dialogs => new() { "SelectFromList", "Choose" };

    [StaTheory]
    [MemberData(nameof(Dialogs))]
    public void ADialogsScrollbar_PaintsFromTheThemeBrushes(string dialog)
    {
        var window = Open(dialog);
        try
        {
            var bar = Descendants<ScrollBar>(window).Single(b => b.Orientation == Orientation.Vertical && b.IsVisible);
            var thumb = Descendants<Thumb>(bar).Single();

            Assert.Contains(Painted(bar), b => b.Color == Track.Color);
            Assert.Contains(Painted(thumb), b => b.Color == Thumb.Color);
        }
        finally { window.Close(); }
    }

    [StaTheory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TheThumb_StandsOutFromTheBackground_InEachTheme(string theme)
    {
        // WCAG 1.4.11: a control's parts need 3:1 against what is around them. RadBorderBrush, the obvious choice, is
        // 1.9:1 in the dark theme and 1.5:1 in the light one.
        using var stream = typeof(DialogChrome).Assembly.GetManifestResourceStream($"RadKit.Revit.Core.Themes.RadKitTheme_{theme}.xaml")!;
        var dictionary = (ResourceDictionary)XamlReader.Load(stream);
        var thumb = ((SolidColorBrush)dictionary[DialogChrome.ScrollThumbBrushKey]).Color;
        var background = ((SolidColorBrush)dictionary["RadBackgroundBrush"]).Color;

        var ratio = ButtonContrastTests.Contrast(thumb, background);
        Assert.True(ratio >= 3.0, $"The scrollbar thumb {thumb} on {background} in the {theme} theme is {ratio:F2}:1, below 3:1.");
    }

    private static Window Open(string dialog)
    {
        Window window = dialog switch
        {
            "SelectFromList" => new SelectFromListWindow(new SelectionListModel(Enumerable.Range(0, 200).Select(i =>
                new SelectionListModel.Row(i, $"Sheet {i}", subLabel: null, isChecked: false))), "Test", prompt: null,
                buttonText: "OK", multiSelect: true, showFilter: true),
            _ => new ChooseWindow("Test", "Which one?", Enumerable.Range(0, 40).Select(i => new UiChoice($"Choice {i}")).ToList()),
        };
        window.Resources["RadBackgroundBrush"] = Track;
        window.Resources[DialogChrome.ScrollThumbBrushKey] = Thumb;
        window.Width = 420;
        window.Height = 360;
        window.SizeToContent = SizeToContent.Manual;
        window.ShowActivated = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Show();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        return window;
    }

    /// <summary>The solid brushes <paramref name="root"/>'s template paints with: its borders' and panels' backgrounds.</summary>
    private static List<SolidColorBrush> Painted(DependencyObject root) =>
        Descendants<FrameworkElement>(root).Select(e => e switch
        {
            Border b => b.Background,
            Panel p => p.Background,
            Shape s => s.Fill,
            _ => null,
        }).OfType<SolidColorBrush>().ToList();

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
}
