using System;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;
using Serilog.Core;
using Serilog.Events;

namespace RadKit.Revit.Core.Logging;

/// <summary>
/// Serilog <see cref="ILogEventSink"/> that routes each emitted event into the
/// <see cref="OutputState.LogEntries"/> ring buffer, which the
/// <see cref="UI.OutputWindow"/> Log pane displays in real time.
/// </summary>
/// <remarks>
/// Registered unconditionally in <see cref="AppLog.Initialize"/> alongside the Debug
/// and rolling-file sinks.  The global minimum level set in <c>AppLog</c>
/// (<c>Verbose</c> in developer mode, <c>Information</c> otherwise) governs which
/// events reach this sink — no additional gating is applied here.
///
/// <b>Property extraction:</b>
/// <list type="bullet">
///   <item><c>"ModuleId"</c> — baked into events emitted via
///     <see cref="SerilogLogger"/> through <c>ForContext("ModuleId", …)</c>.
///     Falls back to <c>"Core"</c> for framework-level events that originate from the
///     global <c>Log.*</c> methods without a per-module logger.</item>
///   <item><c>"CommandName"</c> — pushed by <c>RadKitCommandProxy</c> via
///     <c>LogContext.PushProperty</c> for the duration of a command execution.
///     Falls back to <c>""</c> outside that scope.</item>
/// </list>
/// Both properties flow from Serilog's <c>LogContext</c> enricher registered in
/// <c>AppLog.Initialize</c> (<c>.Enrich.FromLogContext()</c>).
///
/// <b>Level mapping:</b> <see cref="LogEventLevel"/> and <see cref="RadKitLogLevel"/>
/// share identical ordinal values 0–5, so the cast
/// <c>(RadKitLogLevel)(int)logEvent.Level</c> is exact.
///
/// <b>Error safety:</b> <see cref="Emit"/> swallows all exceptions so a transient UI
/// or dispatcher problem never propagates into the Serilog pipeline and breaks caller
/// code. <see cref="OutputState.AppendLog"/> already tolerates a null
/// <c>Application.Current</c> (before the WPF Application is up), so AC #5 is met
/// without additional guarding here.
/// </remarks>
internal sealed class OutputWindowSink : ILogEventSink
{
    private readonly OutputState _state;

    /// <summary>Writes to the session's <see cref="OutputState.Instance"/>.</summary>
    public OutputWindowSink() : this(OutputState.Instance) { }

    /// <summary>Writes to <paramref name="state"/>: the seam a headless test uses (TASK-198).</summary>
    internal OutputWindowSink(OutputState state) => _state = state;

    /// <inheritdoc />
    public void Emit(LogEvent logEvent)
    {
        try
        {
            var moduleId = ReadStringProperty(logEvent, "ModuleId", "Core");
            var commandName = ReadStringProperty(logEvent, "CommandName", string.Empty);
            var level = (RadKitLogLevel)(int)logEvent.Level;
            var message = logEvent.RenderMessage();

            // Append the exception on a second line so errors are self-contained in the pane.
            if (logEvent.Exception is not null)
                message += Environment.NewLine + logEvent.Exception.ToString();

            _state.AppendLog(
                new LogEntry(logEvent.Timestamp, level, moduleId, commandName, message));
        }
        catch
        {
            // Swallow — a sink must never raise into the caller's logging call.
        }
    }

    // -----------------------------------------------------------------------
    // Helpers
    // -----------------------------------------------------------------------

    /// <summary>
    /// Extracts a non-empty string <see cref="ScalarValue"/> from
    /// <paramref name="logEvent"/>'s properties; returns <paramref name="fallback"/>
    /// when the property is absent, non-scalar, or an empty string.
    /// </summary>
    private static string ReadStringProperty(LogEvent logEvent, string name, string fallback)
    {
        if (logEvent.Properties.TryGetValue(name, out var prop)
            && prop is ScalarValue { Value: string s }
            && !string.IsNullOrEmpty(s))
            return s;

        return fallback;
    }
}
