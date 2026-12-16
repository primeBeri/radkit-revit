using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RadKit.Revit.Core.Output;
using RadKit.Revit.Core.UI;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-055: the Output list's second row shows the retained ring, which keeps only the newest commands. "All commands"
/// promised a whole transcript; the row names how many it keeps, from the history's effective (clamped) size.
/// </summary>
public sealed class OutputCommandListTests
{
    [Theory]
    [InlineData(20, "Last 20 commands")]
    [InlineData(50, "Last 50 commands")]
    [InlineData(1, "Last 1 command")]
    public void TheRingRow_NamesHowManyCommandsItKeeps(int capacity, string expected) =>
        Assert.Equal(expected, OutputCommandList.RingLabel(capacity));

    [Fact]
    public void TheRingRow_TakesTheClampedSize_NotTheConfiguredOne()
    {
        Assert.Equal("Last 1000 commands", OutputCommandList.RingLabel(new OutputHistory(size: 5000).Capacity));
        Assert.Equal("Last 1 command", OutputCommandList.RingLabel(new OutputHistory(size: 0).Capacity));
    }

    [StaFact]
    public void TheList_ShowsTheRingLabel_AndSaysOlderCommandsRollOff()
    {
        var list = new OutputCommandList(capacity: 7);

        var labels = TextBlocksUnder(list).Select(t => t.Text).ToList();
        Assert.Contains("Last command", labels);
        Assert.Contains("Last 7 commands", labels);
        Assert.DoesNotContain("All commands", labels);

        var ringRow = TextBlocksUnder(list).Single(t => t.Text == "Last 7 commands").Parent as FrameworkElement;
        Assert.Contains("output-history-size", ringRow!.ToolTip as string);
    }

    private static System.Collections.Generic.IEnumerable<TextBlock> TextBlocksUnder(DependencyObject root)
    {
        // The rows are built in code, so the logical tree holds them before any layout.
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is TextBlock text)
                yield return text;
            foreach (var nested in TextBlocksUnder(child))
                yield return nested;
        }
    }
}
