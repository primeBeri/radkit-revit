using System;
using System.Collections.Generic;
using System.IO;
using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Testing;
using RadKit.Revit.SDK.Ui;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// The published SDK.Testing fakes keep each clause of the interface they implement (TASK-045, audit 03 CQ-26), so a
/// module's test passes or fails as the command would under RAD·kit. One test per clause; clauses pinned elsewhere:
/// <c>FakeOutputChannelTests</c> (the output channel), <c>ModuleSettingsContractTests</c> (settings),
/// <c>UiServiceEdgesTests</c> (Choose, PickFile, PickFolder). <c>FakeRevitCommandContext</c> names Revit types, so its
/// clauses are proved in Revit (<c>CommandRunnerIntegrationTests</c>).
/// </summary>
public class FakesContractTests
{
    // ---- IProgressScope ----

    [Fact]
    public void ProgressScope_Maximum_IsTheValuePassedToBeginProgress()
        => Assert.Equal(40, new FakeRadKitUiService().BeginProgress("Working", 40).Maximum);

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(7, 7)]
    [InlineData(10, 10)]
    [InlineData(25, 10)]
    public void ProgressScope_Report_ClampsTheValueToZeroThroughMaximum(int reported, int expected)
    {
        var scope = new FakeProgressScope(10);

        scope.Report(reported);

        Assert.Equal(expected, scope.Value);
    }

    [Fact]
    public void ProgressScope_Step_AdvancesByOne_AndStopsAtMaximum()
    {
        var scope = new FakeProgressScope(2);

        scope.Step();
        Assert.Equal(1, scope.Value);
        scope.Step();
        scope.Step();

        Assert.Equal(2, scope.Value);
        Assert.Equal(3, scope.StepCount); // every call is still counted
    }

    [Fact]
    public void ProgressScope_IsNotCancelledUntilTheTestSaysSo_AndRecordsItsDisposal()
    {
        var scope = new FakeProgressScope(5);
        Assert.False(scope.Cancelled);

        scope.Cancelled = true;
        scope.Dispose();

        Assert.True(scope.Cancelled);
        Assert.True(scope.Disposed);
    }

    // ---- IRadKitUiService.SelectFromList ----

    private static SelectFromListOptions<string> Options(bool multiSelect)
        => new() { Items = ["a", "b", "c"], MultiSelect = multiSelect };

    [Fact]
    public void SelectFromList_Cancelled_ReturnsNull()
        => Assert.Null(new FakeRadKitUiService().SelectFromList(Options(multiSelect: true)));

    [Fact]
    public void SelectFromList_MultiSelect_SelectAll_ReturnsEveryItem()
    {
        var ui = new FakeRadKitUiService { SelectFromListBehaviour = SelectFromListBehaviour.SelectAll };

        Assert.Equal(["a", "b", "c"], ui.SelectFromList(Options(multiSelect: true)));
    }

    [Fact]
    public void SelectFromList_SingleSelect_ReturnsAtMostOneItem_EvenWhenScriptedToSelectAll()
    {
        // RAD·kit's single-select list answers with the one row clicked; the fake must not hand back three.
        var ui = new FakeRadKitUiService { SelectFromListBehaviour = SelectFromListBehaviour.SelectAll };

        Assert.Equal(["a"], ui.SelectFromList(Options(multiSelect: false)));
    }

    // ---- IRadKitServiceProvider ----

    [Fact]
    public void DataDirectory_ByDefault_IsADirectoryThatExists()
    {
        // "The directory is guaranteed to exist when this method is called."
        var path = new FakeRadKitServiceProvider().GetDataDirectory();
        try
        {
            Assert.False(string.IsNullOrEmpty(path));
            Assert.True(Path.IsPathFullyQualified(path));
            Assert.True(Directory.Exists(path));
        }
        finally
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
    }

    [Fact]
    public void DataDirectory_ByDefault_DiffersBetweenFakes_AndIsStableForOne()
    {
        var first = new FakeRadKitServiceProvider();
        var second = new FakeRadKitServiceProvider();
        var a = first.GetDataDirectory();
        var b = second.GetDataDirectory();
        try
        {
            Assert.NotEqual(a, b); // tests running in parallel never share files
            Assert.Equal(a, first.GetDataDirectory());
        }
        finally
        {
            Directory.Delete(a, recursive: true);
            Directory.Delete(b, recursive: true);
        }
    }

    [Fact]
    public void DataDirectory_WhenSet_IsCreatedWhenAskedFor()
    {
        var path = Path.Combine(Path.GetTempPath(), "RadKit.FakesContract", Guid.NewGuid().ToString("N"));
        try
        {
            var services = new FakeRadKitServiceProvider { DataDirectory = path };

            Assert.Equal(path, services.GetDataDirectory());
            Assert.True(Directory.Exists(path));
        }
        finally
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
        }
    }

    [Fact]
    public void GetManifest_ReturnsACopy_SoChangingItChangesNothing()
    {
        var services = new FakeRadKitServiceProvider { Manifest = new ModuleManifest { Id = "author.module" } };

        services.GetManifest().Id = "changed";

        Assert.Equal("author.module", services.GetManifest().Id);
    }

    [Fact]
    public void GetLogger_ReturnsTheLoggerTheTestSet()
    {
        var logger = new FakeRadKitLogger();

        Assert.Same(logger, new FakeRadKitServiceProvider { Logger = logger }.GetLogger());
    }

    [Fact]
    public void GetService_ReturnsTheRegisteredService_OrNullForAnother()
    {
        var ui = new FakeRadKitUiService();
        var services = new FakeRadKitServiceProvider().Register<IRadKitUiService>(ui);

        Assert.Same(ui, services.GetService<IRadKitUiService>());
        Assert.Null(services.GetService<IComparer<string>>());
    }

    [Fact]
    public void GetOutputChannel_ByDefault_Discards_AndOtherwiseUsesTheFactory()
    {
        var services = new FakeRadKitServiceProvider();
        services.GetOutputChannel("Cmd").WriteLine("goes nowhere"); // the null channel: no throw, nothing kept

        var output = new FakeOutputChannel();
        services.OutputChannelFactory = _ => output;
        services.GetOutputChannel("Cmd").WriteLine("kept");

        Assert.Equal(["kept"], output.Lines);
    }
}
