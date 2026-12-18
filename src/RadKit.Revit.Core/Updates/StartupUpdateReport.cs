using System.Collections.Generic;
using System.Linq;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// The text of the start-up Output block that lists the module updates settled at start-up: applied,
/// rolled back, quarantined, or not finished (TASK-162 AC#6). Pure, so it is headless-tested; <c>App</c>
/// writes the lines. Each result's message names the module, its versions and, when it failed, the reason.
/// </summary>
internal static class StartupUpdateReport
{
    public const string Title = "Module updates at start-up";

    /// <summary>One line per result, in the order they settled.</summary>
    public static IReadOnlyList<string> ComposeLines(IEnumerable<StagedUpdateResult> results)
        => results.Select(r => $"{Label(r.Outcome)}: {r.Message}").ToList();

    /// <summary>"2 applied, 1 rolled back": a count per outcome, in <see cref="StagedUpdateOutcome"/> order.</summary>
    public static string Summary(IEnumerable<StagedUpdateResult> results)
        => string.Join(", ", results
            .GroupBy(r => r.Outcome)
            .OrderBy(g => g.Key)
            .Select(g => $"{g.Count()} {Label(g.Key).ToLowerInvariant()}"));

    /// <summary>
    /// How the block ends (TASK-394): Failed, which opens the window, unless every update applied; otherwise a toast.
    /// </summary>
    public static Output.CommandEnd EndOf(IEnumerable<StagedUpdateResult> results)
        => results.All(r => r.Outcome == StagedUpdateOutcome.Applied) ? Output.CommandEnd.Succeeded : Output.CommandEnd.Failed;

    /// <summary>
    /// The updates still pending when the report is written: a start-up step they needed failed, so they
    /// were neither kept nor rolled back. Their journals stay, and the next start rolls them back.
    /// </summary>
    public static IEnumerable<StagedUpdateResult> Unconfirmed(IEnumerable<UpdateStaging.ApplyTransaction> pending)
        => pending.Select(t => new StagedUpdateResult(t.Guid, StagedUpdateOutcome.Skipped,
            $"{t.Description} was not confirmed in this start (a start-up step failed); the next start rolls it back."))
            .ToList();

    private static string Label(StagedUpdateOutcome outcome) => outcome switch
    {
        StagedUpdateOutcome.Applied => "Applied",
        StagedUpdateOutcome.Quarantined => "Quarantined",
        StagedUpdateOutcome.RolledBack => "Rolled back",
        _ => "Not finished",
    };
}
