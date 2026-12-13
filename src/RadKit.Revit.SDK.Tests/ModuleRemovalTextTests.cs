using RadKit.Revit.Core.UI;
using RadKit.Revit.Core.Updates;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>TASK-171: what the Remove confirmation and its result say (AC#1, AC#3). Revit-free.</summary>
public sealed class ModuleRemovalTextTests
{
    [Fact]
    public void Confirmation_NamesTheModuleAndTheYear_AndSaysOtherYearsKeepTheirCopy()
    {
        Assert.Equal("Remove Alpha Module 1.0.0 from Revit 2026?", ModuleRemovalText.Question("Alpha Module 1.0.0", 2026));
        Assert.Contains("Other Revit years keep their own copy", ModuleRemovalText.Explanation(2026));
        Assert.Contains("restart", ModuleRemovalText.Explanation(2026));
    }

    [Fact]
    public void TheDataCheckBox_SaysTheSettingsAreSharedByEveryYear()
    {
        Assert.Equal("Also delete its settings, which every Revit year shares", ModuleRemovalText.DeleteDataOption);
    }

    [Fact]
    public void Result_Removed_DataKept_SaysWhereTheSharedSettingsStay()
    {
        var line = ModuleRemovalText.Result("Alpha Module 1.0.0", new RemovalResult(RemovalOutcome.Removed, "removed."),
            deleteDataRequested: false, dataProblem: null, dataDirectory: @"C:\Data\alpha-module");

        Assert.Equal(@"Alpha Module 1.0.0: removed. Its settings stay in C:\Data\alpha-module, shared by every Revit year.", line);
    }

    [Fact]
    public void Result_Removed_DataDeleted_SaysSo()
    {
        var line = ModuleRemovalText.Result("Alpha Module 1.0.0", new RemovalResult(RemovalOutcome.Removed, "removed."),
            deleteDataRequested: true, dataProblem: null, dataDirectory: @"C:\Data\alpha-module");

        Assert.Equal("Alpha Module 1.0.0: removed. Its settings were deleted.", line);
    }

    [Fact]
    public void Result_DataNotDeleted_GivesTheReason()
    {
        var line = ModuleRemovalText.Result("Alpha Module 1.0.0", new RemovalResult(RemovalOutcome.Removed, "removed."),
            deleteDataRequested: true, dataProblem: "its data directory could not be deleted fully (in use).", dataDirectory: "x");

        Assert.Equal("Alpha Module 1.0.0: removed. Its settings: its data directory could not be deleted fully (in use).", line);
    }

    [Fact]
    public void Result_Refused_SaysNotRemoved_AndWhy_AndNothingAboutSettings()
    {
        var line = ModuleRemovalText.Result("Alpha Module 1.0.0",
            new RemovalResult(RemovalOutcome.Refused, "an update of it is still being settled: restart Revit, then remove it."),
            deleteDataRequested: true, dataProblem: null, dataDirectory: "x");

        Assert.Equal("Alpha Module 1.0.0: not removed: an update of it is still being settled: restart Revit, then remove it.", line);
    }

    [Fact]
    public void Result_WhenTheSettingsWereNotItsOwn_SaysNothingAboutThem()
    {
        var line = ModuleRemovalText.Result("Alpha Module 1.0.0", new RemovalResult(RemovalOutcome.Removed, "removed."),
            deleteDataRequested: false, dataProblem: null, dataDirectory: null);

        Assert.Equal("Alpha Module 1.0.0: removed.", line);
    }
}
