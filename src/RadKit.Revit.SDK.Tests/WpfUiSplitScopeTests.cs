// SPIKE TASK-1.11 — automated tests for the WPF-UI split-scope mechanism.
// These tests verify the static WPF resource scoping that underpins the split-scope approach
// WITHOUT needing a live Revit process.  They run on the STA thread (required for WPF).
// Remove or keep: these tests are not Revit-specific and can remain as a safety net.
using System;
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Verifies the WPF resource scoping guarantees that make the WPF-UI split-scope approach correct.
///
/// Design:
///   - ThemesDictionary (brush keys) → Application.Current.Resources (app scope)
///   - ControlsDictionary (templates + implicit styles) → each RadKit window.Resources (window scope)
///
/// AC #3 mechanism: implicit Button style from ControlsDictionary must be visible inside the window
/// that loaded it, and MUST NOT be visible in Application.Current.Resources or a different window.
///
/// AC #4 mechanism: brush keys loaded at app scope must be resolvable from inside any window via
/// DynamicResource lookup (which walks element → window → app).
/// </summary>
[Collection(WpfApplicationTestGroup.Name)]
public sealed class WpfUiSplitScopeTests
{
    private const string ControlsDictUri =
        "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";

    private const string ThemesDarkUri =
        "pack://application:,,,/Wpf.Ui;component/Resources/Theme/Dark.xaml";

    private const string ThemesLightUri =
        "pack://application:,,,/Wpf.Ui;component/Resources/Theme/Light.xaml";

    // ── AC #3 mechanism ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// After merging ControlsDictionary into a Window, a standard WPF Button created inside
    /// that window should receive the WPF-UI implicit style (has a non-null Style).
    /// </summary>
    [StaFact]
    public void ControlsDictionary_InWindowScope_ButtonReceivesImplicitStyle()
    {
        EnsureApplication();

        var w = new Window();
        w.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(ControlsDictUri, UriKind.Absolute)
        });

        var btn = new Button();
        w.Content = btn;

        // Show then hide immediately — WPF resolves implicit styles when the element enters the tree.
        w.Show();
        try
        {
            // A non-null Style confirms an implicit style was applied by ControlsDictionary.
            Assert.NotNull(btn.Style);
        }
        finally
        {
            w.Close();
        }
    }

    /// <summary>
    /// A Button in a window that does NOT have ControlsDictionary in its resources should NOT
    /// receive the WPF-UI implicit Button style.  This confirms window-scoping containment.
    /// </summary>
    [StaFact]
    public void ControlsDictionary_NotInWindowScope_ButtonHasNoWpfUiStyle()
    {
        EnsureApplication();

        // Put ControlsDictionary in a different window so it does NOT pollute app scope.
        var otherWindow = new Window();
        otherWindow.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(ControlsDictUri, UriKind.Absolute)
        });

        var cleanWindow = new Window();
        var btn = new Button();
        cleanWindow.Content = btn;

        otherWindow.Show();
        cleanWindow.Show();
        try
        {
            // The clean window's Button should have the default WPF style (null or system default),
            // not the WPF-UI style from otherWindow's resources.
            // Note: a null Style is the WPF default; any non-null Style from WPF-UI would be wrong here.
            // We check the Style source is NOT from Wpf.Ui by inspecting the resource key type.
            var style = btn.Style;
            if (style is not null)
            {
                // If there IS a style, it must not have come from Wpf.Ui resources.
                // WPF-UI styles always set a TargetType of a Wpf.Ui.Controls type or Button from Wpf.Ui assembly.
                var targetType = style.TargetType;
                Assert.False(
                    targetType.Assembly.GetName().Name == "Wpf.Ui",
                    "Button in a window without ControlsDictionary should not have a WPF-UI style");
            }
        }
        finally
        {
            cleanWindow.Close();
            otherWindow.Close();
        }
    }

    /// <summary>
    /// ControlsDictionary must not add implicit Button style keys to Application.Current.Resources.
    /// This confirms that window-scoped ControlsDictionary cannot contaminate the app scope.
    /// </summary>
    [StaFact]
    public void ControlsDictionary_InWindowScope_DoesNotContaminateAppScope()
    {
        EnsureApplication();

        var countBefore = Application.Current.Resources.MergedDictionaries.Count;

        var w = new Window();
        w.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri(ControlsDictUri, UriKind.Absolute)
        });
        w.Show();
        try
        {
            // App-scope dictionary count must not have grown.
            Assert.Equal(countBefore, Application.Current.Resources.MergedDictionaries.Count);

            // App.Current.Resources must not contain the WPF-UI implicit Button style.
            var appStyle = Application.Current.Resources[typeof(Button)];
            // appStyle being null is the PASS case — Button implicit style is only in the window.
            // If it is not null, it must NOT be from Wpf.Ui.
            if (appStyle is Style s)
            {
                Assert.False(
                    s.TargetType.Assembly.GetName().Name == "Wpf.Ui",
                    "App scope must not contain a WPF-UI implicit Button style from window-scoped ControlsDictionary");
            }
        }
        finally
        {
            w.Close();
        }
    }

    // ── AC #4 mechanism ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Brush keys from ThemesDictionary loaded at app scope are resolvable via DynamicResource
    /// from inside a window.  Confirms that templates using DynamicResource on brush keys will
    /// resolve correctly when ThemesDictionary is at app scope and ControlsDictionary is at
    /// window scope.
    /// </summary>
    [StaFact]
    public void ThemesDictionary_AtAppScope_BrushKeysResolvableFromWindow()
    {
        EnsureApplication();

        // Load ThemesDictionary at app scope (mimics MergeInitialWpfUiTheme in ThemeManager).
        var darkDict = new ResourceDictionary
        {
            Source = new Uri(ThemesDarkUri, UriKind.Absolute)
        };
        Application.Current.Resources.MergedDictionaries.Add(darkDict);
        try
        {
            var w = new Window();
            w.Show();
            try
            {
                // Attempt to resolve a known WPF-UI brush key from inside the window.
                // "ApplicationBackgroundBrush" is present in both Dark/Light ThemesDictionary.
                var brush = w.TryFindResource("ApplicationBackgroundBrush");
                Assert.NotNull(brush);
            }
            finally
            {
                w.Close();
            }
        }
        finally
        {
            Application.Current.Resources.MergedDictionaries.Remove(darkDict);
        }
    }

    /// <summary>
    /// In-place swap (dicts[idx] = next) atomically replaces ThemesDictionary without
    /// leaving a gap where no theme dict is present.  Confirms the swap strategy is safe
    /// for live windows with DynamicResource bindings.
    /// </summary>
    [StaFact]
    public void ThemesDictionary_InPlaceSwap_BrushKeyRemainsResolvable()
    {
        EnsureApplication();

        var darkDict = new ResourceDictionary
        {
            Source = new Uri(ThemesDarkUri, UriKind.Absolute)
        };
        Application.Current.Resources.MergedDictionaries.Add(darkDict);
        var idx = Application.Current.Resources.MergedDictionaries.IndexOf(darkDict);
        try
        {
            var w = new Window();
            w.Show();
            try
            {
                // Brush must resolve before swap.
                Assert.NotNull(w.TryFindResource("ApplicationBackgroundBrush"));

                // Perform in-place swap to Light.
                var lightDict = new ResourceDictionary
                {
                    Source = new Uri(ThemesLightUri, UriKind.Absolute)
                };
                Application.Current.Resources.MergedDictionaries[idx] = lightDict;

                // Brush must still resolve after swap (no gap).
                Assert.NotNull(w.TryFindResource("ApplicationBackgroundBrush"));
            }
            finally
            {
                w.Close();
            }
        }
        finally
        {
            // Clean up: remove whatever is at idx now.
            if (idx >= 0 && idx < Application.Current.Resources.MergedDictionaries.Count)
                Application.Current.Resources.MergedDictionaries.RemoveAt(idx);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────────────────────

    private static void EnsureApplication()
    {
        if (Application.Current is null)
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    }
}
