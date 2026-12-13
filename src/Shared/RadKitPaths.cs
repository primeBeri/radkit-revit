using System;
using System.Globalization;
using System.IO;

// LINKED SOURCE (TASK-180): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core, as CoreStagingLayout is.
// Core must not bind a Bootstrap type (TASK-165, BootstrapContractTests), so each assembly has its own copy and the
// namespace follows the assembly. Every value is user state, and the staging root is frozen for 1.x.
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Updates;
#endif

/// <summary>
/// Every year-scoped path, built in one place (TASK-180): side-by-side Revit years must never share state, and two
/// hand-built copies of one path can drift apart silently. A null year (in practice a headless test) uses the
/// un-scoped root, never a guessed year. System.IO only: the Bootstrap builds the staging root before anything
/// updatable loads.
/// </summary>
internal sealed class RadKitPaths
{
    /// <summary>
    /// The root of every shadow copy, whatever the year: <c>%TEMP%\RadKit\ShadowCopy</c> under the user's TEMP, the same
    /// in every Revit session, so start-up <c>CleanStale</c> finds the copies earlier sessions left (TASK-233).
    /// </summary>
    public static string ShadowCopyBase => Path.Combine(UserTemp(Path.GetTempPath()), "RadKit", "ShadowCopy");

    /// <summary>
    /// The user's TEMP for <paramref name="tempPath"/>: Revit runs each session with its own TEMP, <c>%TEMP%\{guid}\</c>,
    /// which it never deletes, so a GUID-named last folder is dropped. Any other path is returned as it is, without a
    /// trailing separator (TASK-233).
    /// </summary>
    public static string UserTemp(string tempPath)
    {
        if (Path.GetPathRoot(tempPath) == tempPath)
            return tempPath;
        var trimmed = tempPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return Guid.TryParse(Path.GetFileName(trimmed), out _) && Path.GetDirectoryName(trimmed) is { Length: > 0 } parent
            ? parent
            : trimmed;
    }

    private readonly int? _year;

    public RadKitPaths(int? year) => _year = year;

    /// <summary><c>%APPDATA%\RadKit\Revit\{year}</c>; with no year, <c>%APPDATA%\RadKit\Revit</c>.</summary>
    public string Root
    {
        get
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadKit", "Revit");
            return _year is int year ? Path.Combine(root, year.ToString(CultureInfo.InvariantCulture)) : root;
        }
    }

    /// <summary>The staging root (staged modules and Core, the Bootstrap's log and status): frozen for 1.x.</summary>
    public string Staging => Path.Combine(Root, "Staging");

    /// <summary>The update check's cache (GitHub release lists and their ETags).</summary>
    public string UpdateCache => Path.Combine(Root, "UpdateCache");

    /// <summary>The crash-on-load markers (TASK-178), one per module call in progress:
    /// <c>%LOCALAPPDATA%\RadKit\Revit\{year}\Loading</c>, never roaming, since a process id means nothing on another
    /// machine; null with no year, when none are written.</summary>
    public string? LoadMarkers => _year is int year
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RadKit", "Revit",
            year.ToString(CultureInfo.InvariantCulture), "Loading")
        : null;

    /// <summary>The disabled-modules list; null with no year, when disables are kept in memory only (TASK-111).</summary>
    public string? DisabledModulesFile => _year is null ? null : Path.Combine(Root, "disabled-modules.txt");

    /// <summary>This year's shadow copies, <c>%TEMP%\RadKit\ShadowCopy\{year}</c>; with no year, its own
    /// <c>unknown-year</c> folder, which the start-up sweep never touches.</summary>
    public string ShadowCopy => Path.Combine(
        ShadowCopyBase, _year is int year ? year.ToString(CultureInfo.InvariantCulture) : "unknown-year");
}
