using RadKit.Revit.SDK.Testing;
using Xunit;

namespace TemplateAuthor.Modules.TemplateModule.Tests;

// The functional core runs here with RadKit.Revit.SDK.Testing's headless fakes: no Revit, no dialogs.
public class HelloLogicTests
{
    private readonly FakeRadKitUiService _ui = new();
    private readonly FakeRadKitLogger _log = new();

    [Fact]
    public void GreetsTheNameGiven_AndNamesTheActiveDocument()
    {
        _ui.AskForStringResults.Enqueue("  Ada ");

        var hello = HelloLogic.Execute("Project1", _ui, _log);

        Assert.Equal(new HelloResult(HelloOutcome.Greeted, "Hello, Ada. The active document is Project1."), hello);
    }

    [Fact]
    public void GreetsWithNoDocumentOpen()
    {
        _ui.AskForStringResults.Enqueue("Ada");

        var hello = HelloLogic.Execute(null, _ui, _log);

        Assert.Equal(new HelloResult(HelloOutcome.Greeted, "Hello, Ada. No document is open."), hello);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NoName_Cancels(string? answer)
    {
        _ui.AskForStringResults.Enqueue(answer);

        var hello = HelloLogic.Execute("Project1", _ui, _log);

        Assert.Equal(new HelloResult(HelloOutcome.Cancelled, null), hello);
    }
}
