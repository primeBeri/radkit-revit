using System;
using RadKit.Revit.SDK;
using Serilog;
using Serilog.Events;

namespace RadKit.Revit.Core.Logging;

/// <summary>
/// Concrete <see cref="IRadKitLogger"/> implementation backed by a Serilog child logger
/// scoped to a single module via <c>Log.Logger.ForContext("ModuleId", moduleId)</c>.
///
/// The <c>ModuleId</c> property is baked in at construction time — every log event from
/// this instance carries it automatically with zero per-call overhead.
///
/// <c>Trace</c> maps to Serilog's <c>Verbose</c> level (Serilog has no Trace level).
/// All other method names are 1:1 with Serilog (<c>Debug</c>, <c>Warning</c>, etc.).
///
/// The <c>minimumLevel</c> parameter is stored and checked before delegating to <c>_log</c>
/// so per-module level restriction works even when the global logger level is less restrictive.
/// A module CANNOT log more verbosely than the global level (that would require a sub-logger
/// pipeline, which is out of scope for Phase 5).
/// </summary>
internal sealed class SerilogLogger : IRadKitLogger
{
    private readonly ILogger _log;
    private readonly LogEventLevel _minimumLevel;

    /// <summary>
    /// Constructs a module-scoped logger.
    /// </summary>
    /// <param name="moduleId">The module's human-readable id (e.g., <c>"rad.architecture.roomsync"</c>).
    /// Attached as <c>ModuleId</c> to every log event.</param>
    /// <param name="minimumLevel">Minimum level to log. Events below this level are discarded
    /// before reaching Serilog, enabling per-module level control.</param>
    internal SerilogLogger(string moduleId, LogEventLevel minimumLevel)
        : this(Log.Logger.ForContext("ModuleId", moduleId), minimumLevel) { }

    /// <summary>Writes to <paramref name="log"/>: the seam a test uses instead of the global <see cref="Log.Logger"/>.</summary>
    internal SerilogLogger(ILogger log, LogEventLevel minimumLevel)
    {
        _log = log;
        _minimumLevel = minimumLevel;
    }

    /// <inheritdoc/>
    public bool IsEnabled(RadKitLogLevel level)
    {
        // RadKitLogLevel and LogEventLevel share their values (Verbose 0 … Fatal 5). The module's level only narrows
        // Serilog's own, so both must pass.
        var serilogLevel = (LogEventLevel)(int)level;
        return _minimumLevel <= serilogLevel && _log.IsEnabled(serilogLevel);
    }

    /// <inheritdoc/>
    public void Warning(Exception ex, string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Warning)
            _log.Warning(ex, message, args);
    }

    // IRadKitLogger.Trace → Serilog.Verbose (Serilog's lowest level is Verbose, not Trace)
    public void Trace(string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Verbose)
            _log.Verbose(message, args);
    }

    public void Debug(string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Debug)
            _log.Debug(message, args);
    }

    public void Info(string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Information)
            _log.Information(message, args);
    }

    public void Warning(string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Warning)
            _log.Warning(message, args);
    }

    public void Error(string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Error)
            _log.Error(message, args);
    }

    public void Error(Exception ex, string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Error)
            _log.Error(ex, message, args);
    }

    public void Fatal(string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Fatal)
            _log.Fatal(message, args);
    }

    public void Fatal(Exception ex, string message, params object[] args)
    {
        if (_minimumLevel <= LogEventLevel.Fatal)
            _log.Fatal(ex, message, args);
    }
}
