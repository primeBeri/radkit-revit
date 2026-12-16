using RadKit.Revit.Core.Commands;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

// TASK-360: Open Modules Folder and Open Logs Folder say why they cannot open a folder. explorer.exe never throws for a
// missing path: it opens a default folder instead, so the check has to come first.
public class FolderOpenCheckTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AFolderNotSet_IsNamed_WithWhereItIsSet(string? path)
    {
        var problem = FolderOpenCheck.Problem("Logs", path, _ => true);

        Assert.Equal("RAD·kit has no Logs folder set. It is set in config.huml.", problem);
    }

    [Fact]
    public void AMissingFolder_IsNamed_WithItsPath()
    {
        var problem = FolderOpenCheck.Problem("Modules", @"D:\Shared\RadKit\Modules", _ => false);

        Assert.Equal(@"The Modules folder does not exist: D:\Shared\RadKit\Modules", problem);
    }

    [Fact]
    public void AFolderThatExists_HasNoProblem()
    {
        string? asked = null;

        var problem = FolderOpenCheck.Problem("Modules", @"C:\RadKit\Modules", p => { asked = p; return true; });

        Assert.Null(problem);
        Assert.Equal(@"C:\RadKit\Modules", asked);
    }
}
