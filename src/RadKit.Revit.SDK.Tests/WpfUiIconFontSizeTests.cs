using System;
using System.Windows;
using System.Windows.Controls;
using RadKit.Revit.Core.Icons;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-298: WPF-UI's FontIcon (every SymbolIcon: a ScrollBar's arrows, a ComboBox's chevron) reads
/// <c>DefaultIconFontSize</c> from <em>application</em> resources in its constructor. RAD·kit merges WPF-UI's controls
/// dictionary, which holds that key, at window scope only, so in Revit the key was missing and the first scrollbar ended
/// Revit. These run on the shared test Application, as Revit's own would be.
/// </summary>
[Collection(WpfApplicationTestGroup.Name)]
public sealed class WpfUiIconFontSizeTests
{
    private const string ControlsDictUri = "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";
    private const string ThemesDarkUri = "pack://application:,,,/Wpf.Ui;component/Resources/Theme/Dark.xaml";

    [StaFact]
    public void TheSeededValue_IsWpfUisOwn()
    {
        EnsureApplication();
        var controls = new ResourceDictionary { Source = new Uri(ControlsDictUri, UriKind.Absolute) };

        Assert.Equal(controls[WpfUiIconFontSize.Key], WpfUiIconFontSize.Value);
    }

    [StaFact]
    public void Ensure_AddsTheKey_WhenAbsent_AndLeavesAnotherValueAlone()
    {
        var empty = new ResourceDictionary();
        WpfUiIconFontSize.Ensure(empty);
        Assert.Equal(WpfUiIconFontSize.Value, empty[WpfUiIconFontSize.Key]);

        var someoneElses = new ResourceDictionary { [WpfUiIconFontSize.Key] = 20.0 };
        WpfUiIconFontSize.Ensure(someoneElses);
        Assert.Equal(20.0, someoneElses[WpfUiIconFontSize.Key]); // another add-in's value is not ours to change
    }

    [StaFact]
    public void AWindowThatScrolls_UnderTheControlsDictionary_LaysOutOnlyOnceTheKeyIsSeeded()
    {
        EnsureApplication();
        var app = Application.Current!.Resources;
        // As Core does at start-up (ThemeManager.MergeInitialWpfUiTheme): once the application holds a WPF-UI dictionary,
        // WPF-UI reads its icon size from the application's resources instead of its own full set.
        var theme = new ResourceDictionary { Source = new Uri(ThemesDarkUri, UriKind.Absolute) };
        app.MergedDictionaries.Add(theme);
        app.Remove(WpfUiIconFontSize.Key);
        try
        {
            var unseeded = Record.Exception(LayOutAScrollingWindow);
            Assert.NotNull(unseeded); // the crash, as Revit saw it: '' is not a valid value for property 'FontSize'

            WpfUiIconFontSize.Ensure(app);
            Assert.Null(Record.Exception(LayOutAScrollingWindow));
        }
        finally
        {
            app.MergedDictionaries.Remove(theme);
            app.Remove(WpfUiIconFontSize.Key);
        }
    }

    private static void LayOutAScrollingWindow()
    {
        var w = new Window { Width = 300, Height = 200, ShowInTaskbar = false, ShowActivated = false };
        w.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(ControlsDictUri, UriKind.Absolute) });
        w.Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new Border { Height = 2000 },
        };
        try
        {
            w.Show();
            w.UpdateLayout();
        }
        finally
        {
            w.Close();
        }
    }

    private static void EnsureApplication()
    {
        if (Application.Current is null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    }
}

/// <summary>
/// The tests that create or change the process's one WPF <see cref="Application"/> and its resources: run one at a time.
/// In parallel, two classes raced to create it ("Cannot create more than one System.Windows.Application instance").
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WpfApplicationTestGroup
{
    public const string Name = "WPF Application (non-parallel)";
}
