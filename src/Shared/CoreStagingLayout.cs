using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

// LINKED SOURCE (TASK-165, V1-44): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core.
// A Core self-update never replaces the Bootstrap, so Core must not bind any Bootstrap type: a newer
// Core calling a member an older Bootstrap lacks would fail at start-up (BootstrapContractTests guards
// it). Code both assemblies need lives here instead, one copy per assembly. The namespace follows the
// assembly (RADKIT_BOOTSTRAP is defined by the Bootstrap project), so a project that sees both
// assemblies' internals never meets two types of the same name. Every value is frozen for 1.x.
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Updates;
#endif

/// <summary>
/// The staging-area layout the Bootstrap and Core share: where a staged Core waits, where the
/// Bootstrap's apply works, the journal words, and the year check on a staged Core assembly.
/// Revit-free; frozen for 1.x (BootstrapContractTests).
/// </summary>
internal static class CoreStagingLayout
{
    /// <summary>The staged Core payload, under the staging root, written by Core's stager.</summary>
    public const string StagedCoreDirName = "core";

    /// <summary>The Bootstrap's apply working area (journal and backup). A subdirectory on purpose:
    /// the module reconciler sweeps <c>*.journal</c> files in the staging root.</summary>
    public const string ApplyDirName = "core.apply";

    /// <summary>The apply's journal, in <see cref="ApplyDirName"/>.</summary>
    public const string JournalFileName = "journal.txt";

    /// <summary>The previous Core's files, in <see cref="ApplyDirName"/>, kept until the new Core has started.</summary>
    public const string BackupDirName = "backup";

    /// <summary>Rejected and rolled-back payloads, Core's and modules' alike.</summary>
    public const string QuarantineDirName = "quarantine";

    /// <summary>The Bootstrap's plain-text log in the staging root.</summary>
    public const string BootstrapLogFileName = "bootstrap.log";

    /// <summary>The Core assembly the Bootstrap loads from its own directory.</summary>
    public const string CoreAssemblyFileName = "RadKit.Revit.Core.dll";

    /// <summary>The <c>AssemblyMetadata</c> key by which a Core declares the oldest Bootstrap that can host
    /// it (Core's csproj sets it; the Bootstrap's <c>BootstrapFloor</c> reads it from a staged Core).</summary>
    public const string MinBootstrapVersionKey = "RadKit.MinBootstrapVersion";

    /// <summary>Each journal line is this prefix and a step: <c>step=begin</c>.</summary>
    public const string JournalLinePrefix = "step=";

    /// <summary>A journal line naming a file the apply deletes (TASK-117): this prefix and the bare file name, written
    /// after <c>step=begin</c> and before the file is backed up. Step readers skip these lines.</summary>
    public const string JournalDeletePrefix = "delete=";

    /// <summary>A journal line naming the Core version the apply installs (TASK-262): this prefix and the version, written
    /// after <c>step=begin</c>. Recovery keeps a Core reinstalled by hand since, rather than restoring the backup over it.
    /// Step readers skip these lines.</summary>
    public const string JournalAppliedPrefix = "applied=";

    /// <summary>A journal line naming the Bootstrap that wrote the journal (TASK-262): this prefix and its module version id,
    /// written after <c>step=begin</c>. An update never replaces the Bootstrap and a hand install always does, so another
    /// Bootstrap reading the journal proves RAD·kit was reinstalled since, even at the same version. Step readers skip it.</summary>
    public const string JournalBootstrapPrefix = "bootstrap=";

    /// <summary>The owned-file manifest (TASK-117): the bare names of the files a Core install placed in its directory, one
    /// per line. The build writes it into the bundle's <c>Contents/{year}/</c> and the dev deploy into <c>Addins\{year}\</c>
    /// (TASK-112). The apply deletes a file only when the installed copy lists it and the staged copy does not.</summary>
    public const string OwnedFilesManifestName = "RadKit.deployed-files.txt";

    /// <summary>Journal steps of a Core apply, in the order the apply writes them.</summary>
    public const string JournalStepBegin = "begin";
    public const string JournalStepBackupDone = "backup-done";
    public const string JournalStepCopyDone = "copy-done";
    /// <summary>The updated Core failed to load, or its <c>OnStartup</c> did not succeed (TASK-164): the next start restores
    /// the backup. A <c>copy-done</c> journal still there at the next start (no confirmation) is treated the same.</summary>
    public const string JournalStepStartFailed = "start-failed";
    /// <summary>The updated Core started (TASK-164): written before the backup is deleted, so a clean-up that fails can
    /// never be read as an unconfirmed start. Recovery keeps the new Core and finishes the clean-up.</summary>
    public const string JournalStepConfirmed = "confirmed";

    /// <summary>Year-scoped staging root, <c>%APPDATA%\RadKit\Revit\{year}\Staging</c>; an unknown
    /// year falls back to the legacy un-scoped <c>%APPDATA%\RadKit\Revit\Staging</c>.</summary>
    public static string StagingRootFor(int? revitYear) => new RadKitPaths(revitYear).Staging;

    /// <summary>The staged Core payload directory under <paramref name="stagingRoot"/>.</summary>
    public static string StagedCoreDirFor(string stagingRoot) => Path.Combine(stagingRoot, StagedCoreDirName);

    /// <summary>
    /// True when the assembly at <paramref name="assemblyPath"/> references <c>RevitAPI</c> with major
    /// version <c>revitYear - 2000</c>, read from metadata without loading it: a 2025 Core must never be
    /// applied into a 2026 host or the reverse. False for an unreadable file or no RevitAPI reference.
    /// </summary>
    public static bool RevitApiReferenceMatchesYear(string assemblyPath, int revitYear)
    {
        try
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.AssemblyReferences)
            {
                var reference = metadata.GetAssemblyReference(handle);
                if (metadata.GetString(reference.Name) == "RevitAPI")
                    return 2000 + reference.Version.Major == revitYear;
            }
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
