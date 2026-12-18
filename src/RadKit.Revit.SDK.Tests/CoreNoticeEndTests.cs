using System;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-394: Core's own update notices end as Failed when anything did not go as asked, so they open the Output window
/// (the owner: a notice toasts, an error opens the window); a run where everything went through ends as a toast.
/// </summary>
public sealed class CoreNoticeEndTests
{
    [Theory]
    [InlineData(nameof(StagedUpdateOutcome.Applied), nameof(CommandEnd.Succeeded))]
    [InlineData(nameof(StagedUpdateOutcome.Quarantined), nameof(CommandEnd.Failed))]
    [InlineData(nameof(StagedUpdateOutcome.RolledBack), nameof(CommandEnd.Failed))]
    [InlineData(nameof(StagedUpdateOutcome.Skipped), nameof(CommandEnd.Failed))]
    public void AStartUpUpdateThatDidNotApply_EndsFailed(string outcome, string expected)
    {
        var results = new[]
        {
            new StagedUpdateResult(Guid.NewGuid(), StagedUpdateOutcome.Applied, "applied"),
            new StagedUpdateResult(Guid.NewGuid(), Enum.Parse<StagedUpdateOutcome>(outcome), "this one"),
        };

        Assert.Equal(Enum.Parse<CommandEnd>(expected), StartupUpdateReport.EndOf(results));
    }

    [Theory]
    [InlineData(nameof(UpdateItemOutcome.Updated), nameof(CommandEnd.Succeeded))]
    [InlineData(nameof(UpdateItemOutcome.StagedForRestart), nameof(CommandEnd.Succeeded))]
    [InlineData(nameof(UpdateItemOutcome.Reinstalled), nameof(CommandEnd.Succeeded))]
    [InlineData(nameof(UpdateItemOutcome.Downgraded), nameof(CommandEnd.Succeeded))]
    [InlineData(nameof(UpdateItemOutcome.RolledBack), nameof(CommandEnd.Failed))]
    [InlineData(nameof(UpdateItemOutcome.NotApplied), nameof(CommandEnd.Failed))]
    [InlineData(nameof(UpdateItemOutcome.Failed), nameof(CommandEnd.Failed))]
    public void AnUpdateItemThatDidNotGoThrough_EndsFailed(string outcome, string expected)
    {
        var results = new[]
        {
            new UpdateItemResult("ok", UpdateItemOutcome.Updated, "updated"),
            new UpdateItemResult("this", Enum.Parse<UpdateItemOutcome>(outcome), "detail"),
        };

        Assert.Equal(Enum.Parse<CommandEnd>(expected), UpdateResults.EndOf(results));
    }

    [Fact]
    public void NothingSelected_EndsSucceeded() => Assert.Equal(CommandEnd.Succeeded, UpdateResults.EndOf([]));
}
