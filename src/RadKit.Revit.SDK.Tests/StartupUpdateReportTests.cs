using System;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-162 AC#6: the start-up Output block lists each settled update once, labelled by outcome.</summary>
public sealed class StartupUpdateReportTests
{
    private static StagedUpdateResult Result(StagedUpdateOutcome outcome, string message)
        => new(Guid.NewGuid(), outcome, message);

    [Fact]
    public void ComposeLines_OneLinePerResult_InOrder_LabelledByOutcome()
    {
        var lines = StartupUpdateReport.ComposeLines(new[]
        {
            Result(StagedUpdateOutcome.Applied, "The update of 'a' from 1.0.0 to 1.1.0 was applied."),
            Result(StagedUpdateOutcome.RolledBack, "The update of 'b' from 2.0.0 to 2.1.0 was rolled back (OnLoad threw)."),
            Result(StagedUpdateOutcome.Quarantined, "The staged update of 'c' 3.0.0 failed validation."),
            Result(StagedUpdateOutcome.Skipped, "The update of 'd' could not be rolled back yet."),
        });

        Assert.Equal(new[]
        {
            "Applied: The update of 'a' from 1.0.0 to 1.1.0 was applied.",
            "Rolled back: The update of 'b' from 2.0.0 to 2.1.0 was rolled back (OnLoad threw).",
            "Quarantined: The staged update of 'c' 3.0.0 failed validation.",
            "Not finished: The update of 'd' could not be rolled back yet.",
        }, lines);
    }

    [Fact]
    public void ComposeLines_NoResults_NoLines()
    {
        Assert.Empty(StartupUpdateReport.ComposeLines(Array.Empty<StagedUpdateResult>()));
    }

    [Fact]
    public void Summary_CountsEachOutcome_InOutcomeOrder()
    {
        var summary = StartupUpdateReport.Summary(new[]
        {
            Result(StagedUpdateOutcome.RolledBack, "x"),
            Result(StagedUpdateOutcome.Applied, "x"),
            Result(StagedUpdateOutcome.Applied, "x"),
        });

        Assert.Equal("2 applied, 1 rolled back", summary);
    }
}
