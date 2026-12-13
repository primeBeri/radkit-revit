using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Immutable model for a single Log-pane row.
/// Written by the Serilog <c>OutputWindowSink</c> (TASK-1.3) and consumed by
/// <see cref="UI.OutputWindow"/>.
/// </summary>
/// <param name="Timestamp">
/// When the event was emitted. <see cref="DateTimeOffset"/> used throughout RadKit
/// (per coding conventions) — preserves UTC offset for cross-timezone clarity.
/// </param>
/// <param name="Level">
/// Severity level; mirrors <c>Serilog.LogEventLevel</c> integer values 0–5 so
/// Core can cast directly: <c>(LogEventLevel)(int)entry.Level</c>.
/// </param>
/// <param name="ModuleId">
/// Module that emitted the event (e.g. <c>acme.roomsync</c>).
/// <c>Core</c> for framework-level log events.
/// </param>
/// <param name="CommandName">
/// Command context set by <c>RadKitCommandProxy</c> via Serilog's <c>LogContext</c>.
/// Empty string for log events emitted outside a command execution.
/// </param>
/// <param name="Message">
/// Fully-rendered, template-substituted message text produced by Serilog.
/// </param>
internal sealed record LogEntry(
    DateTimeOffset Timestamp,
    RadKitLogLevel Level,
    string ModuleId,
    string CommandName,
    string Message);
