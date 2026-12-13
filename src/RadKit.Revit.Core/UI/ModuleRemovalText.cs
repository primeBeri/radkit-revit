using RadKit.Revit.Core.Updates;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// What Module Management's Remove says (TASK-171): the confirmation and the result line, without WPF, so headless tests
/// cover them. Names no <c>System.Windows</c> type: it must stay loadable in the headless test process.
/// </summary>
internal static class ModuleRemovalText
{
    public const string Title = "Remove module";

    /// <summary>The confirmation's check box (AC#3): the data directory is shared by every Revit year.</summary>
    public const string DeleteDataOption = "Also delete its settings, which every Revit year shares";

    public static string Question(string module, int? year)
        => year is int y ? $"Remove {module} from Revit {y}?" : $"Remove {module}?";

    public static string Explanation(int? year)
        => $"Its folder leaves {(year is int y ? $"Revit {y}'s" : "this")} modules folder now, and is deleted when Revit next " +
           "starts. Its buttons are hidden now; restart Revit to free their place on the ribbon. " +
           "Other Revit years keep their own copy.";

    /// <summary>The Output line: the outcome, then what happened to the settings when the module was removed (or will be).
    /// <paramref name="dataDirectory"/> is null when its settings were not its own to offer (a duplicate, or no manifest).</summary>
    public static string Result(string module, RemovalResult result, bool deleteDataRequested, string? dataProblem,
        string? dataDirectory)
    {
        if (result.Outcome == RemovalOutcome.Refused)
            return $"{module}: not removed: {result.Message}";
        if (dataDirectory is null)
            return $"{module}: {result.Message}";
        var settings = !deleteDataRequested
            ? $"Its settings stay in {dataDirectory}, shared by every Revit year."
            : dataProblem is null ? "Its settings were deleted." : $"Its settings: {dataProblem}";
        return $"{module}: {result.Message} {settings}";
    }
}
