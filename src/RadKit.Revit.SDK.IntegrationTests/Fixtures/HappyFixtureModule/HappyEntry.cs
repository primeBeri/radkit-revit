using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK;

namespace RadKit.Fixtures.HappyFixtureModule;

/// <summary>
/// Integration-test fixture: a real compiled module that loads cleanly and unloads without leaking
/// its <c>AssemblyLoadContext</c>. It mirrors the sample modules' leak-free pattern — subscribe to a
/// Revit event in <see cref="OnRevitStartup"/> via <see cref="EventTracker"/>, release it in
/// <see cref="OnUnload"/> — so the hot-reload test (TASK-026 AC #3) genuinely exercises ALC
/// collection after a real event subscription. No ribbon (ribbon coverage is TASK-027).
/// </summary>
public sealed class HappyEntry : IRadKitModule
{
    private IRadKitLogger? _log;
    private EventTracker? _tracker;

    public void OnLoad(IRadKitServiceProvider services)
    {
        _log = services.GetLogger();
        _tracker = new EventTracker(_log);
        _log.Info("HappyFixtureModule loaded");

        var assemblyDir = System.IO.Path.GetDirectoryName(typeof(HappyEntry).Assembly.Location) ?? string.Empty;
        if (System.IO.File.Exists(System.IO.Path.Combine(assemblyDir, UseSettingsMarker)))
        {
            services.SaveSettings(new FixtureSettings
            {
                Units = FixtureUnits.Metres,
                Recent = { "North wing", "South wing" },
                Origin = new FixturePoint { X = 1.5, Y = -2 },
                Path = { new FixturePoint { X = 1 } },
                Corners = new[] { new FixturePoint { Y = 2 } },
                Named = { ["door"] = new FixturePoint { X = 3 } },
            });
            var saved = services.GetSettings<FixtureSettings>();
            // Units as a string: the headless suite's LogCapture keeps every LogEvent for the run, and a boxed
            // FixtureUnits in one would pin this module's ALC. Production sinks render events to text at once.
            _log.Info("HappyFixtureModule read back {Count} recent items in {Units}", saved.Recent.Count, saved.Units.ToString());
        }
    }

    /// <summary>
    /// A copy that carries this file saves and reads back its <see cref="FixtureSettings"/> in <see cref="OnLoad"/>:
    /// the unload test (TASK-086 AC#4) proves a module that used its settings still collects.
    /// </summary>
    public const string UseSettingsMarker = "use-settings";

    /// <summary>
    /// A copy that carries this file beside its DLL throws in <see cref="OnRevitStartup"/>: the startup
    /// rollback test (TASK-162 AC#4) stages such a copy as the "new version" of this module.
    /// </summary>
    public const string ThrowOnStartupMarker = "throw-on-startup";

    /// <summary>
    /// A copy that carries this file kills Revit in <see cref="OnRevitStartup"/>, before Core confirms a
    /// start-up update: the manual "crash before confirmation" smoke leg (TASK-162). No automated test uses it.
    /// </summary>
    public const string FailFastOnStartupMarker = "fail-fast-on-startup";

    /// <summary>
    /// A copy that carries this file waits in <see cref="OnRevitStartup"/> for the seconds the file holds (90 when
    /// it is empty or unreadable), holding its Revit's start-up update window open: the two-instance smoke leg
    /// (TASK-172) starts a second same-year Revit inside that window. No automated test uses it.
    /// </summary>
    public const string SlowStartupMarker = "slow-startup";

    public void OnRevitStartup(object revitApp)
    {
        var assemblyDir = System.IO.Path.GetDirectoryName(typeof(HappyEntry).Assembly.Location) ?? string.Empty;
        if (System.IO.File.Exists(System.IO.Path.Combine(assemblyDir, FailFastOnStartupMarker)))
            System.Environment.FailFast("Deliberate crash before the update is confirmed (fail-fast-on-startup marker).");
        if (System.IO.File.Exists(System.IO.Path.Combine(assemblyDir, ThrowOnStartupMarker)))
            throw new System.InvalidOperationException("Deliberate OnRevitStartup failure (throw-on-startup marker).");
        var slow = System.IO.Path.Combine(assemblyDir, SlowStartupMarker);
        if (System.IO.File.Exists(slow))
        {
            var seconds = int.TryParse(System.IO.File.ReadAllText(slow).Trim(), out var s) && s > 0 ? s : 90;
            _log!.Info("HappyFixtureModule: slow-startup marker, waiting {Seconds} s", seconds);
            System.Threading.Thread.Sleep(System.TimeSpan.FromSeconds(seconds));
        }

        if (revitApp is UIApplication uiApp)
        {
            uiApp.Application.DocumentOpened += OnDocumentOpened;
            _tracker!.Register(() => uiApp.Application.DocumentOpened -= OnDocumentOpened);
        }
    }

    public void OnRevitShutdown(object revitApp) { }

    public void OnUnload()
    {
        _tracker?.UnsubscribeAll();
        _log?.Info("HappyFixtureModule unloaded");
    }

    private void OnDocumentOpened(object? sender, DocumentOpenedEventArgs e)
        => _log?.Debug("HappyFixtureModule saw a document open");
}
