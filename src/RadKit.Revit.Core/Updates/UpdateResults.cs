using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>What happened to one item the user selected in the Updates window (TASK-160 AC#4).</summary>
internal enum UpdateItemOutcome
{
    Updated,
    StagedForRestart,
    RolledBack,
    NotApplied,
    Failed,

    /// <summary>Install from file applied the installed version again (TASK-278).</summary>
    Reinstalled,

    /// <summary>Install from file applied an older version (TASK-278).</summary>
    Downgraded,
}

/// <summary>One item's result: the window's result row and the Output line say the same (<see cref="Line"/>).</summary>
internal sealed record UpdateItemResult(string Name, UpdateItemOutcome Outcome, string Detail)
{
    public string Label => UpdateResults.LabelOf(Outcome);

    public string Line => $"{Name}: {Label} — {Detail}";
}

/// <summary>
/// Builds the results of an Update Modules run. Revit-free, so the mapping and the wording are headless-tested
/// (<c>UpdateResultsTests</c>); the apply loop that calls it is Revit-bound.
/// </summary>
internal static class UpdateResults
{
    /// <summary>A module's update, as the loader reported it; its sentence is the detail.</summary>
    public static UpdateItemResult Module(string id, ModuleLoader.ModuleUpdateOutcome outcome, string message) =>
        new(id, outcome switch
        {
            ModuleLoader.ModuleUpdateOutcome.Updated => UpdateItemOutcome.Updated,
            ModuleLoader.ModuleUpdateOutcome.StagedForRestart => UpdateItemOutcome.StagedForRestart,
            ModuleLoader.ModuleUpdateOutcome.RolledBack => UpdateItemOutcome.RolledBack,
            ModuleLoader.ModuleUpdateOutcome.Failed => UpdateItemOutcome.Failed,
            _ => UpdateItemOutcome.NotApplied,
        }, message);

    public static UpdateItemResult CoreStaged(SemVersion version) =>
        new(UpdatePlanner.CoreName, UpdateItemOutcome.StagedForRestart,
            $"{UpdatePlanner.CoreName} {version} is installed at the next Revit start.");

    /// <summary>An item whose download or staging threw: nothing of it was installed.</summary>
    public static UpdateItemResult Failed(string name, string reason) =>
        new(name, UpdateItemOutcome.Failed, $"{reason.TrimEnd()} The installed version is untouched.");

    /// <summary>
    /// The downloaded zip is another module under the offered id (TASK-173): named with its source, which a GitHub entry
    /// could not be checked against before download. <paramref name="recorded"/>: the download was recorded, so later
    /// checks drop it while this module is installed (TASK-289).
    /// </summary>
    public static UpdateItemResult IdentityConflict(string id, string sourceName, Guid declared, bool recorded = false) =>
        Failed(id, $"{sourceName} offers a different module under the id '{id}' (its module.huml declares GUID " +
                   $"{declared:D}). Rename one of the two modules, or remove that module from {sourceName}." +
                   (recorded ? " That download is not offered again here while this module is installed." : ""));

    /// <summary>Items the run stopped before reaching (another Revit of this year took the staging root).</summary>
    public static IReadOnlyList<UpdateItemResult> NotReached(IEnumerable<string> names, string reason) =>
        names.Select(name => new UpdateItemResult(name, UpdateItemOutcome.NotApplied, $"left as it is: {reason}")).ToList();

    /// <summary>The Output block's closing line: each outcome counted, in a fixed order.</summary>
    public static string Summary(IReadOnlyList<UpdateItemResult> results)
    {
        var parts = Enum.GetValues<UpdateItemOutcome>()
            .Select(outcome => (Count: results.Count(r => r.Outcome == outcome), Label: LabelOf(outcome).ToLowerInvariant()))
            .Where(p => p.Count > 0)
            .Select(p => $"{p.Count} {p.Label}")
            .ToList();
        return parts.Count == 0 ? "Nothing was applied" : string.Join(", ", parts);
    }

    /// <summary>
    /// How the run's Output block ends (TASK-394): Failed, which opens the window, when an item was rolled back, not
    /// applied or failed; otherwise a toast.
    /// </summary>
    public static Output.CommandEnd EndOf(IReadOnlyList<UpdateItemResult> results)
        => results.Any(r => r.Outcome is UpdateItemOutcome.RolledBack or UpdateItemOutcome.NotApplied or UpdateItemOutcome.Failed)
            ? Output.CommandEnd.Failed
            : Output.CommandEnd.Succeeded;

    public static string LabelOf(UpdateItemOutcome outcome) => outcome switch
    {
        UpdateItemOutcome.Updated => "Updated",
        UpdateItemOutcome.StagedForRestart => "Staged for restart",
        UpdateItemOutcome.RolledBack => "Rolled back",
        UpdateItemOutcome.NotApplied => "Not applied",
        UpdateItemOutcome.Reinstalled => "Reinstalled",
        UpdateItemOutcome.Downgraded => "Downgraded",
        _ => "Failed",
    };
}
