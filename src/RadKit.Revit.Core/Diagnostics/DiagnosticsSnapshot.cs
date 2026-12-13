using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Diagnostics;

/// <summary>
/// One section of a <see cref="DiagnosticsSnapshot"/>: its value, or why it could not be collected (TASK-039 AC#5).
/// </summary>
internal readonly record struct Part<T>(T? Value, string? Unavailable) where T : class
{
    public static Part<T> Of(T value) => new(value, null);

    public static Part<T> Failed(string reason) => new(null, reason);
}

/// <summary>
/// What Copy Diagnostics reports (TASK-039), collected once and formatted by <see cref="DiagnosticsReport.Format"/>.
/// Revit-free, so the report is tested headless: the Revit version arrives as text.
/// </summary>
internal sealed record DiagnosticsSnapshot(
    DateTimeOffset TakenAt,
    Part<EnvironmentInfo> Environment,
    Part<IReadOnlyList<ModuleLine>> Modules,
    Part<IReadOnlyList<PoolUse>> ProxyPools,
    Part<IReadOnlyList<UnloadOutcome>> Unloads,
    Part<IReadOnlyList<LogLine>> RecentProblems,
    Part<BootstrapLogTail> BootstrapLog);

/// <summary>
/// Versions, the running year, RAD·kit's folders and the configured sources (name and type only). The values that come
/// from config.huml are null when it did not load: the versions are still reported, which support needs first.
/// </summary>
internal sealed record EnvironmentInfo(
    string CoreVersion,
    string? BootstrapVersion,
    string RevitVersion,
    string DotNetVersion,
    int? RevitYear,
    string ConfigPath,
    string MachineConfigPath,
    bool MachineConfigPresent,
    string? UpdatePolicy,
    string? ModulesDirectory,
    string StagingDirectory,
    string? LogDirectory,
    string? CurrentLogFile,
    string DataDirectory,
    IReadOnlyList<SourceLine>? Sources);

/// <summary>A configured update source: never its repository or share path, which may be private.</summary>
internal sealed record SourceLine(string Name, string Type);

/// <summary>One module record. A module whose module.huml did not read is named by its folder.</summary>
internal sealed record ModuleLine(string Id, Guid? Guid, string? Version, ModuleState State, string? ErrorMessage)
{
    public static ModuleLine From(ModuleRecordState record) => record.Manifest is { } manifest
        ? new ModuleLine(manifest.Id, manifest.Guid, manifest.Version, record.State, record.ErrorMessage)
        : new ModuleLine(record.IdOrFolder, null, null, record.State, record.ErrorMessage);
}

/// <summary>A proxy-slot pool's use: slots taken, its size, and buttons turned away because it was full.</summary>
internal sealed record PoolUse(string Name, int Used, int Capacity, int Refused);

/// <summary>
/// An unload's outcome: the module's code was collected, or it stayed loaded past the wait. <paramref name="FailedLoad"/>:
/// the release of a load that failed, whose code is expected to stay loaded when the module threw (loader.md).
/// </summary>
internal sealed record UnloadOutcome(DateTimeOffset At, string ModuleId, bool Collected, bool FailedLoad = false);

/// <summary>A Warning or Error log entry.</summary>
internal sealed record LogLine(DateTimeOffset At, RadKitLogLevel Level, string Source, string Message)
{
    /// <summary>The last <paramref name="count"/> Warning-or-worse entries, oldest first, with each update source's location
    /// replaced by <paramref name="redaction"/> (TASK-328).</summary>
    public static IReadOnlyList<LogLine> RecentProblems(IEnumerable<LogEntry> entries, int count,
        SourceRedaction? redaction = null) => entries
        .Where(e => e.Level >= RadKitLogLevel.Warning)
        .Select(e => new LogLine(e.Timestamp, e.Level, Redact(redaction, e.ModuleId), Redact(redaction, e.Message)))
        .TakeLast(count)
        .ToList();

    private static string Redact(SourceRedaction? redaction, string text) => redaction?.Apply(text) ?? text;
}

/// <summary>The end of the Bootstrap's <c>bootstrap.log</c>, whose every line is a Core apply, restore or quarantine event.</summary>
internal sealed record BootstrapLogTail(string Path, IReadOnlyList<string> LastLines)
{
    /// <summary>The last <paramref name="count"/> lines of <paramref name="path"/>; none when the file does not exist.</summary>
    public static BootstrapLogTail Read(string path, int count) => new(path,
        System.IO.File.Exists(path) ? System.IO.File.ReadLines(path).TakeLast(count).ToList() : []);
}
