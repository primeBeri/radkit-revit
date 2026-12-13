using System;
using System.Collections.Generic;
using RadKit.Revit.Core.Logging;
using RadKit.Revit.SDK.Testing;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-186 AC#4 (CQ-48): <see cref="IRadKitLogger"/>'s <c>Warning(Exception, …)</c> and <c>IsEnabled</c> are default
/// interface members, so a logger built against 0.9 keeps loading, and every SDK and Core logger implements them.
/// </summary>
public sealed class LoggerDefaultsTests
{
    /// <summary>A logger that implements only the members that existed before TASK-186.</summary>
    private sealed class MinimalLogger : IRadKitLogger
    {
        public List<(string Template, object[] Args)> Warnings { get; } = new();
        public void Trace(string message, params object[] args) { }
        public void Debug(string message, params object[] args) { }
        public void Info(string message, params object[] args) { }
        public void Warning(string message, params object[] args) => Warnings.Add((message, args));
        public void Error(string message, params object[] args) { }
        public void Error(Exception ex, string message, params object[] args) { }
        public void Fatal(string message, params object[] args) { }
        public void Fatal(Exception ex, string message, params object[] args) { }
    }

    [Fact]
    public void DefaultWarningWithException_AddsTheExceptionAsArguments_NeverToTheTemplate()
    {
        var log = new MinimalLogger();

        ((IRadKitLogger)log).Warning(new InvalidOperationException("a {brace}"), "Closing {Window} failed", "Rooms");

        var (template, args) = Assert.Single(log.Warnings);
        Assert.Equal("Closing {Window} failed ({ExceptionType}: {ExceptionMessage})", template);
        Assert.Equal(new object[] { "Rooms", nameof(InvalidOperationException), "a {brace}" }, args);
    }

    [Fact]
    public void DefaultIsEnabled_IsTrueAtEveryLevel()
    {
        IRadKitLogger log = new MinimalLogger();

        Assert.All(Enum.GetValues<RadKitLogLevel>(), level => Assert.True(log.IsEnabled(level)));
    }

    [Fact]
    public void NullLogger_IsEnabledAtNoLevel()
        => Assert.All(Enum.GetValues<RadKitLogLevel>(), level => Assert.False(NullLogger.Instance.IsEnabled(level)));

    [Fact]
    public void FakeLogger_RecordsAWarningWithItsException()
    {
        var log = new FakeRadKitLogger();
        var failure = new InvalidOperationException("boom");

        log.Warning(failure, "Closing {Window} failed", "Rooms");

        var entry = Assert.Single(log.Entries);
        Assert.Equal(RadKitLogLevel.Warning, entry.Level);
        Assert.Same(failure, entry.Exception);
        Assert.Equal("Closing {Window} failed", entry.Message);
    }

    private sealed class CapturingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new();
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    [Fact]
    public void SerilogLogger_PassesTheWarningsExceptionToSerilog_AndAnswersIsEnabledFromItsLevel()
    {
        var sink = new CapturingSink();
        using var serilog = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(sink).CreateLogger();
        var log = new SerilogLogger(serilog, LogEventLevel.Information);
        var failure = new InvalidOperationException("boom");

        log.Warning(failure, "Closing {Window} failed", "Rooms");

        var logged = Assert.Single(sink.Events);
        Assert.Equal(LogEventLevel.Warning, logged.Level);
        Assert.Same(failure, logged.Exception);
        Assert.False(log.IsEnabled(RadKitLogLevel.Debug));
        Assert.True(log.IsEnabled(RadKitLogLevel.Information));
        Assert.True(log.IsEnabled(RadKitLogLevel.Fatal));
    }

    [Fact]
    public void SerilogLogger_IsEnabled_IsFalseForALevelSerilogItselfDiscards()
    {
        // A module's level only narrows the global one: a Debug module under a Warning Serilog writes no Debug.
        using var serilog = new LoggerConfiguration().MinimumLevel.Warning().WriteTo.Sink(new CapturingSink()).CreateLogger();
        var log = new SerilogLogger(serilog, LogEventLevel.Debug);

        Assert.False(log.IsEnabled(RadKitLogLevel.Debug));
        Assert.True(log.IsEnabled(RadKitLogLevel.Warning));
    }

    [Fact]
    public void FakeRadKitLogger_IsEnabled_FollowsItsMinimumLevel_SoACoresQuietBranchCanBeTested()
    {
        var everything = new FakeRadKitLogger();
        var quiet = new FakeRadKitLogger { MinimumLevel = RadKitLogLevel.Warning };

        Assert.True(everything.IsEnabled(RadKitLogLevel.Verbose));
        Assert.False(quiet.IsEnabled(RadKitLogLevel.Information));
        Assert.True(quiet.IsEnabled(RadKitLogLevel.Warning));
    }
}
