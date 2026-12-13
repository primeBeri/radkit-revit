using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using NUnit.Framework;
using RadKit.Revit.SDK.Testing;

namespace TemplateAuthor.Modules.TemplateModule.RevitTests;

// Runs the command's shell inside Revit, with RadKit.Revit.SDK.Testing's fakes for the UI, so no dialog opens.
public class HelloCommandTests
{
    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void GreetsByName_AndNamesTheOpenDocument()
    {
        // Open a copy of the sample model, so no other test's use of the shared file gets in the way.
        var copy = Path.Combine(Path.GetTempPath(), $"sample-{Guid.NewGuid():N}.rvt");
        File.Copy(SampleModels.Basic, copy);
        Document? doc = null;
        try
        {
            doc = _uiapp.Application.OpenDocumentFile(copy);
            var ui = new FakeRadKitUiService();
            ui.AskForStringResults.Enqueue("Ada");

            var run = RevitCommandRunner.Run(new HelloCommand(), _uiapp, new CommandRunOptions
            {
                Document = doc,
                Services = new FakeRadKitServiceProvider().Register<RadKit.Revit.SDK.Ui.IRadKitUiService>(ui),
            });

            Assert.That(run.Result, Is.EqualTo(Result.Succeeded), run.Message);
            Assert.That(run.Output.Lines, Is.EqualTo(new[] { $"Hello, Ada. The active document is {doc.Title}." }));
        }
        finally
        {
            doc?.Close(false);
            File.Delete(copy);
        }
    }
}
