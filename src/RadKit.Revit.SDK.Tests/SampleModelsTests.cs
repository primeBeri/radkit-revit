using System.IO;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-184 AC#3: <see cref="SampleModels"/> is Revit-free, so its failure is testable here. This project
/// doesn't opt in to <c>RadKitInRevitTests</c>, so no model is copied beside the test assembly; the
/// found-model path is covered in-Revit (CommandRunnerIntegrationTests).
/// </summary>
public class SampleModelsTests
{
    [Fact]
    public void Basic_WhenTheModelWasNotCopied_ThrowsAndSaysHowToGetIt()
    {
        var ex = Assert.Throws<FileNotFoundException>(() => SampleModels.Basic);

        Assert.Contains("RadKitInRevitTests", ex.Message, StringComparison.Ordinal);
        Assert.EndsWith("sample.rvt", ex.FileName, StringComparison.Ordinal);
    }
}
