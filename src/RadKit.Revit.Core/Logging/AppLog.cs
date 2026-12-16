using System;
using System.IO;
using RadKit.Revit.Core.Config;
using Serilog;
using Serilog.Events;

namespace RadKit.Revit.Core.Logging;

/// <summary>
/// Configures and tears down the Serilog global logger for Core infrastructure.
/// All Core classes use <see cref="Serilog.Log"/> directly; this class wires up sinks
/// from <see cref="CoreConfig"/> so callers don't need to know about configuration.
/// </summary>
internal static class AppLog
{
    private static OpenedFileRecorder? _recorder;

    /// <summary>
    /// The file this Revit writes (TASK-100): <c>radkit-{year}-{yyyyMMdd}.log</c>, or its <c>_NNN</c> roll when another
    /// Revit of the same year holds the day's file. Null when <see cref="CoreConfig.LogToFile"/> is false, the sink could
    /// not be created, or nothing has been written yet.
    /// </summary>
    internal static string? CurrentLogFile => _recorder?.Path;

    /// <summary>The folder the log file goes in; null when there is no file sink.</summary>
    internal static string? CurrentLogDirectory { get; private set; }

    /// <summary>
    /// Configures <see cref="Log.Logger"/> from config. Call once in App.OnStartup()
    /// immediately after config load — before any module or ribbon work.
    /// Always activates the Debug sink (VS Output / DebugView).
    /// Activates the rolling-file sink when <see cref="CoreConfig.LogToFile"/> is true.
    /// </summary>
    /// <param name="config">The loaded config (or its defaults).</param>
    /// <param name="session">Which Revit, Core and process: on every event, in the file name's year, and in the first line.</param>
    internal static void Initialize(CoreConfig config, LogSessionInfo session)
    {
        var level = config.DeveloperMode
            ? LogEventLevel.Verbose
            : LogEventLevel.Information;

        var logConfig = new LoggerConfiguration()
            .MinimumLevel.Is(level)
            .Enrich.FromLogContext()
            .WriteTo.Debug(
                outputTemplate: "[RadKit] [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.Sink(new OutputWindowSink());
        logConfig = LogSession.Enrich(logConfig, session);

        if (config.LogToFile && !string.IsNullOrWhiteSpace(config.LogDirectory))
        {
            try
            {
                Directory.CreateDirectory(config.LogDirectory);
                var recorder = new OpenedFileRecorder();
                logConfig = LogSession.WriteToFile(logConfig, config.LogDirectory, session.RevitYear, recorder,
                    "{Timestamp:HH:mm:ss.fff} [{Level:u3}] [{ModuleId}] [{CommandName}] " +
                    "[user:{User}] [doc:{Document}]\n  {Message:lj}{NewLine}{Exception}");
                _recorder = recorder;
                CurrentLogDirectory = config.LogDirectory;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[RadKit] AppLog: could not create file sink at '{config.LogDirectory}': {ex.Message}");
            }
        }

        Log.Logger = logConfig.CreateLogger();

        LogSession.WriteSessionLine(Log.Logger, session);
        Log.Information(
            "RAD·kit logging initialised. Level={Level}, LogToFile={LogToFile}, LogDir={LogDir}",
            level, config.LogToFile, config.LogDirectory);

        if (CurrentLogDirectory is { } directory)
        {
            try
            {
                LogSession.SweepOldStyleFiles(directory, DateTime.UtcNow); // TASK-317
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Could not tidy the old-style log files in {LogDir}", directory);
            }
        }
    }

    /// <summary>Flushes buffered log entries and closes the logger. Call from App.OnShutdown().</summary>
    internal static void Flush()
    {
        Log.Information("RAD·kit shutting down.");
        Log.CloseAndFlush();
    }
}
