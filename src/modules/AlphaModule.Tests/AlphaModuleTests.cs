using RadKit.Revit.SDK;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace AlphaModule.Tests;

/// <summary>
/// Headless tests for AlphaModule, the way a module repository writes them: the module's lifecycle against
/// SDK.Testing's fakes, and the Revit-free core of a command. Commands themselves need Revit: test them in-Revit with
/// RevitCommandRunner (docs/conventions/integration-testing.md).
/// </summary>
public class AlphaModuleTests
{
    [Fact]
    public void OnLoad_ThenOnUnload_LogsBoth_ThroughTheServicesLogger()
    {
        var log = new FakeRadKitLogger();
        var module = new AlphaModuleEntry();

        module.OnLoad(new FakeRadKitServiceProvider { Logger = log });
        module.OnUnload();

        // In between, the SDK's EventTracker logs the event subscriptions it released.
        Assert.Equal("AlphaModule loaded", log.Entries[0].Message);
        Assert.Equal("AlphaModule unloaded", log.Entries[^1].Message);
        Assert.DoesNotContain(log.Entries, e => e.Level >= RadKitLogLevel.Warning);
    }

    [Fact]
    public void OnUnload_BeforeOnLoad_DoesNotThrow()
    {
        // Core can unload a module whose OnLoad failed part-way.
        new AlphaModuleEntry().OnUnload();
    }

    [Fact]
    public void DemoTriangle_HasThreeEdges_ThatCloseTheLoop()
    {
        var edges = DemoTriangle.Edges(size: 10);

        Assert.Equal(3, edges.Count);
        for (var i = 0; i < edges.Count; i++)
            Assert.Equal(edges[i].End, edges[(i + 1) % edges.Count].Start);
        Assert.Equal([(0d, 0d), (10d, 0d), (10d, 10d)], edges.Select(e => e.Start));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DemoTriangle_RefusesASizeThatIsNotPositive(double size)
        => Assert.Throws<ArgumentOutOfRangeException>(() => DemoTriangle.Edges(size));

    [Fact]
    public void DemoTriangle_LinkLabel_NumbersFromOne_AndNamesTheId()
        => Assert.Equal("Model line #1 (id 4242)", DemoTriangle.LinkLabel(index: 0, elementId: 4242));
}
