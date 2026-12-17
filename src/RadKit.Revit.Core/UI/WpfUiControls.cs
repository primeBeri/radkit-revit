using System;
using System.Windows;
using RadKit.Revit.Core.Icons;
using Serilog;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Merges WPF-UI's controls dictionary (its templates and implicit styles) into one window, so every control in it takes
/// WPF-UI's look (TASK-375: every Core window does, as the owner chose on 2026-12-17). Never at application scope: its
/// implicit styles would restyle Revit's own controls (<c>.claude/rules/wpf.md</c>, <c>WpfUiSplitScopeTests</c>).
/// WPF only, unlike <see cref="ThemeManager"/>, whose Revit-typed fields keep it out of the headless tests.
/// </summary>
internal static class WpfUiControls
{
    internal const string DictionaryUri = "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";

    /// <summary>
    /// Merges the dictionary into <paramref name="window"/>'s resources. Call it before the window adds a control.
    /// Also seeds WPF-UI's icon size at application scope, in case the start-up merge failed: without it the window's
    /// first scrollbar or check box glyph ends Revit (TASK-298).
    /// </summary>
    public static void Apply(FrameworkElement window)
    {
        try
        {
            if (Application.Current is { } app)
                WpfUiIconFontSize.Ensure(app.Resources);
            window.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(DictionaryUri, UriKind.Absolute) });
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not apply WPF-UI's controls dictionary to a window; it shows WPF's own look");
        }
    }
}
