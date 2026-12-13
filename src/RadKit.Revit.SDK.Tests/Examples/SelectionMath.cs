using System.Collections.Generic;

namespace RadKit.Revit.SDK.Tests.Examples;

/// <summary>
/// Worked example of a command's <b>functional core</b> — the kind of pure logic a module author
/// extracts out of the imperative shell so it can be unit-tested headless.
/// </summary>
/// <remarks>
/// This type references <b>no</b> Revit types: it takes plain <see cref="long"/> id values (which the
/// shell projects from <c>IRevitCommandContext.SelectedIds</c> via <c>ElementId.Value</c>) and returns
/// a POCO. Because there are no native-backed Revit objects in its signature, it runs in the headless
/// xUnit process with no running Revit and no <c>StaFact</c>. The matching imperative shell lives in a
/// real command's <c>Run</c> override — see <c>docs/conventions/command-authoring.md</c>.
/// </remarks>
internal static class SelectionMath
{
    /// <summary>Summarises a snapshot of selected element id values.</summary>
    /// <param name="selectedIds">The selected id values (e.g. projected from <c>ElementId.Value</c>).</param>
    public static SelectionSummary Summarise(IReadOnlyList<long> selectedIds)
    {
        var seen = new HashSet<long>();
        var duplicates = 0;
        foreach (var id in selectedIds)
        {
            if (!seen.Add(id))
                duplicates++;
        }

        return new SelectionSummary(
            Total: selectedIds.Count,
            Distinct: seen.Count,
            DuplicateCount: duplicates);
    }
}

/// <summary>Pure result of <see cref="SelectionMath.Summarise"/> — a POCO, safe to assert on headless.</summary>
/// <param name="Total">Number of ids supplied (including duplicates).</param>
/// <param name="Distinct">Number of distinct ids.</param>
/// <param name="DuplicateCount">How many supplied ids were repeats of an earlier id.</param>
internal readonly record struct SelectionSummary(int Total, int Distinct, int DuplicateCount);
