using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Startup;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-145 (V1-06, CQ-02): every Core startup step is isolated. A step that throws is reported as
/// Failed; only the steps that need it are Skipped; every other step still runs, in order. The steps
/// themselves are Revit-bound (<c>App</c> is the host), so these tests drive the runner with a fake.
/// </summary>
public sealed class CoreStartupTests
{
    private sealed class FakeHost : ICoreStartupHost
    {
        private readonly StartupStep? _failing;
        public FakeHost(StartupStep? failing = null) => _failing = failing;
        public List<StartupStep> Ran { get; } = new();

        public void Run(StartupStep step)
        {
            Ran.Add(step);
            if (step == _failing) throw new InvalidOperationException($"{step} failed");
        }
    }

    private static readonly StartupStep[] AllSteps = Enum.GetValues<StartupStep>();

    // By name: the step enum is internal, and a public test method cannot take it as a parameter.
    public static IEnumerable<object[]> EachStep() => AllSteps.Select(s => new object[] { s.ToString() });

    [Fact]
    public void NothingFails_EveryStepRunsOnce_InDeclaredOrder()
    {
        var host = new FakeHost();

        var report = CoreStartup.Run(host);

        Assert.Equal(AllSteps, host.Ran);
        Assert.All(report.Steps, r => Assert.Equal(StartupOutcome.Succeeded, r.Outcome));
        Assert.True(report.AllSucceeded);
    }

    [Theory]
    [MemberData(nameof(EachStep))]
    public void AStepThrows_ItIsReportedFailed_OnlyItsDependentsAreSkipped_AndEveryOtherStepRuns(string failingStep)
    {
        var failing = Enum.Parse<StartupStep>(failingStep);
        var host = new FakeHost(failing);

        var report = CoreStartup.Run(host);

        var dependents = CoreStartup.DependentsOf(failing);
        var failed = report.Steps.Single(r => r.Step == failing);
        Assert.Equal(StartupOutcome.Failed, failed.Outcome);
        Assert.Equal($"{failing} failed", failed.Error!.Message);
        foreach (var r in report.Steps.Where(r => r.Step != failing))
        {
            var expected = dependents.Contains(r.Step) ? StartupOutcome.Skipped : StartupOutcome.Succeeded;
            Assert.Equal(expected, r.Outcome);
        }
        Assert.Equal(AllSteps.Where(s => !dependents.Contains(s)), host.Ran);
        Assert.False(report.AllSucceeded);
    }

    [Fact]
    public void ASkippedStep_NamesTheFailedStepItNeeded()
    {
        var report = CoreStartup.Run(new FakeHost(StartupStep.EnsureModulesDirectory));

        var skipped = report.Steps.Single(r => r.Step == StartupStep.LoadModules);
        Assert.Equal(StartupOutcome.Skipped, skipped.Outcome);
        Assert.Equal(StartupStep.EnsureModulesDirectory, skipped.SkippedBecause);
    }

    [Fact]
    public void AFailedModuleScan_SkipsNothing()
    {
        // The point of V1-06: a module failure never takes Core's own steps with it. The ribbon build
        // and OnRevitStartup dispatch act on whichever modules reached Active, so a scan that failed
        // partway still gives those modules their ribbon and their startup call.
        Assert.Empty(CoreStartup.DependentsOf(StartupStep.LoadModules));
    }

    [Fact]
    public void CoreServices_AreRegisteredBeforeModulesLoad_AndAFailureSkipsNothing()
    {
        // TASK-185 (CQ-41): a module's OnLoad may resolve IRadKitUiService through GetService, so Core's
        // services are registered before the scan; otherwise GetService returned null at a cold start.
        var report = CoreStartup.Run(new FakeHost());
        var order = report.Steps.Select(r => r.Step).ToList();

        Assert.True(order.IndexOf(StartupStep.RegisterUiServices) < order.IndexOf(StartupStep.LoadModules));
        Assert.Empty(CoreStartup.DependentsOf(StartupStep.RegisterUiServices));
    }

    [Fact]
    public void AFailedModuleStartupDispatch_SkipsTheCommitOfStartupUpdates()
    {
        // TASK-162: an update is kept only once its module's OnRevitStartup has really run. Skipping the
        // commit leaves the journals, and the next start rolls those updates back.
        var report = CoreStartup.Run(new FakeHost(StartupStep.DispatchModuleStartup));

        var commit = report.Steps.Single(r => r.Step == StartupStep.CommitStartupUpdates);
        Assert.Equal(StartupOutcome.Skipped, commit.Outcome);
        Assert.Equal(StartupStep.DispatchModuleStartup, commit.SkippedBecause);
    }

    [Fact]
    public void ReportBootstrapOutcomes_NeedsNoOtherStep_SoTheCoreUpdatesOutcomeIsShownEvenWhenConfigFails()
    {
        // TASK-164 AC#4: a restored Core is the case where the rest of start-up is most likely to be in trouble.
        Assert.Empty(CoreStartup.Requires(StartupStep.ReportBootstrapOutcomes));
        var report = CoreStartup.Run(new FakeHost(StartupStep.LoadConfig));
        Assert.Equal(StartupOutcome.Succeeded, report.Steps.Single(r => r.Step == StartupStep.ReportBootstrapOutcomes).Outcome);
    }

    [Theory]
    [InlineData(nameof(StartupStep.ReconcileStagedUpdates))]
    [InlineData(nameof(StartupStep.ResolveStartupUpdates))]
    [InlineData(nameof(StartupStep.CommitStartupUpdates))]
    public void TheStartupUpdateReport_IsWritten_EvenWhenSettlingTheUpdatesFailed(string failingStep)
    {
        // TASK-162 AC#6: the Output block lists what did settle, and says what was left unconfirmed.
        var report = CoreStartup.Run(new FakeHost(Enum.Parse<StartupStep>(failingStep)));

        Assert.Equal(StartupOutcome.Succeeded,
            report.Steps.Single(r => r.Step == StartupStep.ReportStartupUpdates).Outcome);
    }

    [Fact]
    public void LoggingStarts_EvenWhenLoadingConfigFails()
    {
        // Otherwise the LoadConfig failure itself is logged nowhere a user can see it.
        Assert.DoesNotContain(StartupStep.InitializeLogging, CoreStartup.DependentsOf(StartupStep.LoadConfig));
    }

    [Fact]
    public void EveryRequirement_RunsEarlier()
    {
        foreach (var step in AllSteps)
            foreach (var required in CoreStartup.Requires(step))
                Assert.True(required < step, $"{step} requires {required}, which runs after it");
    }
}
