using System;

namespace RadKit.Revit.SDK;

/// <summary>
/// Structured logger for RAD·kit modules.
/// Uses Serilog-style named-parameter message templates: <c>"Processing {RoomId} in {DocumentName}"</c>.
/// The implementation (provided by Core) writes to a rolling daily log file.
/// </summary>
public interface IRadKitLogger
{
    /// <summary>Logs a Trace-level message. Use for fine-grained diagnostic tracing.</summary>
    void Trace(string message, params object[] args);

    /// <summary>Logs a Debug-level message. Use for development-time diagnostic information.</summary>
    void Debug(string message, params object[] args);

    /// <summary>Logs an Info-level message. Use for normal operational events.</summary>
    void Info(string message, params object[] args);

    /// <summary>Logs a Warning-level message. Use for recoverable unexpected conditions.</summary>
    void Warning(string message, params object[] args);

    /// <summary>Logs an Error-level message. Use for failures that affect a single operation.</summary>
    void Error(string message, params object[] args);

    /// <summary>Logs an Error-level message with an associated exception.</summary>
    void Error(Exception ex, string message, params object[] args);

    /// <summary>Logs a Fatal-level message. Use for unrecoverable failures requiring module shutdown.</summary>
    void Fatal(string message, params object[] args);

    /// <summary>Logs a Fatal-level message with an associated exception.</summary>
    void Fatal(Exception ex, string message, params object[] args);

    /// <summary>
    /// Logs a warning with the exception that caused it: something went wrong, but the module carries on.
    /// </summary>
    /// <param name="ex">The exception. Pass it here rather than putting its message in <paramref name="message"/>:
    /// a message holding braces breaks a template, and the stack trace is kept.</param>
    /// <param name="message">A message template, as for the other members.</param>
    /// <param name="args">The template's property values.</param>
    /// <remarks>
    /// A default interface member (TASK-186), so a logger built against an older SDK keeps loading. The default
    /// adds the exception's type and message to the template as two more properties and calls
    /// <see cref="Warning(string, object[])"/>; RAD·kit's loggers override it and keep the whole exception.
    /// </remarks>
    void Warning(Exception ex, string message, params object[] args)
        => Warning(message + " ({ExceptionType}: {ExceptionMessage})",
            [.. args ?? [], ex?.GetType().Name ?? string.Empty, ex?.Message ?? string.Empty]);

    /// <summary>
    /// Returns whether an entry at <paramref name="level"/> would be written, so a caller can skip building an
    /// expensive argument: <c>if (log.IsEnabled(RadKitLogLevel.Debug)) log.Debug("{Dump}", Describe(model));</c>
    /// </summary>
    /// <remarks>A default interface member (TASK-186); the default is <see langword="true"/>.</remarks>
    bool IsEnabled(RadKitLogLevel level) => true;
}
