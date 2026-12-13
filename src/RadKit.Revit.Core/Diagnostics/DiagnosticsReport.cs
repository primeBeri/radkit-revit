using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Diagnostics;

/// <summary>Formats and saves Copy Diagnostics' report (TASK-039). Pure but for <see cref="Save"/>.</summary>
internal static class DiagnosticsReport
{
    private const string Indent = "  ";

    private const string NotLoaded = "unknown (config.huml did not load)";

    /// <summary>The report as plain text, for the clipboard and the saved file.</summary>
    public static string Format(DiagnosticsSnapshot snapshot)
    {
        var report = new StringBuilder();
        report.AppendLine(CultureInfo.InvariantCulture, $"RAD·kit diagnostics, {Stamp(snapshot.TakenAt)}");

        Section(report, "Environment", snapshot.Environment, (lines, env) =>
        {
            lines.Add($"Core: {env.CoreVersion}");
            lines.Add($"Bootstrap: {env.BootstrapVersion ?? "not loaded"}");
            lines.Add($"Revit: {env.RevitVersion}");
            lines.Add($".NET: {env.DotNetVersion}");
            lines.Add($"Revit year: {env.RevitYear?.ToString(CultureInfo.InvariantCulture) ?? "unknown"}");
            lines.Add($"Config: {env.ConfigPath}");
            lines.Add($"Machine config: {env.MachineConfigPath} ({(env.MachineConfigPresent ? "present" : "absent")})");
            lines.Add($"Update policy: {env.UpdatePolicy ?? NotLoaded}");
            lines.Add($"Modules folder: {env.ModulesDirectory ?? NotLoaded}");
            lines.Add($"Staging folder: {env.StagingDirectory}");
            lines.Add($"Logs folder: {env.LogDirectory ?? NotLoaded}");
            lines.Add($"This Revit's log file: {env.CurrentLogFile ?? "none (logging to a file is off, or nothing was written yet)"}");
            lines.Add($"Data folder: {env.DataDirectory}");
            if (env.Sources is null)
                lines.Add($"Sources: {NotLoaded}");
            else if (env.Sources.Count == 0)
                lines.Add("Sources: none configured");
            else
            {
                lines.Add($"Sources: {env.Sources.Count}");
                lines.AddRange(env.Sources.Select(source =>
                    $"{Indent}{(string.IsNullOrWhiteSpace(source.Name) ? "(unnamed)" : source.Name)} ({source.Type})"));
            }
        });

        Section(report, "Modules", snapshot.Modules, (lines, modules) =>
        {
            int Count(ModuleState state) => modules.Count(m => m.State == state);
            lines.Add($"Modules: {modules.Count} ({Count(ModuleState.Active)} Active, {Count(ModuleState.Error)} Error, " +
                      $"{Count(ModuleState.Disabled)} Disabled)");
            foreach (var module in modules)
            {
                var identity = module.Guid is { } guid
                    ? $"{module.Id} {module.Version} {guid}"
                    : $"{module.Id} (module.huml unread)";
                lines.Add($"{Indent}{identity} {module.State}" + (module.ErrorMessage is { Length: > 0 } error ? $": {error}" : string.Empty));
            }
        });

        Section(report, "Proxy slots", snapshot.ProxyPools, (lines, pools) =>
            lines.AddRange(pools.Select(pool => $"{pool.Name}: {pool.Used}/{pool.Capacity} used" +
                (pool.Refused > 0 ? $", {pool.Refused} refused (disabled placeholders)" : string.Empty))));

        Section(report, "Recent unloads, newest first", snapshot.Unloads, (lines, unloads) =>
        {
            if (unloads.Count == 0)
                lines.Add("No module unloaded this session.");
            lines.AddRange(unloads.Select(u => $"{Stamp(u.At)} {u.ModuleId}: {UnloadText(u)}"));
        });

        Section(report, $"Recent warnings and errors, oldest first (of the Log pane's last {Output.OutputState.MaxLogEntries} entries)",
            snapshot.RecentProblems, (lines, problems) =>
        {
            if (problems.Count == 0)
                lines.Add("None this session.");
            foreach (var problem in problems)
            {
                var messageLines = problem.Message.Replace("\r\n", "\n").Split('\n');
                lines.Add($"{Stamp(problem.At)} [{LevelCode(problem.Level)}] {problem.Source}: {messageLines[0]}");
                lines.AddRange(messageLines.Skip(1).Select(line => Indent + Indent + line.TrimStart()));
            }
        });

        Section(report, "Core updates", snapshot.BootstrapLog, (lines, tail) =>
        {
            if (tail.LastLines.Count == 0)
                lines.Add("No Core update has been applied (no bootstrap.log).");
            else
            {
                lines.Add($"bootstrap.log ({tail.Path}), last lines:");
                lines.AddRange(tail.LastLines.Select(line => Indent + line));
            }
        });

        return report.ToString();
    }

    /// <summary>
    /// Writes <paramref name="report"/> to <c>radkit-diagnostics-{year}-{yyyyMMdd-HHmmss}.txt</c> in
    /// <paramref name="logDirectory"/>, which every year shares, as the log files are named; returns its path.
    /// </summary>
    public static string Save(string report, string logDirectory, int? year, DateTimeOffset now)
    {
        Directory.CreateDirectory(logDirectory);
        var yearPart = year is int y ? $"{y.ToString(CultureInfo.InvariantCulture)}-" : string.Empty;
        var path = Path.Combine(logDirectory,
            $"radkit-diagnostics-{yearPart}{now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.txt");
        File.WriteAllText(path, report);
        return path;
    }

    /// <summary>What Copy Diagnostics tells the user: where the report went, and what failed.</summary>
    public static string Outcome(string? savedTo, string? saveProblem, string? copyProblem)
    {
        var copied = copyProblem is null
            ? "The diagnostics report is on the clipboard."
            : $"The diagnostics report could not be copied to the clipboard ({copyProblem}).";
        var saved = savedTo is not null
            ? $"It is saved to {savedTo}."
            : $"It could not be saved in the logs folder ({saveProblem}).";
        return $"{copied}\n\n{saved}";
    }

    private static void Section<T>(StringBuilder report, string title, Part<T> part, Action<List<string>, T> describe)
        where T : class
    {
        report.AppendLine().AppendLine(CultureInfo.InvariantCulture, $"== {title}");
        var lines = new List<string>();
        if (part.Value is { } value)
            describe(lines, value);
        else
            lines.Add($"unavailable: {part.Unavailable}");
        foreach (var line in lines)
            report.AppendLine(Indent + line);
    }

    private static string UnloadText(UnloadOutcome unload) => (unload.FailedLoad, unload.Collected) switch
    {
        (true, true) => "failed load, released",
        (true, false) => "failed load, left loaded until Revit restarts (expected after a module throws)",
        (false, true) => "collected",
        (false, false) => "timed out, still loaded",
    };

    private static string Stamp(DateTimeOffset at) => at.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);

    private static string LevelCode(RadKitLogLevel level) => level switch
    {
        RadKitLogLevel.Warning => "WRN",
        RadKitLogLevel.Error => "ERR",
        RadKitLogLevel.Fatal => "FTL",
        _ => level.ToString().ToUpperInvariant(),
    };
}

/// <summary>Collects each section so that one that fails is reported as unavailable, never thrown (TASK-039 AC#5).</summary>
internal static class DiagnosticsCollector
{
    public static Part<T> Section<T>(Func<T> collect) where T : class
    {
        try
        {
            return Part<T>.Of(collect());
        }
        catch (Exception ex)
        {
            return Part<T>.Failed($"{ex.GetType().Name}: {ex.Message}");
        }
    }
}
