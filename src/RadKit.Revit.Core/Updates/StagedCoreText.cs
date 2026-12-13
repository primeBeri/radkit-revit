using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// The one sentence saying a Core update waits for the restart (TASK-159 AC#4), shared by About, Update Modules
/// and the planner's note. Revit-free: reads the staging folder and the staged DLL's metadata only.
/// </summary>
internal static class StagedCoreText
{
    public static string ForVersion(SemVersion version)
        => $"{UpdatePlanner.CoreName} {version} is staged; restart Revit to apply it.";

    /// <summary>
    /// The line for the staged Core under <paramref name="stagingRoot"/>, or null when none is staged or the staged
    /// one is not ahead of <paramref name="runningCore"/>. A staged folder whose version cannot be read still says
    /// a Core is staged: the bootstrap decides at the restart.
    /// </summary>
    public static string? Line(string stagingRoot, SemVersion runningCore)
    {
        if (!CoreUpdateStager.HasStagedCore(stagingRoot))
            return null;
        var version = CoreUpdateStager.ReadStagedVersion(stagingRoot);
        if (version is null)
            return $"A {UpdatePlanner.CoreName} update is staged; restart Revit to apply it.";
        return version > runningCore ? ForVersion(version) : null;
    }
}
