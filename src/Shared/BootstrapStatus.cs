using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

// LINKED SOURCE (TASK-164): compiled into BOTH RadKit.Revit.Bootstrap and RadKit.Revit.Core, one copy each; the
// namespace follows the assembly (see CoreStagingLayout). The file name and the line format are frozen for 1.x: a
// later Core reads what a 1.0 Bootstrap writes (BootstrapContractTests).
#if RADKIT_BOOTSTRAP
namespace RadKit.Revit.Bootstrap;
#else
namespace RadKit.Revit.Core.Updates;
#endif

/// <summary>One outcome of the Bootstrap's work at a start, written for the user.</summary>
internal sealed record BootstrapOutcome(bool IsWarning, string Text);

/// <summary>
/// The Bootstrap's outcomes for Core to show (TASK-164 AC#4): what happened to a staged Core update at a start, in
/// <c>Staging\bootstrap.status</c>, one line each: <c>{ISO 8601 time}\t{info|warning}\t{text}</c>. The Bootstrap
/// appends; Core claims them once at its start and shows them in the Output window. <c>bootstrap.log</c> stays the
/// detailed record; this file holds only what the user is shown. Revit-free.
/// </summary>
internal static class BootstrapStatus
{
    /// <summary>The status file in the staging root.</summary>
    public const string FileName = "bootstrap.status";

    /// <summary>A claim in progress is the file renamed to <c>bootstrap.status.{pid}.claimed</c>.</summary>
    private const string ClaimedSuffix = ".claimed";

    private const string Info = "info";
    private const string Warning = "warning";

    /// <summary>Appends one outcome, on one line (tabs and line breaks become spaces). Never throws.</summary>
    public static void Append(string stagingRoot, bool warning, string text)
    {
        try
        {
            var oneLine = string.Join(" ", text.Split(new[] { '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
            Directory.CreateDirectory(stagingRoot);
            File.AppendAllLines(Path.Combine(stagingRoot, FileName), new[]
            {
                string.Join("\t", DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture), warning ? Warning : Info, oneLine),
            });
        }
        catch
        {
            // Showing an outcome must never break a start; bootstrap.log has it too.
        }
    }

    /// <summary>
    /// The outcomes appended since the last claim, removed as they are read, so each is shown once: the file is first
    /// renamed to a name of this process's, so of two same-year Revits starting together only one claims it. A claim
    /// left by a process that ended before reading it is read first, so a crash loses nothing. None when there is no
    /// file. Never throws.
    /// </summary>
    public static IReadOnlyList<BootstrapOutcome> Claim(string stagingRoot)
    {
        var path = Path.Combine(stagingRoot, FileName);
        var outcomes = new List<BootstrapOutcome>();
        try
        {
            if (!Directory.Exists(stagingRoot))
                return outcomes;
            foreach (var leftover in Directory.EnumerateFiles(stagingRoot, FileName + ".*" + ClaimedSuffix).Where(IsFromAnEndedProcess).ToList())
                outcomes.AddRange(ReadAndDelete(leftover));

            if (File.Exists(path))
            {
                var claimed = path + "." + Environment.ProcessId + ClaimedSuffix;
                File.Move(path, claimed, overwrite: true);
                outcomes.AddRange(ReadAndDelete(claimed));
            }
        }
        catch
        {
            // Whatever was read is still shown; the rest stays for the next start.
        }
        return outcomes;
    }

    private static IEnumerable<BootstrapOutcome> ReadAndDelete(string file)
    {
        var read = Parse(File.ReadAllLines(file));
        File.Delete(file);
        return read;
    }

    /// <summary>True when the claim's process id (<c>bootstrap.status.{pid}.claimed</c>) names no running process.</summary>
    private static bool IsFromAnEndedProcess(string claimedFile)
    {
        var name = Path.GetFileName(claimedFile);
        var pid = name[(FileName.Length + 1)..^ClaimedSuffix.Length];
        if (!int.TryParse(pid, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id == Environment.ProcessId)
            return false;
        try
        {
            using var process = Process.GetProcessById(id);
            return process.HasExited;
        }
        catch (ArgumentException)
        {
            return true; // no such process
        }
        catch
        {
            return false; // another user's, or unreadable: leave it
        }
    }

    /// <summary>Reads status lines. A blank line is skipped; a line not in the format is kept whole, as a warning.</summary>
    public static IReadOnlyList<BootstrapOutcome> Parse(IEnumerable<string> lines)
    {
        var outcomes = new List<BootstrapOutcome>();
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            var parts = line.Split('\t', 3);
            outcomes.Add(parts.Length == 3 && parts[1] is Info or Warning
                ? new BootstrapOutcome(parts[1] == Warning, parts[2])
                : new BootstrapOutcome(true, line));
        }
        return outcomes;
    }
}
