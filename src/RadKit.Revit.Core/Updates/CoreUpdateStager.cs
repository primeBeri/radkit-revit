using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// Stages a Core update from a downloaded release bundle (UP-06, TASK-095): extracts ONLY the
/// running year's <c>Contents/{year}/</c> payload from <c>RADkit.bundle-{version}.zip</c> into
/// the staging area's <c>core\</c> directory. The bootstrap applies it at the next Revit start.
/// Validation happens twice by design — richly here (clear exception back to the command) and
/// minimally again in the bootstrap (disk content can rot between sessions). Since TASK-164 it never stages a Core
/// that is not the version the bundle is named for, is not newer than the running Core, or needs a newer Bootstrap
/// than the running one. Revit-free (headless-tested in <c>CoreUpdateStagerTests</c>, <c>CoreSelfUpdateTests</c>).
/// </summary>
internal static class CoreUpdateStager
{
    /// <summary>True when a Core update is staged and pending the next restart.</summary>
    public static bool HasStagedCore(string stagingRoot)
        => Directory.Exists(CoreStagingLayout.StagedCoreDirFor(stagingRoot));

    /// <summary>
    /// The staged Core's version (its informational version, the one <c>CoreVersionInfo</c> reports, read from
    /// metadata as the Bootstrap reads it), or null when nothing usable is staged. The staged assembly is never loaded.
    /// </summary>
    public static SemVersion? ReadStagedVersion(string stagingRoot)
    {
        var coreDll = Path.Combine(CoreStagingLayout.StagedCoreDirFor(stagingRoot), CoreStagingLayout.CoreAssemblyFileName);
        try
        {
            if (!File.Exists(coreDll))
                return null;
            return SemVersion.TryParse(AssemblyMetadataText.ReadInformationalVersion(coreDll), out var version)
                ? version
                : null;
        }
        catch (Exception)
        {
            return null; // unreadable: treated as nothing staged; the bootstrap re-validates it anyway
        }
    }

    /// <summary>The version of the Bootstrap that started this Core, found by name among the loaded assemblies (never an
    /// AssemblyRef: Core must not bind the Bootstrap); null when none is loaded, and then the Bootstrap checks at apply.</summary>
    public static Version? RunningBootstrapVersion()
        => AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetName())
            .FirstOrDefault(name => name.Name == "RadKit.Revit.Bootstrap")?.Version;

    /// <summary>
    /// Extracts the year's payload from the bundle zip into <c>{stagingRoot}\core</c> (replacing
    /// any previously staged core). Throws <see cref="InvalidOperationException"/> naming the
    /// problem when the bundle carries no payload for the year, the payload is not a plausible
    /// Core (missing Core dll / RevitAPI reference year mismatch), its Core is not
    /// <paramref name="expectedVersion"/> (the bundle's name) or not newer than <paramref name="runningCore"/>, or it
    /// needs a newer Bootstrap than <paramref name="runningBootstrap"/> (null: not checked here).
    /// </summary>
    public static void StageFromBundleZip(Stream bundleZip, string stagingRoot, int revitYear,
        SemVersion expectedVersion, SemVersion runningCore, Version? runningBootstrap)
        => StageFromBundleZip(bundleZip, stagingRoot, revitYear, expectedVersion, runningCore, runningBootstrap,
            UpdateStaging.DefaultLockWait);

    /// <summary>As the public overload, waiting at most <paramref name="lockWait"/> for another same-year Revit to finish
    /// with the staging root (TASK-172): the Bootstrap reads what this writes. <paramref name="limits"/> bounds the
    /// extraction (TASK-264); null is <see cref="ZipExtractionLimits.Default"/>.</summary>
    internal static void StageFromBundleZip(Stream bundleZip, string stagingRoot, int revitYear,
        SemVersion expectedVersion, SemVersion runningCore, Version? runningBootstrap, TimeSpan lockWait,
        ZipExtractionLimits? limits = null)
    {
        using var held = StagingLock.TryAcquire(stagingRoot, lockWait)
            ?? throw new StagingBusyException($"another Revit {revitYear} is applying or settling updates, so the Core update was not " +
                "staged. Try again shortly; if it keeps happening, close the other Revit.");
        Directory.CreateDirectory(stagingRoot);
        var tmp = Path.Combine(stagingRoot, $".tmp-core-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        try
        {
            // The payload is Contents/{year}/, bare or under one leading folder (CoreBundleAssetName's one rule).
            var extracted = 0;
            long extractedBytes = 0;
            limits ??= ZipExtractionLimits.Default;

            Directory.CreateDirectory(tmp);
            using (var archive = new ZipArchive(bundleZip, ZipArchiveMode.Read, leaveOpen: true))
            {
                BoundedZipExtraction.CheckEntryCount(archive, limits);
                foreach (var entry in archive.Entries)
                {
                    if (!CoreBundleAssetName.TryGetPayloadEntry(entry.FullName, out var year, out var relative) || year != revitYear)
                        continue;

                    // Zip-slip guard — same shared helper as every manifest-supplied path.
                    var target = PathContainment.ResolveContained(tmp, relative, "staged core entry");
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    extractedBytes = BoundedZipExtraction.ExtractEntry(entry, target, extractedBytes, limits);
                    extracted++;
                }
            }

            if (extracted == 0)
            {
                RecordUnsupported(stagingRoot, expectedVersion, runningCore);
                throw new InvalidOperationException(
                    $"the bundle contains no Contents/{revitYear}/ payload — it does not support Revit {revitYear}.");
            }

            var coreDll = Path.Combine(tmp, CoreStagingLayout.CoreAssemblyFileName);
            if (!File.Exists(coreDll))
                throw new InvalidOperationException("the bundle's payload is missing RadKit.Revit.Core.dll.");
            if (!CoreStagingLayout.RevitApiReferenceMatchesYear(coreDll, revitYear))
                throw new InvalidOperationException(
                    $"the bundle's Core does not target Revit {revitYear} (RevitAPI reference mismatch).");
            if (RefusalReason(coreDll, expectedVersion, runningCore, runningBootstrap) is { } refused)
                throw new InvalidOperationException(refused);

            var stagedDir = CoreStagingLayout.StagedCoreDirFor(stagingRoot);
            CoreUpdateHistory.ForgetStaged(stagingRoot); // before the old payload goes: never a record without its payload
            if (Directory.Exists(stagedDir))
                Directory.Delete(stagedDir, recursive: true);
            Directory.Move(tmp, stagedDir);
            RecordStaged(stagingRoot, expectedVersion);
        }
        catch
        {
            try
            {
                if (Directory.Exists(tmp))
                    Directory.Delete(tmp, recursive: true);
            }
            catch
            {
                // best effort — .tmp-* leftovers are swept by the module reconciler
            }
            throw;
        }
    }

    /// <summary>Records the staged version, so the next start can tell whether it installed and started (TASK-255). The
    /// Core is staged by now: a record that cannot be written costs only that memory, so it never fails the staging.</summary>
    private static void RecordStaged(string stagingRoot, SemVersion version)
    {
        try
        {
            CoreUpdateHistory.RecordStaged(stagingRoot, version);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Warning(ex, "Could not record the staged RAD·kit Core {Version}; if it does not start, it may be offered again",
                version);
        }
    }

    /// <summary>Remembers that this version has no payload for the year, so the next check does not offer it (TASK-245).
    /// The refusal is what the user needs: a record that cannot be written costs only that memory.</summary>
    private static void RecordUnsupported(string stagingRoot, SemVersion version, SemVersion runningCore)
    {
        try
        {
            CoreUpdateHistory.RecordUnsupported(stagingRoot, version, runningCore);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Serilog.Log.Warning(ex, "Could not record that RAD·kit Core {Version} has no payload for this year; it may be offered again",
                version);
        }
    }

    /// <summary>Why the extracted Core must not be staged (TASK-164 AC#1, AC#7); null when it may be. Metadata only.</summary>
    private static string? RefusalReason(string coreDll, SemVersion expected, SemVersion running, Version? bootstrap)
    {
        string? informational, declaredFloor;
        try
        {
            informational = AssemblyMetadataText.ReadInformationalVersion(coreDll);
            declaredFloor = BootstrapFloor.ReadDeclared(coreDll);
        }
        catch (Exception ex) when (ex is BadImageFormatException or InvalidOperationException or IOException)
        {
            return $"the bundle's Core is not a readable assembly ({ex.Message}).";
        }

        if (!SemVersion.TryParse(informational, out var actual) || actual is null)
            return "the bundle's Core has no readable version.";
        if (!actual.Equals(expected))
            return $"the bundle's Core is {actual}, but the bundle is named for {expected}.";
        if (actual <= running)
            return $"the bundle's Core {actual} is not newer than the running Core {running}; RAD·kit never installs an older or equal Core.";
        if (bootstrap is not null && BootstrapFloor.Problem(bootstrap, declaredFloor) is { } floor)
            return floor + ".";
        return null;
    }
}
