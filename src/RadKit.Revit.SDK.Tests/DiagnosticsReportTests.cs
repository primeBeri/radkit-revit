using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Diagnostics;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-039: Copy Diagnostics' report, formatted from a snapshot (headless: no Revit type in it).</summary>
public sealed class DiagnosticsReportTests : IDisposable
{
    private static readonly DateTimeOffset At = new(2026, 12, 12, 9, 30, 0, TimeSpan.Zero);
    private static readonly Guid GuidA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "diag-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static EnvironmentInfo Environment() => new(
        CoreVersion: "1.0.0", BootstrapVersion: "1.0.0", RevitVersion: "2026.5 (build 26.5.0.20)", DotNetVersion: "10.0.1",
        RevitYear: 2026, ConfigPath: @"C:\cfg\config.huml", MachineConfigPath: @"C:\pd\config.huml", MachineConfigPresent: false, UpdatePolicy: "Allow",
        ModulesDirectory: @"C:\m", StagingDirectory: @"C:\s",
        LogDirectory: @"C:\logs", CurrentLogFile: @"C:\logs\radkit-2026-20261212.log", DataDirectory: @"C:\data",
        Sources: [new SourceLine("team share", "path"), new SourceLine("public", "github-repo"), new SourceLine("", "path")]);

    private static DiagnosticsSnapshot Snapshot(
        Part<EnvironmentInfo>? environment = null, Part<IReadOnlyList<ModuleLine>>? modules = null,
        Part<IReadOnlyList<UnloadOutcome>>? unloads = null, Part<BootstrapLogTail>? bootstrap = null) => new(
        At,
        environment ?? Part<EnvironmentInfo>.Of(Environment()),
        modules ?? Part<IReadOnlyList<ModuleLine>>.Of(new List<ModuleLine>
        {
            new("rad.a", GuidA, "1.2.0", ModuleState.Active, null),
            new("rad.b", Guid.Empty, "2.0.0", ModuleState.Error, "Module threw during OnLoad(): boom"),
            new("rad.c", Guid.Empty, "0.1.0", ModuleState.Disabled, null),
            new("broken-folder", null, null, ModuleState.Error, "module.huml did not parse"),
        }),
        Part<IReadOnlyList<PoolUse>>.Of(new List<PoolUse> { new("command", 12, 256, 0), new("link", 256, 256, 3) }),
        unloads ?? Part<IReadOnlyList<UnloadOutcome>>.Of(new List<UnloadOutcome>
        {
            new(At.AddMinutes(-1), "rad.a", Collected: true),
            new(At.AddMinutes(-2), "rad.b", Collected: false),
        }),
        Part<IReadOnlyList<LogLine>>.Of(new List<LogLine>
        {
            new(At.AddMinutes(-3), RadKitLogLevel.Error, "rad.b", "Module threw during OnLoad(): boom\nat Rad.B.OnLoad()"),
        }),
        bootstrap ?? Part<BootstrapLogTail>.Of(new BootstrapLogTail(@"C:\s\bootstrap.log", ["2026-12-11 Core update applied (12 file(s))."])));

    [Fact]
    public void Format_NamesEveryEnvironmentFact_AndEachSourceByNameAndTypeOnly()
    {
        var report = DiagnosticsReport.Format(Snapshot());

        foreach (var expected in new[]
                 {
                     "Core: 1.0.0", "Bootstrap: 1.0.0", "Revit: 2026.5 (build 26.5.0.20)", ".NET: 10.0.1", "Revit year: 2026",
                     @"Config: C:\cfg\config.huml", @"Machine config: C:\pd\config.huml (absent)", "Update policy: Allow",
                     @"Modules folder: C:\m", @"Staging folder: C:\s", @"Logs folder: C:\logs",
                     @"This Revit's log file: C:\logs\radkit-2026-20261212.log", @"Data folder: C:\data",
                     "team share (path)", "public (github-repo)", "(unnamed) (path)", // name: is optional
                 })
            Assert.Contains(expected, report);
    }

    [Fact]
    public void Format_ListsEachModule_WithItsGuidVersionStateAndError_AndTheCounts()
    {
        var report = DiagnosticsReport.Format(Snapshot());

        Assert.Contains("Modules: 4 (1 Active, 2 Error, 1 Disabled)", report);
        Assert.Contains($"rad.a 1.2.0 {GuidA} Active", report);
        Assert.Contains($"rad.b 2.0.0 {Guid.Empty} Error: Module threw during OnLoad(): boom", report);
        Assert.Contains("broken-folder (module.huml unread) Error: module.huml did not parse", report);
    }

    [Fact]
    public void Format_GivesEachPoolsUse_TheUnloadOutcomes_TheRecentProblems_AndTheBootstrapLog()
    {
        var report = DiagnosticsReport.Format(Snapshot());

        Assert.Contains("command: 12/256 used", report);
        Assert.Contains("link: 256/256 used, 3 refused (disabled placeholders)", report);
        Assert.Contains("rad.a: collected", report);
        Assert.Contains("rad.b: timed out, still loaded", report);
        Assert.Contains("[ERR] rad.b: Module threw during OnLoad(): boom", report);
        Assert.Contains("    at Rad.B.OnLoad()", report); // a multi-line message stays together, indented
        Assert.Contains(@"bootstrap.log (C:\s\bootstrap.log)", report);
        Assert.Contains("Core update applied (12 file(s)).", report);
    }

    [Fact]
    public void Format_ASectionThatFailed_IsReportedUnavailable_TheRestStillFormatted()
    {
        var report = DiagnosticsReport.Format(Snapshot(modules: Part<IReadOnlyList<ModuleLine>>.Failed("InvalidOperationException: busy")));

        Assert.Contains("unavailable: InvalidOperationException: busy", report);
        Assert.Contains("Core: 1.0.0", report);
        Assert.Contains("command: 12/256 used", report);
    }

    [Fact]
    public void Format_SaysWhenThereIsNothingToShow()
    {
        var environment = Environment() with { BootstrapVersion = null, CurrentLogFile = null, RevitYear = null, Sources = [] };
        var report = DiagnosticsReport.Format(Snapshot(
            environment: Part<EnvironmentInfo>.Of(environment),
            unloads: Part<IReadOnlyList<UnloadOutcome>>.Of(new List<UnloadOutcome>()),
            bootstrap: Part<BootstrapLogTail>.Of(new BootstrapLogTail(@"C:\s\bootstrap.log", []))));

        Assert.Contains("Bootstrap: not loaded", report);
        Assert.Contains("This Revit's log file: none", report);
        Assert.Contains("Revit year: unknown", report);
        Assert.Contains("Sources: none configured", report);
        Assert.Contains("No module unloaded this session.", report);
        Assert.Contains("No Core update has been applied (no bootstrap.log).", report);
    }

    [Theory]
    [InlineData(@"C:\logs\r.txt", null, null, "is on the clipboard", @"It is saved to C:\logs\r.txt.")]
    [InlineData(@"C:\logs\r.txt", null, "busy", "could not be copied to the clipboard (busy)", @"It is saved to C:\logs\r.txt.")]
    [InlineData(null, "denied", null, "is on the clipboard", "could not be saved in the logs folder (denied)")]
    public void Outcome_SaysWhereTheReportWent_AndWhatFailed(string? savedTo, string? saveProblem, string? copyProblem,
        string copied, string saved)
    {
        var outcome = DiagnosticsReport.Outcome(savedTo, saveProblem, copyProblem);

        Assert.Contains(copied, outcome);
        Assert.Contains(saved, outcome);
    }

    [Fact]
    public void Format_WhenConfigDidNotLoad_StillGivesTheVersions_AndSaysWhatIsUnknown()
    {
        var environment = Environment() with { UpdatePolicy = null, ModulesDirectory = null, LogDirectory = null, Sources = null };

        var report = DiagnosticsReport.Format(Snapshot(environment: Part<EnvironmentInfo>.Of(environment)));

        Assert.Contains("Core: 1.0.0", report);
        Assert.Contains("Revit: 2026.5 (build 26.5.0.20)", report);
        foreach (var label in new[] { "Update policy", "Modules folder", "Logs folder", "Sources" })
            Assert.Contains($"{label}: unknown (config.huml did not load)", report);
    }

    [Fact]
    public void Format_AFailedLoadsRelease_ReadsAsExpected_NotAsALeak()
    {
        var report = DiagnosticsReport.Format(Snapshot(unloads: Part<IReadOnlyList<UnloadOutcome>>.Of(new List<UnloadOutcome>
        {
            new(At, "rad.throws", Collected: false, FailedLoad: true),
            new(At, "rad.missing", Collected: true, FailedLoad: true),
        })));

        Assert.Contains("rad.throws: failed load, left loaded until Revit restarts (expected after a module throws)", report);
        Assert.Contains("rad.missing: failed load, released", report);
    }

    [Fact]
    public void Section_ReturnsTheValue_OrTheFailureAsText_NeverThrows()
    {
        Assert.Equal("ok", DiagnosticsCollector.Section(() => "ok").Value);

        var failed = DiagnosticsCollector.Section<string>(() => throw new InvalidOperationException("busy"));
        Assert.Null(failed.Value);
        Assert.Equal("InvalidOperationException: busy", failed.Unavailable);
    }

    [Fact]
    public void Save_WritesATimestampedFileInTheLogsFolder()
    {
        var path = DiagnosticsReport.Save("report text", _dir, 2026, At);

        Assert.Equal(Path.Combine(_dir, "radkit-diagnostics-2026-20261212-093000.txt"), path); // the year: every year shares the folder
        Assert.Equal("report text", File.ReadAllText(path));
    }

    [Fact]
    public void UnloadHistory_KeepsTheMostRecentOutcomes_NewestFirst()
    {
        var history = new UnloadHistory();
        for (var i = 0; i < UnloadHistory.Capacity + 5; i++)
            history.Record($"m{i}", collected: i % 2 == 0, At.AddSeconds(i));

        var outcomes = history.MostRecentFirst();

        Assert.Equal(UnloadHistory.Capacity, outcomes.Count);
        Assert.Equal($"m{UnloadHistory.Capacity + 4}", outcomes[0].ModuleId);
        Assert.Equal("m5", outcomes[^1].ModuleId);
    }

    [Fact]
    public void ModuleLine_FromARecordWithoutAManifest_NamesItsFolder()
    {
        var record = new ModuleRecordState { DirectoryPath = @"C:\m\broken-folder", State = ModuleState.Error, ErrorMessage = "bad" };

        var line = ModuleLine.From(record);

        Assert.Equal(("broken-folder", (Guid?)null, ModuleState.Error, "bad"), (line.Id, line.Guid, line.State, line.ErrorMessage));
    }

    [Fact]
    public void RecentProblems_KeepsTheLastWarningsAndErrors_OldestFirst()
    {
        var entries = Enumerable.Range(0, 30).Select(i => new LogEntry(At.AddSeconds(i),
            i % 3 == 0 ? RadKitLogLevel.Information : RadKitLogLevel.Warning, "Core", string.Empty, $"m{i}"));

        var problems = LogLine.RecentProblems(entries, 5);

        Assert.Equal(new[] { "m23", "m25", "m26", "m28", "m29" }, problems.Select(p => p.Message));
    }

    [Fact]
    public void RecentProblems_HideEachSourcesLocation_InTheMessageAndTheSource()
    {
        // TASK-328: an unreachable path source's failure quotes its share path; the report names the source instead.
        var redaction = SourceRedaction.For([new RadKit.Revit.Core.Config.UpdateSourceConfig
            { Type = "path", Location = @"\\nas\radkit" }]);
        var entries = new[] { new LogEntry(At, RadKitLogLevel.Warning, @"\\nas\radkit", string.Empty,
            @"Update source \\nas\radkit could not be checked" + "\n" + @"Access to the path '\\nas\radkit' is denied.") };

        var problem = Assert.Single(LogLine.RecentProblems(entries, 5, redaction));

        Assert.DoesNotContain("nas", problem.Message + problem.Source);
        Assert.Equal("[path source (unnamed)]", problem.Source);
    }

    [Fact]
    public void BootstrapLogTail_ReadsTheLastLines_OrNoneWhenThereIsNoFile()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "bootstrap.log");
        Assert.Empty(BootstrapLogTail.Read(path, 3).LastLines);

        File.WriteAllLines(path, ["a", "b", "c", "d"]);
        Assert.Equal(new[] { "b", "c", "d" }, BootstrapLogTail.Read(path, 3).LastLines);
    }
}
