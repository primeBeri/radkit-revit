using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using Serilog;

namespace RadKit.Revit.Core.Icons;

/// <summary>
/// Manages live icon updates when the user toggles Revit's dark/light UI theme.
/// Subscribes to UIControlledApplication.ThemeChanged and updates all tracked button icons (push buttons and pulldown faces).
/// Also swaps the merged RadKitTheme XAML ResourceDictionary so module WPF windows repaint.
/// Call ThemeManager.Initialize(app) in App.OnStartup() after RibbonBuilder.BuildAll().
/// Call ThemeManager.Track() in RibbonBuilder.BuildPanel() after each panel.AddItem().
/// </summary>
internal static class ThemeManager
{
    private static readonly List<(RibbonButton Button, string IconName, string ModuleIconDir)> _tracked = new();
    private static readonly List<(RibbonButton Button, string IconName)> _trackedCore = new();
    private static UIControlledApplication? _app;
    private static ResourceDictionary? _currentThemeDict;

    private const string DarkResourceName = "RadKit.Revit.Core.Themes.RadKitTheme_Dark.xaml";
    private const string LightResourceName = "RadKit.Revit.Core.Themes.RadKitTheme_Light.xaml";

    // WPF-UI split-scope: ThemesDictionary at app scope, ControlsDictionary at window scope.
    // See .claude/rules/wpf.md for the rationale and module opt-in pattern.
    private const string WpfUiThemeBase = "pack://application:,,,/Wpf.Ui;component/Resources/Theme/";
    private const string WpfUiControlsUri = "pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml";
    private static ResourceDictionary? _wpfUiThemeDict;

    /// <summary>
    /// Registers a module button for live icon updates on theme change: a push button, or a pulldown's face, which carries
    /// an icon of its own (TASK-199). Called through <c>ModuleRibbonState.Track</c> once the item is on the ribbon.
    /// </summary>
    public static void Track(RibbonButton button, string iconName, string moduleIconDir)
    {
        _tracked.Add((button, iconName, moduleIconDir));
    }

    /// <summary>
    /// Registers a Core ribbon button (a push button, a split button or pulldown face, or a menu item) for live dark/light icon updates.
    /// <paramref name="iconName"/> must match the file stem used when generating the embedded PNGs
    /// (e.g. <c>"console"</c> resolves <c>RadKit.Revit.Core.Resources.console_{size}_{D|L}.png</c>).
    /// Called from App.CreateCoreRibbonPanel for every button it adds (TASK-349).
    /// </summary>
    public static void TrackCore(RibbonButton button, string iconName)
    {
        _trackedCore.Add((button, iconName));
    }

    /// <summary>
    /// Removes all tracked buttons belonging to the given module icon directory, and evicts
    /// that directory's cached icon bitmaps (TASK-037) so a hot-reloaded PNG is re-read from
    /// disk rather than serving a stale cached frozen BitmapImage.
    /// Called by RibbonBuilder.SyncModuleButtons before it re-tracks the module's buttons on a reload or enable.
    /// Follows CommandRegistry.UnregisterModule pattern.
    /// </summary>
    public static void ClearModule(string moduleIconDir)
    {
        _tracked.RemoveAll(entry =>
            string.Equals(entry.ModuleIconDir, moduleIconDir, StringComparison.OrdinalIgnoreCase));
        IconResolver.ClearModuleCache(moduleIconDir);
    }

    /// <summary>
    /// Evicts the IconResolver cache for the given module icon directory and re-applies icons
    /// to every currently tracked button in that directory (TASK-037 follow-up).
    /// Call from <see cref="RadKit.Revit.Core.Icons.IconRefreshHandler"/> when a module's icon
    /// PNG changes on disk during a developer-mode session — lets an edited icon be picked up
    /// without a full module/DLL reload. Unlike <see cref="ClearModule"/>, tracking is left
    /// untouched — only the cached bitmaps and the buttons' live Image/LargeImage are refreshed.
    /// </summary>
    public static void RefreshModuleIcons(string moduleIconDir)
    {
        IconResolver.ClearModuleCache(moduleIconDir);

        var isDark = UIThemeManager.CurrentTheme == UITheme.Dark;
        var count = 0;

        foreach (var (button, iconName, dir) in _tracked)
        {
            if (!string.Equals(dir, moduleIconDir, StringComparison.OrdinalIgnoreCase)) continue;

            try
            {
                button.Image = IconResolver.Resolve(iconName, 16, isDark, dir);
                button.LargeImage = IconResolver.Resolve(iconName, 32, isDark, dir);
                count++;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "ThemeManager: failed to refresh icon {IconName}", iconName);
            }
        }

        Log.Debug("ThemeManager: refreshed {Count} icon(s) for {ModuleIconDir}", count, moduleIconDir);
    }

    /// <summary>
    /// Subscribes to UIControlledApplication.ThemeChanged.
    /// Call from App.OnStartup() after RibbonBuilder.BuildAll() has run.
    /// Note: ThemeChanged is on UIControlledApplication (not UIThemeManager) — verified from RevitAPIUI.xml.
    /// </summary>
    public static void Initialize(UIControlledApplication app)
    {
        _app = app;
        app.ThemeChanged += OnThemeChanged;
        Log.Debug("ThemeManager: subscribed to ThemeChanged");
    }

    /// <summary>
    /// Loads the correct theme ResourceDictionary from embedded resources and merges it into
    /// Application.Current.Resources. Call from App.OnStartup() after Initialize().
    /// </summary>
    public static void MergeInitialTheme(bool isDark)
    {
        try
        {
            var dict = LoadThemeDictFromResource(isDark ? DarkResourceName : LightResourceName);
            Application.Current.Resources.MergedDictionaries.Add(dict);
            _currentThemeDict = dict;
            Log.Debug("ThemeManager: merged initial XAML theme ({Theme})", isDark ? "Dark" : "Light");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "ThemeManager: failed to merge initial XAML theme");
        }
    }

    /// <summary>
    /// Merges the WPF-UI ThemesDictionary (brush keys only) into
    /// <c>Application.Current.Resources</c> at application scope.
    /// This is the one dictionary that must live at app scope so that DynamicResource
    /// lookups inside window-scoped WPF-UI control templates can resolve theme brushes.
    /// Call from App.OnStartup() immediately after <see cref="MergeInitialTheme"/>.
    /// </summary>
    public static void MergeInitialWpfUiTheme(bool isDark)
    {
        try
        {
            var dict = BuildWpfUiThemeDict(isDark);
            Application.Current.Resources.MergedDictionaries.Add(dict);
            _wpfUiThemeDict = dict;
            // With a WPF-UI dictionary at app scope, WPF-UI's icons read their size there (TASK-298).
            WpfUiIconFontSize.Ensure(Application.Current.Resources);
            Log.Debug("ThemeManager: merged WPF-UI theme ({Theme}) at app scope", isDark ? "Dark" : "Light");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "ThemeManager: failed to merge WPF-UI theme at app scope");
        }
    }

    /// <summary>
    /// Merges the WPF-UI ControlsDictionary (templates + implicit styles) into a window's own
    /// <c>Resources.MergedDictionaries</c> at window scope.
    /// Call in the window constructor before any controls are created so implicit styles
    /// are in place when templates are resolved.
    /// The ThemesDictionary (brushes) at app scope is managed by <see cref="MergeInitialWpfUiTheme"/>
    /// and is already present — this call supplies templates and implicit styles only.
    /// Core windows call this directly. Module windows use the equivalent one-liner:
    /// <c>Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml") })</c>
    /// </summary>
    public static void ApplyWpfUiControls(FrameworkElement window)
    {
        try
        {
            // Also here, in case the start-up merge failed: without it the window's first scrollbar ends Revit (TASK-298).
            if (Application.Current is { } app)
                WpfUiIconFontSize.Ensure(app.Resources);
            window.Resources.MergedDictionaries.Add(
                new ResourceDictionary { Source = new Uri(WpfUiControlsUri, UriKind.Absolute) });
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "ThemeManager: failed to apply WPF-UI ControlsDictionary to window");
        }
    }

    /// <summary>
    /// Unsubscribes from UIControlledApplication.ThemeChanged.
    /// Call from App.OnShutdown().
    /// </summary>
    public static void Uninitialize()
    {
        if (_app is not null)
        {
            _app.ThemeChanged -= OnThemeChanged;
            _app = null;
        }
    }

    private static void OnThemeChanged(object? sender, ThemeChangedEventArgs args)
    {
        // Guard: only update on global UI (ribbon) theme change, not canvas-only changes.
        // ThemeType.UITheme was introduced in Revit 2025.3 and is present in Revit 2026.
        // Without this guard, icons update spuriously when the user changes only the viewport
        // background colour (canvas theme) — distinct from the ribbon/UI theme.
        if (args.ThemeChangedType != ThemeType.UITheme) return;

        var isDark = UIThemeManager.CurrentTheme == UITheme.Dark;

        Log.Debug("ThemeManager: theme changed to {Theme}, updating {ButtonCount} module button(s) and {CoreButtonCount} Core button(s)",
            isDark ? "Dark" : "Light", _tracked.Count, _trackedCore.Count);

        foreach (var (button, iconName, moduleIconDir) in _tracked)
        {
            try
            {
                button.Image = IconResolver.Resolve(iconName, 16, isDark, moduleIconDir);
                button.LargeImage = IconResolver.Resolve(iconName, 32, isDark, moduleIconDir);
            }
            catch (Exception ex)
            {
                // One failed button must not block the rest — mirrors RibbonBuilder.BuildPanel pattern
                Log.Warning(ex, "ThemeManager: failed to update module icon {IconName}", iconName);
            }
        }

        foreach (var (button, iconName) in _trackedCore)
        {
            try
            {
                button.Image = IconResolver.ResolveCore(iconName, 16, isDark);
                button.LargeImage = IconResolver.ResolveCore(iconName, 32, isDark);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "ThemeManager: failed to update Core icon {IconName}", iconName);
            }
        }

        SwapThemeDict(isDark);
        SwapWpfUiThemeDict(isDark);
    }

    private static void SwapWpfUiThemeDict(bool isDark)
    {
        if (_wpfUiThemeDict is null) return;
        try
        {
            var next = BuildWpfUiThemeDict(isDark);
            var dicts = Application.Current.Resources.MergedDictionaries;
            var idx = dicts.IndexOf(_wpfUiThemeDict);
            if (idx >= 0) dicts[idx] = next;   // in-place replace — atomic for open windows
            else dicts.Add(next);
            _wpfUiThemeDict = next;
            Log.Debug("ThemeManager: swapped WPF-UI theme to {Theme}", isDark ? "Dark" : "Light");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "ThemeManager: failed to swap WPF-UI theme dict");
        }
    }

    private static ResourceDictionary BuildWpfUiThemeDict(bool isDark)
        => new() { Source = new Uri($"{WpfUiThemeBase}{(isDark ? "Dark" : "Light")}.xaml", UriKind.Absolute) };

    private static void SwapThemeDict(bool isDark)
    {
        try
        {
            var newDict = LoadThemeDictFromResource(isDark ? DarkResourceName : LightResourceName);

            if (_currentThemeDict is not null)
                Application.Current.Resources.MergedDictionaries.Remove(_currentThemeDict);

            Application.Current.Resources.MergedDictionaries.Add(newDict);
            _currentThemeDict = newDict;

            Log.Debug("ThemeManager: swapped XAML theme to {Theme}", isDark ? "Dark" : "Light");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "ThemeManager: failed to swap XAML theme dict");
        }
    }

    private static ResourceDictionary LoadThemeDictFromResource(string resourceName)
    {
        // XamlReader.Load reads the stream synchronously, so disposing right after is safe (QC-04).
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource not found: {resourceName}");
        return (ResourceDictionary)XamlReader.Load(stream);
    }
}
