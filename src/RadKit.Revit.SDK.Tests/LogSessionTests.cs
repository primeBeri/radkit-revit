using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RadKit.Revit.Core.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-231, TASK-100: each Revit writes its own year's log file, and records the file Serilog actually opened, so Open
/// Log File opens exactly that one. Two sessions are two real file loggers on one folder, as two Revits are.
/// </summary>
public sealed class LogSessionTests : IDisposable
{
    private static readonly LogSessionInfo Session2026 = new("2026.5", "26.5.0.55", 2026, "1.2.3", 4242);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "radkit-logsession-" + Guid.NewGuid().ToString("N"));

    public LogSessionTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    [Theory]
    [InlineData(2026, "radkit-2026-.log")]
    [InlineData(null, "radkit-.log")]   // an unparseable Revit version: the pre-TASK-231 name
    public void TheFileTemplate_CarriesTheYear(int? year, string expected)
        => Assert.Equal(Path.Combine(_dir, expected), LogSession.FileTemplate(_dir, year));

    // TASK-317: Serilog's retained-file limit counts only the current template's files, so the old-style
    // radkit-yyyyMMdd*.log files written before TASK-231 were never pruned. Start-up removes those older than a week.
    [Fact]
    public void OldStyleFilesOlderThanAWeek_AreSwept_AndNothingElse()
    {
        var now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
        string[] swept = ["radkit-20261201.log", "radkit-20261201_001.log"];
        string[] kept =
        [
            "radkit-20261212.log",          // old-style, but four days old: an unknown-year session's current files
            "radkit-2026-20261201.log",     // a year's file: Serilog's own limit prunes those
            "radkit-2026-20261201_001.log",
            "radkit-20261201.txt",
            "radkit-2026120.log",           // not a date
            "notes.log",
        ];
        foreach (var name in swept.Concat(kept))
        {
            var path = Path.Combine(_dir, name);
            File.WriteAllText(path, "x");
            File.SetLastWriteTimeUtc(path, name == "radkit-20261212.log" ? now.AddDays(-4) : now.AddDays(-15));
        }

        LogSession.SweepOldStyleFiles(_dir, now);

        Assert.Equal(kept.Order(), Directory.EnumerateFiles(_dir).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void TheSweep_OfAMissingFolder_DoesNothing()
        => LogSession.SweepOldStyleFiles(Path.Combine(_dir, "absent"), DateTime.UtcNow);

    [Fact]
    public void EachSession_RecordsTheFileItOpened_AndTwoOfOneYearGetTwoFiles()
    {
        var first = new OpenedFileRecorder();
        var second = new OpenedFileRecorder();
        Assert.Null(first.Path); // nothing opened before the first write

        using (var a = FileLogger(2026, first))
        using (var b = FileLogger(2026, second))
        {
            a.Information("from the first");
            b.Information("from the second");
        }

        Assert.Matches(@"radkit-2026-\d{8}\.log$", first.Path);
        Assert.Matches(@"radkit-2026-\d{8}_001\.log$", second.Path); // the first holds the day's file, so Serilog rolls
        Assert.Contains("from the first", File.ReadAllText(first.Path!));
        Assert.DoesNotContain("from the second", File.ReadAllText(first.Path!));
        Assert.Contains("from the second", File.ReadAllText(second.Path!));
    }

    [Fact]
    public void TwoYearsAtOnce_WriteTwoFiles_NeitherRolled()
    {
        var y2025 = new OpenedFileRecorder();
        var y2026 = new OpenedFileRecorder();

        using (var a = FileLogger(2025, y2025))
        using (var b = FileLogger(2026, y2026))
        {
            a.Information("2025 here");
            b.Information("2026 here");
        }

        Assert.Matches(@"radkit-2025-\d{8}\.log$", y2025.Path);
        Assert.Matches(@"radkit-2026-\d{8}\.log$", y2026.Path);
        Assert.Equal(2, Directory.GetFiles(_dir).Length);
    }

    [Fact]
    public void EveryEvent_CarriesTheYearProcessAndCoreVersion()
    {
        var sink = new CapturingSink();
        using (var log = LogSession.Enrich(new LoggerConfiguration(), Session2026).WriteTo.Sink(sink).CreateLogger())
            log.Information("x");

        var properties = Assert.Single(sink.Events).Properties;
        Assert.Equal("2026", properties["RevitYear"].ToString());
        Assert.Equal("4242", properties["ProcessId"].ToString());
        Assert.Equal("\"1.2.3\"", properties["CoreVersion"].ToString());
    }

    [Fact]
    public void TheSessionLine_NamesTheRevitVersionBuildYearCoreAndProcess()
    {
        var sink = new CapturingSink();
        using (var log = new LoggerConfiguration().WriteTo.Sink(sink).CreateLogger())
            LogSession.WriteSessionLine(log, Session2026);

        var line = Assert.Single(sink.Events).RenderMessage();
        foreach (var part in new[] { "2026.5", "26.5.0.55", "2026", "1.2.3", "4242" })
            Assert.Contains(part, line);
    }

    private Logger FileLogger(int? year, OpenedFileRecorder recorder)
        => LogSession.WriteToFile(new LoggerConfiguration(), _dir, year, recorder, "{Message:lj}{NewLine}").CreateLogger();

    private sealed class CapturingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new();
        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
