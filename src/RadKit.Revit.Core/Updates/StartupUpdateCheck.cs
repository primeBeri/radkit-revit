using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>The startup check's outcome. <see cref="Plan"/> and <see cref="Check"/> are null when throttled.</summary>
internal sealed record StartupCheckResult(bool Throttled, SourceCheck? Check, UpdatePlan? Plan, bool Stamped);

/// <summary>
/// The notify-only startup check (UP-04) without its Revit side: throttle, one source check, the shared
/// <see cref="UpdatePlanner"/>, and the stamp decision (TASK-156). App runs it on a background thread and
/// writes the notice. Revit-free; headless-tested in <c>UpdatePlannerTests</c>.
/// </summary>
internal static class StartupUpdateCheck
{
    /// <summary>
    /// Stamp only after a check that counts: at least one source answered and the modules were compared.
    /// A failed check, or one run on a partial module snapshot, must not suppress the next start's check.
    /// </summary>
    public static bool ShouldStamp(SourceCheck check, UpdatePlan plan) => check.AnyAnswered && plan.ModulesCompared;

    /// <param name="installed">Null when the module scan did not finish (see <see cref="UpdatePlanner.Plan"/>).</param>
    public static async Task<StartupCheckResult> RunAsync(
        UpdateCheckThrottle throttle,
        IReadOnlyList<IModuleSource> sources,
        IReadOnlyList<InstalledModuleVersion>? installed,
        int? runningRevitYear,
        SemVersion runningCore,
        SemVersion? stagedCore,
        DateTimeOffset now,
        CancellationToken cancellationToken = default,
        IReadOnlyCollection<FailedCore>? failedCores = null,
        IReadOnlyCollection<ModuleLoadMarker>? crashMarkers = null,
        IReadOnlyCollection<RefusedModuleEntry>? refused = null)
    {
        if (!throttle.ShouldCheck(now))
            return new StartupCheckResult(Throttled: true, null, null, Stamped: false);

        var (check, plan) = await UpdatePlanner.CheckAndPlanAsync(
            sources, installed, runningRevitYear, runningCore, stagedCore, cancellationToken, failedCores, crashMarkers,
            refused).ConfigureAwait(false);

        var stamp = ShouldStamp(check, plan);
        if (stamp)
            throttle.MarkChecked(now);
        if (UpdatePlanner.NeedsCheckAtNextStart(plan, runningCore, stagedCore))
            throttle.RequestCheckAtNextStart();
        return new StartupCheckResult(Throttled: false, check, plan, stamp);
    }
}
