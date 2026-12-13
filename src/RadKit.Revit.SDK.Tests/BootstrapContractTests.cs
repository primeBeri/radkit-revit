using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using RadKit.Revit.Bootstrap;
using Xunit;
using BootLayout = RadKit.Revit.Bootstrap.CoreStagingLayout;
using CoreLayout = RadKit.Revit.Core.Updates.CoreStagingLayout;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins the Bootstrap-to-Core contract (TASK-165, V1-44). The Bootstrap is never replaced by a Core
/// self-update, so a 1.x Core must keep working on the Bootstrap that installed it: every value here is
/// frozen for 1.x, and Core must not bind any Bootstrap type.
/// </summary>
public class BootstrapContractTests
{
    /// <summary>The built Core assembly; read as metadata only (loading <c>App</c> would need RevitAPIUI).</summary>
    private static string CoreDllPath => typeof(RadKit.Revit.Core.Loader.ModuleLoader).Assembly.Location;

    private static string[] AssemblyReferenceNames(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        return metadata.AssemblyReferences
            .Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name))
            .ToArray();
    }

    [Fact]
    public void StagingLayout_NamesAreFrozen_InBothCopies()
    {
        Assert.Equal(
            new[] { "core", "core.apply", "quarantine", "bootstrap.log", "RadKit.Revit.Core.dll" },
            new[] { BootLayout.StagedCoreDirName, BootLayout.ApplyDirName, BootLayout.QuarantineDirName,
                BootLayout.BootstrapLogFileName, BootLayout.CoreAssemblyFileName });
        Assert.Equal(
            new[] { "core", "core.apply", "quarantine", "bootstrap.log", "RadKit.Revit.Core.dll" },
            new[] { CoreLayout.StagedCoreDirName, CoreLayout.ApplyDirName, CoreLayout.QuarantineDirName,
                CoreLayout.BootstrapLogFileName, CoreLayout.CoreAssemblyFileName });
    }

    [Fact]
    public void JournalSteps_AreFrozen()
    {
        // A 1.x Bootstrap recovers an interrupted apply by these exact words.
        Assert.Equal(new[] { "begin", "backup-done", "copy-done", "start-failed", "confirmed" },
            new[] { BootLayout.JournalStepBegin, BootLayout.JournalStepBackupDone, BootLayout.JournalStepCopyDone,
                BootLayout.JournalStepStartFailed, BootLayout.JournalStepConfirmed });
        Assert.Equal("step=", BootLayout.JournalLinePrefix);
        Assert.Equal("applied=", BootLayout.JournalAppliedPrefix); // TASK-262: the version the apply installed
        Assert.Equal("bootstrap=", BootLayout.JournalBootstrapPrefix); // TASK-262: the Bootstrap that wrote the journal
        Assert.Equal(new[] { "journal.txt", "backup" }, new[] { BootLayout.JournalFileName, BootLayout.BackupDirName });
    }

    [Fact]
    public void OwnedFileManifest_NameAndJournalLine_AreFrozen()
    {
        // TASK-117: a 1.0 Bootstrap reads this name in the install directory and in every later Core's payload, and the
        // dev deploy (TASK-112) writes the same file. Renaming it strands every install's list.
        Assert.Equal("RadKit.deployed-files.txt", BootLayout.OwnedFilesManifestName);
        Assert.Equal("RadKit.deployed-files.txt", CoreLayout.OwnedFilesManifestName);
        Assert.Equal("delete=", BootLayout.JournalDeletePrefix);
    }

    [Fact]
    public void StatusFile_NameAndLineFormat_AreFrozen()
    {
        // TASK-164: a later Core shows what a 1.0 Bootstrap wrote, so it must keep reading this name and this line.
        Assert.Equal("bootstrap.status", RadKit.Revit.Bootstrap.BootstrapStatus.FileName);
        Assert.Equal("bootstrap.status", RadKit.Revit.Core.Updates.BootstrapStatus.FileName);
        var outcome = Assert.Single(RadKit.Revit.Core.Updates.BootstrapStatus.Parse(
            new[] { "2026-12-09T10:00:00.0000000+00:00\twarning\tRAD·kit Core 1.0.1 did not start, so 1.0.0 was restored." }));
        Assert.True(outcome.IsWarning);
        Assert.Equal("RAD·kit Core 1.0.1 did not start, so 1.0.0 was restored.", outcome.Text);
    }

    [Theory]
    [InlineData(2025)]
    [InlineData(2026)]
    [InlineData(2027)]
    [InlineData(null)]
    public void StagingRoot_IsTheSamePath_InCoreAndBootstrap(int? year)
    {
        var root = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "RadKit", "Revit");
        var expected = year is int y ? Path.Combine(root, y.ToString(), "Staging") : Path.Combine(root, "Staging");

        Assert.Equal(expected, BootLayout.StagingRootFor(year));
        Assert.Equal(expected, CoreLayout.StagingRootFor(year));
        Assert.Equal(expected, RadKit.Revit.Core.Updates.UpdateStaging.DefaultRootFor(year));
        Assert.Equal(expected, CoreStagedUpdate.DefaultStagingRootFor(year));
    }

    [Fact]
    public void EntryType_IsRadKitRevitCoreApp_AndCoreDefinesIt()
    {
        Assert.Equal("RadKit.Revit.Core.App", CoreHandOff.EntryTypeName);
        Assert.Equal("RadKit.Revit.Core.dll", Path.GetFileName(CoreDllPath));

        // Read from metadata, so a rename of App fails here (loading App would need RevitAPIUI).
        using var stream = File.OpenRead(CoreDllPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        Assert.True(metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Any(t =>
                metadata.GetString(t.Namespace) == "RadKit.Revit.Core" && metadata.GetString(t.Name) == "App"),
            "RadKit.Revit.Core.dll no longer defines RadKit.Revit.Core.App, the type every 1.x Bootstrap " +
            "creates at start-up. Renaming or moving it breaks start-up after a Core self-update (TASK-165).");
    }

    [Fact]
    public void Core_DeclaresAMinimumBootstrapVersion_ItsOwnBootstrapMeets()
    {
        var declared = BootstrapFloor.ReadDeclared(CoreDllPath);
        var bootstrap = typeof(CoreStagedUpdate).Assembly.GetName().Version!;

        Assert.Equal("0.9.1", declared);
        Assert.True(BootstrapFloor.Problem(bootstrap, declared) is null,
            $"Core declares {BootLayout.MinBootstrapVersionKey} = {declared}, above the Bootstrap it ships with " +
            $"({bootstrap}): every install of this release would quarantine its own Core update.");
    }

    [Fact]
    public void BootstrapAssemblyVersion_CarriesThePatch()
    {
        var assembly = typeof(CoreStagedUpdate).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var release = informational.Split('+', '-')[0];               // 1.0.0-rc.1+sha -> 1.0.0
        var version = assembly.GetName().Version!;

        Assert.True($"{version.Major}.{version.Minor}.{version.Build}" == release,
            $"The Bootstrap's AssemblyVersion is {version}, its release {release}. BootstrapFloor compares a staged " +
            "Core's RadKit.MinBootstrapVersion with the Bootstrap's AssemblyVersion, so it must carry major.minor.patch: " +
            "do not pin it as the SDK's is (TASK-165).");
    }

    [Fact]
    public void Core_DoesNotBindTheBootstrapAssembly()
    {
        Assert.False(AssemblyReferenceNames(CoreDllPath).Contains("RadKit.Revit.Bootstrap"),
            "RadKit.Revit.Core.dll references RadKit.Revit.Bootstrap. A Core self-update never replaces the " +
            "Bootstrap, so a newer Core calling a Bootstrap member that an older Bootstrap lacks fails with " +
            "MissingMethodException at start-up. Put code both need in src/Shared (linked source, compiled into " +
            "each assembly) instead of calling the Bootstrap's types (TASK-165 AC#6).");
    }
}
