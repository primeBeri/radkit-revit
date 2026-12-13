using System.Reflection;

namespace RadKit.Revit.Core.Versioning;

/// <summary>
/// Surfaces RAD·kit Core's own version as a <see cref="SemVersion"/> (TASK-078 / MV-04) — the
/// "installed side" of every compatibility comparison: the <c>min-core-version</c> load gate
/// (TASK-062), the About dialog, and the RV1-F updater's "is remote newer?" check.
/// <para>
/// The value comes from the central <c>&lt;Version&gt;</c> in <c>Directory.Build.props</c> via the
/// assembly's <see cref="AssemblyInformationalVersionAttribute"/> (which preserves any prerelease
/// tag; the .NET SDK's SourceLink <c>+sha</c> suffix is build metadata and is stripped by
/// <see cref="SemVersion.TryParse"/>), falling back to the four-part <see cref="AssemblyName"/>
/// version if the informational string is ever absent or unparseable.
/// </para>
/// <para><b>Keep this type free of <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c></b> — it is
/// unit-tested in the headless suite (<c>CoreVersionInfoTests</c>).</para>
/// </summary>
internal static class CoreVersionInfo
{
    /// <summary>The running Core's semantic version.</summary>
    public static SemVersion Current { get; } = ReadFromAssembly();

    private static SemVersion ReadFromAssembly()
    {
        var assembly = typeof(CoreVersionInfo).Assembly;

        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (SemVersion.TryParse(informational, out var parsed))
            return parsed!;

        var assemblyVersion = assembly.GetName().Version;
        return assemblyVersion is null
            ? SemVersion.Parse("0.0.0")
            : SemVersion.Parse($"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}");
    }
}
