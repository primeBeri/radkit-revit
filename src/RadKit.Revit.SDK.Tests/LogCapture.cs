using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Captures what Core logs through the static Serilog <see cref="Log"/>. The logger is global, so it is
/// installed once and never swapped: tests run in parallel, and each reads only the events carrying its
/// own <c>Source</c> property value (give every test a unique source name).
/// </summary>
internal static class LogCapture
{
    private static readonly ConcurrentQueue<LogEvent> Events = new();
    private static readonly object Gate = new();
    private static bool _installed;

    public static void Install()
    {
        lock (Gate)
        {
            if (_installed)
                return;
            Log.Logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(new Sink()).CreateLogger();
            _installed = true;
        }
    }

    public static IReadOnlyList<LogEvent> ForSource(string source)
        => Events.Where(e => e.Properties.TryGetValue("Source", out var value)
                             && value is ScalarValue { Value: string name } && name == source)
            .ToList();

    /// <summary>The events whose <paramref name="property"/> is the string <paramref name="value"/> (make it unique per test).</summary>
    public static IReadOnlyList<LogEvent> Matching(string property, string value)
        => Events.Where(e => e.Properties.TryGetValue(property, out var v)
                             && v is ScalarValue { Value: string s } && s == value)
            .ToList();

    private sealed class Sink : ILogEventSink
    {
        public void Emit(LogEvent logEvent) => Events.Enqueue(logEvent);
    }
}
