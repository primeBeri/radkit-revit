using System;
using System.IO;
using RadKit.Revit.Core.Loader;
using Xunit;

[assembly: AssemblyFixture(typeof(RadKit.Revit.SDK.Tests.TestShadowCopySweep))]

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-208: tests that load a module through <see cref="ModuleLoader"/> without a Revit year write shadow copies to
/// the un-scoped root, which production <c>CleanStale</c> never sweeps by design. This assembly fixture removes them
/// once, after the whole run, so no test class has to track its own copies.
/// </summary>
/// <remarks>
/// Each process copies into its own folder under that root (TASK-172), and several test runs share it: CI runs its
/// three year-jobs at once on one machine. So ownership is decided by process, as production's <c>CleanStale</c>
/// decides it: this process's folder, and the folder of a process that has ended, are swept; a running process's never
/// is (TASK-320: sweeping by creation time deleted a later-started run's fresh copies, and its next load failed).
/// </remarks>
public sealed class TestShadowCopySweep : IDisposable
{
    private static readonly string[] TestIdPrefixes = { "radkit.test.", "rad.test." };
    private static readonly TimeSpan QuietBeforeSweep = TimeSpan.FromHours(1);

    public void Dispose() =>
        SweepRoot(ShadowCopyHelper.RootFor(null), Environment.ProcessId, ShadowCopyHelper.ProcessIsRunning, DateTime.UtcNow);

    /// <summary>
    /// Sweeps the test copies in <paramref name="root"/>'s process folders that are <paramref name="ownProcessId"/>'s or
    /// belong to a process <paramref name="ownerIsRunning"/> says has ended, and removes such a folder once it is empty.
    /// Another process's folder must also have had nothing written to it for <see cref="QuietBeforeSweep"/>, so a
    /// misjudged liveness check can never cost a live run its copies. A folder whose name is no process id is left alone.
    /// </summary>
    internal static void SweepRoot(string root, int ownProcessId, Func<int, DateTime, bool> ownerIsRunning, DateTime nowUtc)
    {
        if (!Directory.Exists(root))
            return;
        foreach (var processFolder in Directory.EnumerateDirectories(root))
        {
            if (!int.TryParse(Path.GetFileName(processFolder), out var pid))
                continue;
            if (pid != ownProcessId
                && (Directory.GetLastWriteTimeUtc(processFolder) > nowUtc - QuietBeforeSweep
                    || ownerIsRunning(pid, Directory.GetCreationTimeUtc(processFolder))))
                continue; // another run, still going or only just ended: its copies may be loading now
            Sweep(processFolder);
            try
            {
                if (!Directory.EnumerateFileSystemEntries(processFolder).Any())
                    Directory.Delete(processFolder);
            }
            catch (IOException) { /* a copy is still loaded */ }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Deletes each test-module copy (id prefix <c>radkit.test.</c> or <c>rad.test.</c>) in one process folder; a
    /// production module's copy is kept, and one still locked by a pinned ALC is skipped. Returns the number deleted.
    /// </summary>
    internal static int Sweep(string processFolder)
    {
        if (!Directory.Exists(processFolder))
            return 0;
        var removed = 0;
        foreach (var dir in Directory.EnumerateDirectories(processFolder))
        {
            var name = Path.GetFileName(dir);
            if (!Array.Exists(TestIdPrefixes, p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                continue;
            try
            {
                Directory.Delete(dir, recursive: true);
                removed++;
            }
            catch (IOException) { /* still loaded */ }
            catch (UnauthorizedAccessException) { /* still loaded */ }
        }
        return removed;
    }
}
