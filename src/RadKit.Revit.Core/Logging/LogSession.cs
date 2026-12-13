using System;
using System.IO;
using System.Text;
using Serilog;
using Serilog.Sinks.File;

namespace RadKit.Revit.Core.Logging;

/// <summary>Who is writing the log: the running Revit and Core, and this process (TASK-100).</summary>
/// <param name="RevitVersion">Revit's version with its update, such as <c>2026.5</c>.</param>
/// <param name="RevitBuild">Revit's build, such as <c>26.5.0.55</c>.</param>
/// <param name="RevitYear">The Revit year, or null when Revit's version could not be read.</param>
/// <param name="CoreVersion">The running RAD·kit Core's version.</param>
/// <param name="ProcessId">This Revit process's id.</param>
internal sealed record LogSessionInfo(string RevitVersion, string RevitBuild, int? RevitYear, string CoreVersion, int ProcessId);

/// <summary>
/// The log file's configuration, Revit-free so the headless tests run it on real file loggers (TASK-231, TASK-100).
/// Every Revit year writes its own daily file, so two years open at once never share one; two sessions of one year
/// still do, and Serilog rolls the second to <c>_001</c>, which only <see cref="OpenedFileRecorder"/> knows.
/// </summary>
internal static class LogSession
{
    /// <summary>
    /// The rolling-file template: <c>radkit-{year}-.log</c>, to which Serilog adds the date (and <c>_NNN</c> when the
    /// day's file is held by another process). <c>radkit-.log</c> when the year is unknown.
    /// </summary>
    public static string FileTemplate(string directory, int? year)
        => Path.Combine(directory, year is null ? "radkit-.log" : $"radkit-{year}-.log");

    /// <summary>Adds the daily file sink for <paramref name="year"/>, telling <paramref name="recorder"/> which file it opens.</summary>
    public static LoggerConfiguration WriteToFile(
        LoggerConfiguration configuration, string directory, int? year, OpenedFileRecorder recorder, string outputTemplate)
        => configuration.WriteTo.File(
            FileTemplate(directory, year),
            rollingInterval: RollingInterval.Day,
            outputTemplate: outputTemplate,
            retainedFileCountLimit: 7,
            flushToDiskInterval: TimeSpan.FromSeconds(2),
            hooks: recorder);

    /// <summary>Puts the Revit year, the process id and the Core version on every event (TASK-100).</summary>
    public static LoggerConfiguration Enrich(LoggerConfiguration configuration, LogSessionInfo session)
        => configuration
            .Enrich.WithProperty("RevitYear", session.RevitYear)
            .Enrich.WithProperty("ProcessId", session.ProcessId)
            .Enrich.WithProperty("CoreVersion", session.CoreVersion);

    /// <summary>The session's first line: which Revit, which Core, which process (TASK-100).</summary>
    public static void WriteSessionLine(ILogger log, LogSessionInfo session)
        => log.Information(
            "RAD·kit session: Revit {RevitVersion} build {RevitBuild} (year {RevitYear}), Core {CoreVersion}, process {ProcessId}",
            session.RevitVersion, session.RevitBuild, session.RevitYear, session.CoreVersion, session.ProcessId);
}

/// <summary>
/// Records the path of the file the rolling sink opened (TASK-100): the day's file, or its <c>_NNN</c> roll when another
/// process holds it. Null until the first write opens one.
/// </summary>
internal sealed class OpenedFileRecorder : FileLifecycleHooks
{
    private volatile string? _path;

    /// <summary>The file this process writes, or null before the first write.</summary>
    public string? Path => _path;

    /// <inheritdoc />
    public override Stream OnFileOpened(string path, Stream underlyingStream, Encoding encoding)
    {
        _path = path;
        return base.OnFileOpened(path, underlyingStream, encoding);
    }
}
