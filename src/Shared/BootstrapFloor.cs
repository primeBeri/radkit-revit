using System;

// LINKED SOURCE (TASK-164): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core, one copy each; the
// namespace follows the assembly (see CoreStagingLayout). The Bootstrap's copy is frozen for 1.x.
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Updates;
#endif

/// <summary>
/// The minimum Bootstrap a staged Core declares (TASK-165 AC#4): Core carries
/// <c>[assembly: AssemblyMetadata("RadKit.MinBootstrapVersion", "x.y.z")]</c>, raised only when a Core needs
/// something an older Bootstrap does not do. The Bootstrap reads it from the staged assembly's metadata,
/// without loading it, and quarantines a payload it cannot host; Core's stager refuses to stage one the running
/// Bootstrap cannot host (TASK-164 AC#7). Revit-free; frozen for 1.x.
/// </summary>
internal static class BootstrapFloor
{
    /// <summary>
    /// Why a Bootstrap at <paramref name="bootstrap"/> cannot host a Core declaring <paramref name="declared"/>;
    /// null when it can. No declaration means no floor. The declaration must be exactly <c>major.minor.patch</c>
    /// (a value this Bootstrap cannot read is refused: it may name a floor it does not meet). Compared on
    /// major.minor.patch; the revision is ignored.
    /// </summary>
    public static string? Problem(Version bootstrap, string? declared)
    {
        if (declared is null)
            return null;
        if (declared.Split('.').Length != 3 || !Version.TryParse(declared, out var floor))
            return $"the staged Core has an unreadable minimum Bootstrap version '{declared}'";

        var hosting = new Version(bootstrap.Major, bootstrap.Minor, Math.Max(bootstrap.Build, 0));
        return hosting >= floor
            ? null
            : $"the staged Core needs Bootstrap {floor} or later; this Bootstrap is {hosting}. " +
              "Install the new RAD·kit release to update the Bootstrap";
    }

    /// <summary>
    /// The value of the assembly's <c>RadKit.MinBootstrapVersion</c> <c>AssemblyMetadata</c>, read from metadata;
    /// null when it has none. Throws for a file that is not a readable assembly.
    /// </summary>
    public static string? ReadDeclared(string assemblyPath)
        => AssemblyMetadataText.ReadMetadata(assemblyPath, CoreStagingLayout.MinBootstrapVersionKey);
}
