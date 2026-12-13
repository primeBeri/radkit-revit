using System;
using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.Startup;

/// <summary>
/// The Core startup steps, in the order they run (TASK-145). A new step needs a case in
/// <c>App</c>'s <c>ICoreStartupHost.Run</c> and its entry in <see cref="CoreStartup.Requires"/>;
/// a step that reads <c>App.Config</c> requires <see cref="LoadConfig"/>, directly or in a chain.
/// </summary>
internal enum StartupStep
{
    /// <summary>Load (or generate) config.huml and size the Output history.</summary>
    LoadConfig,
    /// <summary>Initialise logging and report config problems.</summary>
    InitializeLogging,
    /// <summary>Show what the Bootstrap did with a staged Core update at this start, once (TASK-164).</summary>
    ReportBootstrapOutcomes,
    /// <summary>Delete this Revit year's stale shadow copies.</summary>
    CleanShadowCopies,
    /// <summary>Create <c>modules-directory</c> if it is missing.</summary>
    EnsureModulesDirectory,
    /// <summary>Apply module updates staged in an earlier session.</summary>
    ReconcileStagedUpdates,
    /// <summary>Create Core's tab and panel.</summary>
    CreateCoreRibbon,
    /// <summary>
    /// Register the services modules reach through the service provider. Before <see cref="LoadModules"/>,
    /// so a module's <c>OnLoad</c> can resolve them (TASK-185).
    /// </summary>
    RegisterUiServices,
    /// <summary>Scan and load the modules (no <c>OnRevitStartup</c> yet).</summary>
    LoadModules,
    /// <summary>Roll back each update applied at start-up whose module did not load (TASK-162).</summary>
    ResolveStartupUpdates,
    /// <summary>Create the developer-mode watcher and its external events (developer mode only).</summary>
    WireDeveloperMode,
    /// <summary>Build the modules' tabs, panels and buttons.</summary>
    BuildModuleRibbon,
    /// <summary>Subscribe to Revit's theme changes.</summary>
    SubscribeTheme,
    /// <summary>Merge the RAD·kit and WPF-UI theme dictionaries.</summary>
    MergeThemeResources,
    /// <summary>Create the element-selection external event.</summary>
    InitializeElementSelection,
    /// <summary>Call every Active module's <c>OnRevitStartup</c>.</summary>
    DispatchModuleStartup,
    /// <summary>Keep each update applied at start-up whose module started; roll back the rest (TASK-162).</summary>
    CommitStartupUpdates,
    /// <summary>Write the Output block naming the modules kept out after Revit stopped in them, once every start-up
    /// rollback has settled (TASK-178).</summary>
    ReportKeptOutModules,
    /// <summary>Write the start-up updates' Output block, including any left unconfirmed (TASK-162).</summary>
    ReportStartupUpdates,
    /// <summary>Arm the developer-mode watcher (developer mode only).</summary>
    StartDeveloperWatcher,
    /// <summary>Start the background, notify-only update check.</summary>
    StartUpdateCheck,
}

/// <summary>What happened to one startup step.</summary>
internal enum StartupOutcome
{
    /// <summary>The step ran and returned.</summary>
    Succeeded,
    /// <summary>The step threw; <see cref="StartupStepResult.Error"/> holds the exception.</summary>
    Failed,
    /// <summary>The step did not run because a step it needs failed or was skipped.</summary>
    Skipped,
}

/// <summary>The outcome of one startup step.</summary>
internal sealed record StartupStepResult(
    StartupStep Step, StartupOutcome Outcome, Exception? Error = null, StartupStep? SkippedBecause = null);

/// <summary>Every step's outcome, in run order.</summary>
internal sealed record StartupReport(IReadOnlyList<StartupStepResult> Steps)
{
    /// <summary>True when no step failed or was skipped.</summary>
    public bool AllSucceeded => Steps.All(s => s.Outcome == StartupOutcome.Succeeded);
}

/// <summary>Runs one startup step. <c>App</c> is the production host; it holds the Revit state.</summary>
internal interface ICoreStartupHost
{
    /// <summary>Runs <paramref name="step"/>; an exception marks it Failed.</summary>
    void Run(StartupStep step);
}

/// <summary>
/// Runs Core's startup steps with each one isolated (TASK-145, V1-06, CQ-02). Before this, one
/// throwing step (a blank ribbon tab, an unwritable <c>modules-directory</c>) aborted the rest of
/// <c>App.OnStartup</c>, taking every later module and Core step with it. Now a step that throws is
/// reported as Failed, the steps that need it are Skipped, and every other step still runs. Revit-free:
/// the host runs the steps, so this sequencing is headless-tested (<c>CoreStartupTests</c>).
/// </summary>
internal static class CoreStartup
{
    private static readonly StartupStep[] None = Array.Empty<StartupStep>();

    /// <summary>The steps <paramref name="step"/> needs to have succeeded. Each runs earlier.</summary>
    public static IReadOnlyList<StartupStep> Requires(StartupStep step) => step switch
    {
        // The modules directory and the update check read the loaded config. Logging does not need
        // it: it falls back to defaults, so a LoadConfig failure is still logged.
        StartupStep.EnsureModulesDirectory => new[] { StartupStep.LoadConfig },
        StartupStep.ReconcileStagedUpdates => new[] { StartupStep.EnsureModulesDirectory },
        StartupStep.LoadModules => new[] { StartupStep.EnsureModulesDirectory },
        StartupStep.WireDeveloperMode => new[] { StartupStep.EnsureModulesDirectory },
        // Not LoadModules: after a failed scan a missing module's update is rolled back, which is what the
        // next start would do anyway. If either step fails, the journals stay and the next start rolls back.
        StartupStep.ResolveStartupUpdates => new[] { StartupStep.ReconcileStagedUpdates },
        // Only after the modules' OnRevitStartup really ran: an Active module is not confirmed before that.
        StartupStep.CommitStartupUpdates => new[] { StartupStep.ResolveStartupUpdates, StartupStep.DispatchModuleStartup },
        // BuildModuleRibbon and DispatchModuleStartup act on whichever modules reached Active, so they
        // run even when the scan failed partway: no module is left Active without its ribbon and its
        // OnRevitStartup.
        StartupStep.StartDeveloperWatcher => new[] { StartupStep.WireDeveloperMode },
        StartupStep.StartUpdateCheck => new[] { StartupStep.LoadConfig },
        _ => None,
    };

    /// <summary>Every step that is skipped when <paramref name="step"/> fails, directly or in a chain.</summary>
    public static IReadOnlySet<StartupStep> DependentsOf(StartupStep step)
    {
        var dependents = new HashSet<StartupStep>();
        foreach (var candidate in Enum.GetValues<StartupStep>())
            foreach (var required in Requires(candidate))
                if (required == step || dependents.Contains(required))
                    dependents.Add(candidate);
        return dependents;
    }

    /// <summary>Runs every step in order and reports each outcome. Never throws for a step's exception.</summary>
    public static StartupReport Run(ICoreStartupHost host)
    {
        var results = new List<StartupStepResult>();
        var notSucceeded = new HashSet<StartupStep>();

        foreach (var step in Enum.GetValues<StartupStep>())
        {
            StartupStep? blocker = null;
            foreach (var required in Requires(step))
                if (notSucceeded.Contains(required)) { blocker = required; break; }

            if (blocker is not null)
            {
                results.Add(new StartupStepResult(step, StartupOutcome.Skipped, SkippedBecause: blocker));
                notSucceeded.Add(step);
                continue;
            }

            try
            {
                host.Run(step);
                results.Add(new StartupStepResult(step, StartupOutcome.Succeeded));
            }
            catch (Exception ex)
            {
                results.Add(new StartupStepResult(step, StartupOutcome.Failed, ex));
                notSucceeded.Add(step);
            }
        }

        return new StartupReport(results);
    }
}
