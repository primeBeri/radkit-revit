using System;
using System.IO;
using Autodesk.Revit.UI;

namespace RadKit.Revit.Bootstrap;

/// <summary>
/// The .addin entry point since UP-06 (TASK-095), a thin shell since TASK-165. In order: refuse a host below
/// the .NET floor (<see cref="RuntimeFloor"/>), apply any staged Core update (<see cref="CoreStagedUpdate"/>,
/// before any updatable assembly is loaded), then hand over to Core (<see cref="CoreHandOff"/>) and delegate
/// the <see cref="IExternalApplication"/> lifecycle to its <c>App</c>.
/// <para>
/// DELIBERATELY no compile-time reference to Core (loading Core's type graph before the apply would lock the
/// very files the apply replaces) and no dependencies beyond the Revit API. The Bootstrap cannot update
/// itself (its file is loaded), so everything it does is frozen for 1.x: keep it tiny and stable.
/// </para>
/// </summary>
public sealed class Bootstrap : IExternalApplication
{
    private IExternalApplication? _core;
    private Action<string>? _log;

    public Result OnStartup(UIControlledApplication application)
    {
        var installDir = Path.GetDirectoryName(typeof(Bootstrap).Assembly.Location)!;
        int? revitYear = int.TryParse(
            application.ControlledApplication.VersionNumber, out var year) ? year : null;
        var stagingRoot = CoreStagingLayout.StagingRootFor(revitYear);
        var log = _log = CoreStagedUpdate.LogTo(stagingRoot);

        if (RuntimeFloor.Problem(Environment.Version) is { } floor)
        {
            log(floor);
            TaskDialog.Show("RAD·kit", floor);
            return Result.Failed;
        }

        // True when this start applied a Core: its backup is kept until the start is settled below (TASK-164).
        var applied = CoreStagedUpdate.Apply(installDir, stagingRoot, revitYear, log, bootstrapVersion: null);

        try
        {
            _core = (IExternalApplication)new CoreHandOff(installDir).Activate(type => Activator.CreateInstance(type)!);
            var result = _core.OnStartup(application);
            if (applied)
                CoreStagedUpdate.ConfirmStart(stagingRoot, started: result == Result.Succeeded, log);
            return result;
        }
        catch (Exception ex)
        {
            if (applied)
                CoreStagedUpdate.ConfirmStart(stagingRoot, started: false, log);
            log($"RAD·kit Core failed to load: {ex}");
            TaskDialog.Show("RAD·kit",
                "RAD·kit Core failed to load — see the bootstrap log for details:\n" +
                Path.Combine(stagingRoot, CoreStagingLayout.BootstrapLogFileName) + "\n\n" + ex.Message);
            return Result.Failed;
        }
    }

    /// <summary>Delegates to Core. A Core that throws here is logged, never passed to Revit: this shell is frozen
    /// for 1.x, so it must contain whatever a later Core does.</summary>
    public Result OnShutdown(UIControlledApplication application)
    {
        if (_core is null)
            return Result.Succeeded;
        try
        {
            return _core.OnShutdown(application);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"RAD·kit Core failed to shut down: {ex}");
            return Result.Failed;
        }
    }
}
