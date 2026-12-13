using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Testing;
using RadKit.Revit.SDK.Ui;
using Xunit;

namespace RadKit.Revit.SDK.Tests.Examples;

/// <summary>
/// AC #4 worked sample: exercises a command's business logic end-to-end using only the
/// RadKit.Revit.SDK.Testing fakes — no Revit process, no WPF, no <c>StaFact</c>.
/// </summary>
public class SampleGreetingLogicTests
{
    [Fact]
    public void NoActiveDocument_ShortCircuits()
    {
        var ui = new FakeRadKitUiService();
        var log = new FakeRadKitLogger();

        var outcome = SampleGreetingLogic.Execute(hasActiveDocument: false, ui, log);

        Assert.Equal(GreetingOutcome.NoDocument, outcome);
        Assert.True(log.Contains(RadKitLogLevel.Warning, "no active document"));
        Assert.Empty(ui.Calls); // the user was never prompted
    }

    [Fact]
    public void EmptyName_Cancels()
    {
        var ui = new FakeRadKitUiService { AskForStringDefault = null }; // user cancelled the name prompt
        var log = new FakeRadKitLogger();

        var outcome = SampleGreetingLogic.Execute(hasActiveDocument: true, ui, log);

        Assert.Equal(GreetingOutcome.Cancelled, outcome);
        Assert.Equal("AskForString", Assert.Single(ui.Calls).Method);
    }

    [Fact]
    public void DeclinedConfirmation_Cancels()
    {
        var ui = new FakeRadKitUiService { ConfirmResult = false }; // user declined the confirmation
        ui.AskForStringResults.Enqueue("Ada");
        var log = new FakeRadKitLogger();

        var outcome = SampleGreetingLogic.Execute(hasActiveDocument: true, ui, log);

        Assert.Equal(GreetingOutcome.Cancelled, outcome);
        Assert.Collection(ui.Calls,
            c => Assert.Equal("AskForString", c.Method),
            c => Assert.Equal("Confirm", c.Method));
    }

    [Fact]
    public void HappyPath_GreetsAndLogs()
    {
        var ui = new FakeRadKitUiService { ConfirmResult = true };
        ui.AskForStringResults.Enqueue("Ada");
        var log = new FakeRadKitLogger();

        var outcome = SampleGreetingLogic.Execute(hasActiveDocument: true, ui, log);

        Assert.Equal(GreetingOutcome.Completed, outcome);
        Assert.True(log.Contains(RadKitLogLevel.Information, "Greeted"));
    }

    [Fact]
    public void UiService_ResolvesThroughFakeServiceProvider()
    {
        // Demonstrates wiring the UI-service fake the way a command does: via the service provider.
        var ui = new FakeRadKitUiService { ConfirmResult = true };
        ui.AskForStringResults.Enqueue("Grace");
        var services = new FakeRadKitServiceProvider().Register<IRadKitUiService>(ui);

        var resolved = services.GetService<IRadKitUiService>();
        Assert.Same(ui, resolved);

        var outcome = SampleGreetingLogic.Execute(hasActiveDocument: true, resolved!, services.GetLogger());

        Assert.Equal(GreetingOutcome.Completed, outcome);
    }
}
