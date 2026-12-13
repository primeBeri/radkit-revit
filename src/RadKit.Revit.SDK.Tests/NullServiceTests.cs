using System;
using RadKit.Revit.SDK.Ui;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-185 AC#3 (CQ-24): the defaults <c>RadKitCommandBase.Services</c> and <c>Ui</c> fall back to when a
/// command runs outside the RAD·kit proxy. Both are SDK types with no Revit type in their own signatures,
/// so they construct headless (<c>.claude/rules/testing.md</c>).
/// </summary>
public sealed class NullServiceTests
{
    [Fact]
    public void NullServiceProvider_HandsOutTheNullObjects_AndNoServices()
    {
        IRadKitServiceProvider services = NullRadKitServiceProvider.Instance;

        Assert.Same(NullLogger.Instance, services.GetLogger());
        Assert.Same(NullOutputChannel.Instance, services.GetOutputChannel("Any command"));
        Assert.NotNull(services.GetManifest());
        Assert.Equal(string.Empty, services.GetDataDirectory());
        Assert.Null(services.GetService<IRadKitUiService>());
    }

    [Fact]
    public void NullUiService_AnswersEveryPromptAsCancelled()
    {
        IRadKitUiService ui = NullRadKitUiService.Instance;

        Assert.False(ui.Confirm("Delete?"));
        Assert.Null(ui.AskForString("Name?", "initial"));
        Assert.Null(ui.AskForNumber(0, 10, 5));
        Assert.Null(ui.AskForOneItem(new[] { "a", "b" }));
        ui.Alert("Nothing to show"); // a no-op, not a throw
    }

    [Fact]
    public void NullUiService_Progress_IsANoOpScope_ThatIsNeverCancelled()
    {
        using var progress = NullRadKitUiService.Instance.BeginProgress("Working", 10, cancellable: true);

        progress.Step();
        progress.Report(5);

        Assert.Equal(10, progress.Maximum);
        Assert.False(progress.Cancelled);
    }
}
