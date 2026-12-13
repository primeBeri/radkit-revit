using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using RadKit.Revit.Core.Versioning;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Load-time compatibility gate for a module's declared environment requirements
/// (TASK-079 / MV-05: <c>min-revit-version</c> / <c>max-revit-version</c>;
/// TASK-062 / MV-06: <c>min-core-version</c>). Called by <c>ModuleLoader.LoadModule</c>
/// immediately after <see cref="ModuleManifest.Validate"/> and before any file I/O or assembly
/// load, so an incompatible module lands in <c>ModuleState.Error</c> with a message naming both
/// sides instead of failing later as an opaque <c>MissingMethodException</c> inside a command
/// (the ALC whitelist transparently rebinds RevitAPI across versions — see
/// <c>plans/route-to-v1/03-multi-version-and-deployment.md</c>).
/// <para><b>Keep this type free of <c>Autodesk.Revit.*</c> / <c>System.Windows.*</c></b> — it is
/// unit-tested in the headless suite (<c>ModuleCompatibilityGateTests</c>). The running Revit
/// year is therefore a parameter, never derived here from a Revit application object.</para>
/// </summary>
internal static class ModuleCompatibilityGate
{
    /// <summary>
    /// Checks the manifest's compatibility declarations against the running environment.
    /// Returns one message per violated gate; an empty list when the module is compatible.
    /// <paramref name="runningRevitYear"/> is null when the host version is unknown (headless
    /// tests, or an unparseable VersionNumber) — the Revit-year checks are skipped in that case
    /// rather than failing modules on missing information.
    /// </summary>
    public static IReadOnlyList<string> Check(ModuleManifest manifest, int? runningRevitYear, SemVersion coreVersion)
    {
        var errors = new List<string>();

        if (runningRevitYear is int year)
        {
            // MinRevitVersion defaults to 0 when the field is omitted — 0 means "no lower bound".
            if (manifest.MinRevitVersion > 0 && year < manifest.MinRevitVersion)
                errors.Add(
                    $"Module requires Revit {manifest.MinRevitVersion} or newer ('min-revit-version'); " +
                    $"running Revit is {year}.");

            if (manifest.MaxRevitVersion is int max && year > max)
                errors.Add(
                    $"Module supports Revit up to {max} ('max-revit-version'); " +
                    $"running Revit is {year}.");
        }

        if (!string.IsNullOrWhiteSpace(manifest.MinCoreVersion))
        {
            // A compatibility gate that cannot be read must not be silently ignored (the field's
            // documented hard-fail contract, TASK-061/062) — malformed is an error, not a skip.
            if (!SemVersion.TryParse(manifest.MinCoreVersion, out var minCore))
                errors.Add(
                    $"'min-core-version' is not a valid semantic version (got '{manifest.MinCoreVersion}') — " +
                    "expected major[.minor[.patch]][-prerelease], e.g. \"0.9.0\".");
            else if (coreVersion < minCore!)
                errors.Add(
                    $"Module requires RAD·kit Core {minCore} or newer ('min-core-version'); " +
                    $"installed Core is {coreVersion}.");
        }

        return errors;
    }

    /// <summary>
    /// TASK-127: checks the RevitAPI version the module assembly was <b>compiled against</b>, which
    /// <c>min-revit-version</c> only claims — a 2026 build hand-copied into the 2025 Modules folder
    /// passes the manifest gate when one manifest covers both years. Reads the AssemblyRef table
    /// with <see cref="System.Reflection.Metadata"/> (no load, nothing locked or pinned) and requires
    /// the RevitAPI major to equal <c>runningRevitYear - 2000</c>, as <c>pack-bundle.ps1</c> does for Core.
    /// Returns the error, or null when compatible <i>or not checkable</i>: an unknown year, a module
    /// with no RevitAPI reference (year-agnostic), or a missing/unreadable file — activation reports
    /// those with its own message, which a year error here would only obscure.
    /// </summary>
    public static string? CheckRevitApiReference(string assemblyPath, int? runningRevitYear)
    {
        if (runningRevitYear is not int year)
            return null;

        var referenced = ReadReference(assemblyPath, "RevitAPI");
        if (referenced is null || referenced.Major == year - 2000)
            return null;

        return $"Module assembly '{Path.GetFileName(assemblyPath)}' is built against RevitAPI {referenced} " +
               $"(Revit {2000 + referenced.Major}); running Revit is {year}. " +
               $"Install the module's Revit {year} build.";
    }

    /// <summary>The <c>RadKit.Revit.SDK</c> version Core loaded, which every module binds to through the Default ALC.</summary>
    public static System.Version LoadedSdkVersion { get; } = typeof(ModuleManifest).Assembly.GetName().Version!;

    private const string SdkAssemblyName = "RadKit.Revit.SDK";

    /// <summary>
    /// Both checks on the assembly a module was compiled into, RevitAPI first (<see cref="CheckRevitApiReference"/>,
    /// <see cref="CheckSdkReference"/>): the first error, or null. <c>ModuleLoader.LoadModule</c> and the updater's
    /// <c>CheckInstallable</c> both call this, so load and stage apply the same rules.
    /// </summary>
    public static string? CheckAssemblyReferences(string assemblyPath, int? runningRevitYear, System.Version coreSdk)
        => CheckRevitApiReference(assemblyPath, runningRevitYear) ?? CheckSdkReference(assemblyPath, coreSdk);

    /// <summary>
    /// TASK-125: checks the <c>RadKit.Revit.SDK</c> version the module assembly was <b>compiled against</b>. Modules bind
    /// the SDK through Core's Default ALC, which refuses a reference to a higher version than the copy Core loaded, so
    /// a module built on a newer SDK would fail late and opaquely at activation. The SDK's AssemblyVersion is
    /// <c>{major}.{minor}.0.0</c> (docs/conventions/versioning.md), so this compares minors. Metadata-only, like
    /// <see cref="CheckRevitApiReference"/>. Returns the error, or null when compatible or not checkable: an equal or
    /// lower reference (the binder takes Core's copy), no SDK reference, or a missing/unreadable file.
    /// An older <i>major</i> passes too: a module built on SDK 0.9.1 must load on RAD·kit 1.0 (TASK-131 AC#5), and
    /// keeping an older module's members is the API freeze's job (V1-27, compatibility.md), not this gate's.
    /// </summary>
    public static string? CheckSdkReference(string assemblyPath, System.Version coreSdk)
    {
        var referenced = ReadReference(assemblyPath, SdkAssemblyName);
        if (referenced is null || referenced <= coreSdk)
            return null;

        var core = coreSdk.ToString(2);
        return $"Module assembly '{Path.GetFileName(assemblyPath)}' is built against {SdkAssemblyName} " +
               $"{referenced.ToString(2)}; this RAD·kit has SDK {core}. " +
               $"Install a build of the module for RAD·kit {core}, or update RAD·kit.";
    }

    /// <summary>
    /// TASK-125's backstop: when activation fails because <c>RadKit.Revit.SDK</c> would not bind (a
    /// <see cref="FileLoadException"/> or <see cref="FileNotFoundException"/> naming it, directly or as an inner
    /// exception), the whole Error message, naming the SDK and both versions where known; for any other failure, null.
    /// A newer (or unstated) version is an incompatibility, prefixed as the metadata gate's is; the same or an older
    /// one that did not load is a missing or unreachable file, reported as such.
    /// Catches what the metadata gate cannot see, such as a private dependency built on a newer SDK.
    /// </summary>
    public static string? DescribeSdkBindFailure(Exception failure, System.Version coreSdk)
    {
        for (var e = failure; e is not null; e = e.InnerException)
        {
            var fileName = e switch
            {
                FileLoadException load => load.FileName,
                FileNotFoundException missing => missing.FileName,
                _ => null,
            };
            if (fileName is null)
                continue;

            System.Reflection.AssemblyName name;
            try
            {
                name = new System.Reflection.AssemblyName(fileName);
            }
            catch (Exception ex) when (ex is ArgumentException or FileLoadException)
            {
                continue;
            }
            if (!string.Equals(name.Name, SdkAssemblyName, StringComparison.OrdinalIgnoreCase))
                continue;

            var core = coreSdk.ToString(2);
            var needed = name.Version;
            var sdk = needed is null ? SdkAssemblyName : $"{SdkAssemblyName} {needed.ToString(2)}";
            var detail = e.Message.TrimEnd();
            if (needed is not null && needed <= coreSdk)
                return $"{sdk} could not be loaded; this RAD·kit has SDK {core}. ({detail})";
            return $"Incompatible module: the module needs {sdk}, which did not load; this RAD·kit has SDK {core}. " +
                   $"Install a build of the module for RAD·kit {core}, or update RAD·kit. ({detail})";
        }
        return null;
    }

    /// <summary>The version of the assembly reference named <paramref name="name"/>, or null when there is none or
    /// the file cannot be read as an assembly (activation reports that with its own message).</summary>
    private static System.Version? ReadReference(string assemblyPath, string name)
    {
        try
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            if (!pe.HasMetadata)
                return null;
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.AssemblyReferences)
            {
                var reference = metadata.GetAssemblyReference(handle);
                if (metadata.StringComparer.Equals(reference.Name, name))
                    return reference.Version;
            }
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or BadImageFormatException or InvalidOperationException)
        {
            return null;
        }
    }
}
