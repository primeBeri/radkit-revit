using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Logging;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;
using Serilog;
using Serilog.Context;
using Serilog.Core;
using Serilog.Events;
using Serilog.Parsing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-198 (V1-36): the log path headless: <see cref="SerilogLogger"/>'s per-module level gate, and
/// <see cref="OutputWindowSink"/>'s mapping of a Serilog event into a Log-pane row and the ring. The state is built over
/// N-03's <see cref="IUiDispatcher"/> seam (TASK-158), never the session's <see cref="OutputState.Instance"/>.
/// </summary>
public sealed class LogPathTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    // ---------------------------------------------------------------- OutputWindowSink

    [Fact]
    public void Sink_MapsTheModuleCommandLevelTimeAndRenderedMessage()
    {
        var state = NewState();

        new OutputWindowSink(state).Emit(Event(LogEventLevel.Warning, "Renamed {Count} rooms",
            ("ModuleId", "rad.alpha"), ("CommandName", "Hello"), ("Count", 3)));

        var entry = Assert.Single(state.LogEntries);
        Assert.Equal(Now, entry.Timestamp);
        Assert.Equal(RadKitLogLevel.Warning, entry.Level);
        Assert.Equal("rad.alpha", entry.ModuleId);
        Assert.Equal("Hello", entry.CommandName);
        Assert.Equal("Renamed 3 rooms", entry.Message);
    }

    [Theory]
    [InlineData(null)]  // absent: a Core event, outside any command
    [InlineData(42)]    // not a string
    [InlineData("")]    // empty
    public void Sink_ReadsAMissingOrUnusableModuleAsCore_AndCommandAsNone(object? value)
    {
        var state = NewState();
        var properties = value is null
            ? Array.Empty<(string, object)>()
            : new[] { ("ModuleId", value), ("CommandName", value) };

        new OutputWindowSink(state).Emit(Event(LogEventLevel.Information, "Started", properties));

        var entry = Assert.Single(state.LogEntries);
        Assert.Equal("Core", entry.ModuleId);
        Assert.Equal("", entry.CommandName);
    }

    [Theory]
    [InlineData(LogEventLevel.Verbose, RadKitLogLevel.Verbose)]
    [InlineData(LogEventLevel.Debug, RadKitLogLevel.Debug)]
    [InlineData(LogEventLevel.Information, RadKitLogLevel.Information)]
    [InlineData(LogEventLevel.Warning, RadKitLogLevel.Warning)]
    [InlineData(LogEventLevel.Error, RadKitLogLevel.Error)]
    [InlineData(LogEventLevel.Fatal, RadKitLogLevel.Fatal)]
    public void Sink_MapsEachSerilogLevelToItsRadKitLevel(LogEventLevel serilog, RadKitLogLevel radKit)
    {
        var state = NewState();

        new OutputWindowSink(state).Emit(Event(serilog, "x"));

        Assert.Equal(radKit, Assert.Single(state.LogEntries).Level);
    }

    [Fact]
    public void Sink_PutsTheExceptionOnTheLinesAfterTheMessage()
    {
        var state = NewState();
        var failure = new InvalidOperationException("boom");

        new OutputWindowSink(state).Emit(Event(LogEventLevel.Error, "Export failed", exception: failure));

        Assert.Equal("Export failed" + Environment.NewLine + failure, Assert.Single(state.LogEntries).Message);
    }

    [Fact]
    public void Sink_KeepsTheNewestEntries_UpToTheRingsSize()
    {
        var state = NewState();
        var sink = new OutputWindowSink(state);

        for (var i = 0; i <= OutputState.MaxLogEntries; i++)
            sink.Emit(Event(LogEventLevel.Information, "m" + i));

        Assert.Equal(OutputState.MaxLogEntries, state.LogEntries.Count);
        Assert.Equal("m1", state.LogEntries[0].Message); // the oldest went
        Assert.Equal("m" + OutputState.MaxLogEntries, state.LogEntries[^1].Message);
    }

    [Fact]
    public void Sink_NeverThrowsIntoTheLoggingCall()
    {
        var state = new OutputState(new UnreachableUi());

        var thrown = Record.Exception(() => new OutputWindowSink(state).Emit(Event(LogEventLevel.Error, "x")));

        Assert.Null(thrown);
    }

    // ---------------------------------------------------------------- SerilogLogger

    [Theory]
    [InlineData(LogEventLevel.Verbose)]
    [InlineData(LogEventLevel.Debug)]
    [InlineData(LogEventLevel.Information)]
    [InlineData(LogEventLevel.Warning)]
    [InlineData(LogEventLevel.Error)]
    [InlineData(LogEventLevel.Fatal)]
    public void Logger_WritesEachLevelAtOrAboveTheModulesLevel_AndNothingBelow(LogEventLevel moduleLevel)
    {
        var sink = new CapturingSink();
        using var serilog = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(sink).CreateLogger();
        var log = new SerilogLogger(serilog, moduleLevel);
        var failure = new InvalidOperationException("boom");

        log.Trace("t");
        log.Debug("d");
        log.Info("i");
        log.Warning("w");
        log.Warning(failure, "w!");
        log.Error("e");
        log.Error(failure, "e!");
        log.Fatal("f");
        log.Fatal(failure, "f!");

        var expected = new[]
        {
            (LogEventLevel.Verbose, "t"), (LogEventLevel.Debug, "d"), (LogEventLevel.Information, "i"),
            (LogEventLevel.Warning, "w"), (LogEventLevel.Warning, "w!"), (LogEventLevel.Error, "e"),
            (LogEventLevel.Error, "e!"), (LogEventLevel.Fatal, "f"), (LogEventLevel.Fatal, "f!"),
        }.Where(e => e.Item1 >= moduleLevel);
        Assert.Equal(expected, sink.Events.Select(e => (e.Level, e.MessageTemplate.Text)));
        Assert.All(sink.Events.Where(e => e.MessageTemplate.Text.EndsWith('!')), e => Assert.Same(failure, e.Exception));
    }

    [Fact]
    public void Logger_ThroughTheSink_ReachesTheLogWithItsModule_AndTheRunningCommand()
    {
        // The chain AppLog builds: a module's logger carries its ModuleId; RadKitCommandProxy pushes CommandName.
        var state = NewState();
        using var serilog = new LoggerConfiguration().MinimumLevel.Verbose().Enrich.FromLogContext()
            .WriteTo.Sink(new OutputWindowSink(state)).CreateLogger();
        var log = new SerilogLogger(serilog.ForContext("ModuleId", "rad.alpha"), LogEventLevel.Information);

        using (LogContext.PushProperty("CommandName", "Hello"))
        {
            log.Info("Greeted {Name}", "Bo");
            log.Debug("below the module's level");
        }
        log.Info("after the command");

        Assert.Collection(state.LogEntries,
            e =>
            {
                Assert.Equal(("rad.alpha", "Hello", RadKitLogLevel.Information), (e.ModuleId, e.CommandName, e.Level));
                Assert.Equal("Greeted \"Bo\"", e.Message); // Serilog renders a string argument quoted
            },
            e => Assert.Equal(("rad.alpha", "", "after the command"), (e.ModuleId, e.CommandName, e.Message)));
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>A state on a UI thread that is always the caller's: each write lands before the call returns.</summary>
    private static OutputState NewState() => new(new InlineUi());

    private static LogEvent Event(LogEventLevel level, string template, params (string Name, object Value)[] properties)
        => Event(level, template, exception: null, properties);

    private static LogEvent Event(LogEventLevel level, string template, Exception? exception,
        params (string Name, object Value)[] properties)
        => new(Now, level, exception, new MessageTemplateParser().Parse(template),
            properties.Select(p => new LogEventProperty(p.Name, new ScalarValue(p.Value))));

    private sealed class InlineUi : IUiDispatcher
    {
        public bool CheckAccess() => true;
        public void Post(Action action, bool behindInput) => action();
    }

    /// <summary>A caller off the UI thread whose post fails, as a dispatcher that is shutting down can.</summary>
    private sealed class UnreachableUi : IUiDispatcher
    {
        public bool CheckAccess() => false;
        public void Post(Action action, bool behindInput) => throw new InvalidOperationException("The dispatcher is shutting down.");
    }

    private sealed class CapturingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new();
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
