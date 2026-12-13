using System;
using System.IO;
using System.Linq;
using System.Threading;
using RadKit.Revit.Core.Updates;
using Xunit;
using SemVersion = RadKit.Revit.Core.Versioning.SemVersion;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-255: Core remembers a Core version it staged that did not install or start, so the update check stops
/// offering it. The Bootstrap is frozen, so the record is Core's own: what it staged, settled at its next start
/// against what runs and what the Bootstrap left in the staging root.
/// </summary>
public sealed class CoreUpdateHistoryTests : IDisposable
{
    private static readonly SemVersion V1 = SemVersion.Parse("1.0.0");
    private static readonly SemVersion V2 = SemVersion.Parse("2.0.0");
    private static readonly SemVersion V3 = SemVersion.Parse("3.0.0");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "radkit-history-" + Guid.NewGuid().ToString("N"));

    public CoreUpdateHistoryTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(_root))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(_root, recursive: true);
        }
        catch { /* best effort */ }
    }

    private string StagedRecord => Path.Combine(_root, CoreUpdateHistory.StagedFileName);
    private string FailedList => Path.Combine(_root, CoreUpdateHistory.FailedFileName);
    private void StagePayload() => Directory.CreateDirectory(Path.Combine(_root, CoreStagingLayout.StagedCoreDirName));
    private void LeaveApplyFolder() => Directory.CreateDirectory(Path.Combine(_root, CoreStagingLayout.ApplyDirName));

    /// <summary>The remembered failures as "version x count".</summary>
    private string[] Failed(SemVersion running) =>
        CoreUpdateHistory.ReadFailed(_root, running).Select(f => $"{f.Version} x{f.Failures}").ToArray();

    [Fact]
    public void NothingStaged_SettlesNothing()
    {
        Assert.Null(CoreUpdateHistory.Settle(_root, V1));
        Assert.Empty(Failed(V1));
    }

    [Fact]
    public void StagedAndStillThere_IsPending_NotFailed()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        StagePayload(); // the Bootstrap has not applied it yet (deferred by another Revit, say)

        Assert.Null(CoreUpdateHistory.Settle(_root, V1));
        Assert.True(File.Exists(StagedRecord), "a staged Core the Bootstrap has not applied yet must stay recorded");
        Assert.Empty(Failed(V1));
    }

    [Fact]
    public void ApplyFolderLeft_IsPending_NotFailed()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        LeaveApplyFolder(); // the Bootstrap could not read its journal; it settles the apply at a later start

        Assert.Null(CoreUpdateHistory.Settle(_root, V1));
        Assert.True(File.Exists(StagedRecord));
        Assert.Empty(Failed(V1));
    }

    [Fact]
    public void StagedGone_AndAnOlderCoreRuns_IsRememberedAsFailed()
    {
        CoreUpdateHistory.RecordStaged(_root, V2); // applied, did not start, the Bootstrap restored 1.0.0

        Assert.Equal(V2, CoreUpdateHistory.Settle(_root, V1));
        Assert.False(File.Exists(StagedRecord), "a settled record must not be settled again");
        Assert.Equal(new[] { "2.0.0 x1" }, Failed(V1));
        Assert.False(CoreUpdateHistory.ReadFailed(_root, V1).Single().NotOffered, "one failure may not be the version's fault");
    }

    [Fact]
    public void TheFailingStartItself_RunningTheStagedCore_WithTheApplyUnconfirmed_KeepsTheRecord()
    {
        // Core 2.0.0 runs during the start that may yet fail: the Bootstrap confirms or journals start-failed only
        // after Core's OnStartup returns, so the apply folder is still there and the record must survive.
        CoreUpdateHistory.RecordStaged(_root, V2);
        LeaveApplyFolder();

        Assert.Null(CoreUpdateHistory.Settle(_root, V2));
        Assert.True(File.Exists(StagedRecord));

        // The next start runs 1.0.0 again (restored): now it is a failure.
        Directory.Delete(Path.Combine(_root, CoreStagingLayout.ApplyDirName));
        Assert.Equal(V2, CoreUpdateHistory.Settle(_root, V1));
        Assert.Equal(new[] { "2.0.0 x1" }, Failed(V1));
    }

    [Fact]
    public void TheStagedCoreRuns_AndItsStartIsConfirmed_ClearsTheRecord()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);

        Assert.Null(CoreUpdateHistory.Settle(_root, V2));
        Assert.False(File.Exists(StagedRecord));
        Assert.Empty(Failed(V2));
    }

    [Fact]
    public void ANewerCoreRuns_ClearsTheRecord_AndForgetsFailuresAtOrBelowIt()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        Assert.Equal(V2, CoreUpdateHistory.Settle(_root, V1));

        CoreUpdateHistory.RecordStaged(_root, V3); // installed by hand, say
        Assert.Null(CoreUpdateHistory.Settle(_root, V3));
        Assert.False(File.Exists(StagedRecord));
        Assert.Empty(Failed(V3));
        Assert.False(File.Exists(FailedList), "failures at or below the running Core are dropped from the file when it settles");
    }

    [Fact]
    public void TheSameVersionFailingTwice_IsCountedTwice_AndIsThenNotOffered()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        CoreUpdateHistory.Settle(_root, V1);
        CoreUpdateHistory.RecordStaged(_root, SemVersion.Parse("2.0.0+rebuilt"));
        CoreUpdateHistory.Settle(_root, V1);

        Assert.Equal(new[] { "2.0.0 x2" }, Failed(V1));
        Assert.True(CoreUpdateHistory.ReadFailed(_root, V1).Single().NotOffered);
    }

    [Fact]
    public void AFailureThatCannotBeWritten_KeepsTheRecord_SoTheNextStartCountsIt()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        File.WriteAllText(FailedList, string.Empty);
        File.SetAttributes(FailedList, FileAttributes.ReadOnly); // the write fails, as on a sharing violation

        Assert.Null(CoreUpdateHistory.Settle(_root, V1));
        Assert.True(File.Exists(StagedRecord), "the record must outlive a failure that was not written");

        File.SetAttributes(FailedList, FileAttributes.Normal);
        Assert.Equal(V2, CoreUpdateHistory.Settle(_root, V1));
        Assert.Equal(new[] { "2.0.0 x1" }, Failed(V1));
    }

    [Fact]
    public void ForgetStaged_RemovesTheRecord()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        CoreUpdateHistory.ForgetStaged(_root);

        Assert.False(File.Exists(StagedRecord));
        Assert.Null(CoreUpdateHistory.Settle(_root, V1));
    }

    [Fact]
    public void AnUnreadableRecord_IsDropped_AndNothingIsRemembered()
    {
        File.WriteAllText(StagedRecord, "not a version");

        Assert.Null(CoreUpdateHistory.Settle(_root, V1));
        Assert.False(File.Exists(StagedRecord));
        Assert.Empty(Failed(V1));
    }

    [Fact]
    public void AFailedListLineThatIsNotAVersion_IsIgnored()
    {
        File.WriteAllLines(FailedList, new[] { "2.0.0", "garbage", "" });

        Assert.Equal(new[] { "2.0.0 x1" }, Failed(V1));
    }

    [Fact]
    public void WhileAnotherRevitHoldsTheStagingLock_NothingIsSettled_AndTheRecordStaysForTheNextStart()
    {
        CoreUpdateHistory.RecordStaged(_root, V2);
        using var held = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var stagingLock = StagingLock.TryAcquire(_root, TimeSpan.Zero);
            held.Set();
            release.Wait();
        });
        holder.Start();
        held.Wait(TestContext.Current.CancellationToken);
        try
        {
            Assert.Null(CoreUpdateHistory.Settle(_root, V1));
            Assert.True(File.Exists(StagedRecord));
        }
        finally
        {
            release.Set();
            holder.Join();
        }
    }

    [Fact]
    public void NoStagingRoot_ReadsAndSettlesNothing_WithoutThrowing()
    {
        var missing = Path.Combine(_root, "missing");
        Assert.Null(CoreUpdateHistory.Settle(missing, V1));
        Assert.Empty(CoreUpdateHistory.ReadFailed(missing, V1));
    }

    // ------------------------------------------------------------------ TASK-245: a bundle with no payload for the year

    [Fact]
    public void RecordUnsupported_IsNotOfferedAtOnce_AndVersionsAtOrBelowTheRunningCoreAreDropped()
    {
        CoreUpdateHistory.RecordUnsupported(_root, V2, runningCore: V1);
        CoreUpdateHistory.RecordUnsupported(_root, V3, runningCore: V1);
        CoreUpdateHistory.RecordUnsupported(_root, V3, runningCore: V1); // once per version

        var unsupported = CoreUpdateHistory.ReadFailed(_root, V2);

        var only = Assert.Single(unsupported);
        Assert.Equal(V3, only.Version);
        Assert.True(only.NoPayload);
        Assert.True(only.NotOffered);
        Assert.Single(File.ReadAllLines(Path.Combine(_root, CoreUpdateHistory.UnsupportedFileName)), l => l == "3.0.0");
    }

    [Fact]
    public void RecordUnsupported_AndAnInstallFailure_OfTheSameVersion_ReadAsOneEntry()
    {
        File.WriteAllText(FailedList, "2.0.0\n");
        CoreUpdateHistory.RecordUnsupported(_root, V2, runningCore: V1);

        var only = Assert.Single(CoreUpdateHistory.ReadFailed(_root, V1));

        Assert.Equal(1, only.Failures);
        Assert.True(only.NoPayload);
        Assert.True(only.NotOffered);
    }
}
