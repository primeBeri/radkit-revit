using System.Linq;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins the TASK-106 classification/notice contract: no notice when everything applied cleanly,
/// tier-2 wording ("works now, position after restart") kept distinct from tier-3 ("applies only
/// after restart"), multi-module batches aggregated with module prefixes.
/// </summary>
public class RibbonSyncReportTests
{
    private static RibbonSyncReport Report(string moduleId, params (RibbonSyncTier Tier, string Panel, string Button, string Reason)[] items)
    {
        var report = new RibbonSyncReport(moduleId);
        foreach (var (tier, panel, button, reason) in items)
            report.Add(tier, panel, button, reason);
        return report;
    }

    [Fact]
    public void ComposeNoticeLines_AllApplied_ReturnsNull()
    {
        // Tier 1 only → no notice at all (AC#2) — clean reloads stay silent.
        var report = Report("mod.a",
            (RibbonSyncTier.Applied, "Panel", "Btn1", "restored"),
            (RibbonSyncTier.Applied, "Panel", "Btn2", "removed"));

        Assert.Null(RibbonSyncReport.ComposeNoticeLines(new[] { report }));
        Assert.False(report.HasAdvisories);
    }

    [Fact]
    public void ComposeNoticeLines_NoReports_ReturnsNull()
    {
        Assert.Null(RibbonSyncReport.ComposeNoticeLines(System.Array.Empty<RibbonSyncReport>()));
    }

    [Fact]
    public void ComposeNoticeLines_Tier2Only_UsesWorkingNowWording()
    {
        var report = Report("mod.a",
            (RibbonSyncTier.ApproximatelyPlaced, "Tools", "NewBtn", "added at the end of the panel — its declared position applies after a restart"));

        var lines = RibbonSyncReport.ComposeNoticeLines(new[] { report });

        Assert.NotNull(lines);
        Assert.Contains(lines!, l => l.StartsWith("Working now"));
        Assert.DoesNotContain(lines!, l => l.StartsWith("Applies only after"));
        Assert.Contains(lines!, l => l.Contains("'NewBtn' (Tools)"));
        Assert.True(report.HasAdvisories);
    }

    [Fact]
    public void ComposeNoticeLines_Tier3Only_UsesRestartWording()
    {
        var report = Report("mod.a",
            (RibbonSyncTier.RestartRequired, "Tools", "StackBtn", "2 new item(s) inside an existing stack/composite cannot be added in-session"));

        var lines = RibbonSyncReport.ComposeNoticeLines(new[] { report });

        Assert.NotNull(lines);
        Assert.Contains(lines!, l => l.StartsWith("Applies only after"));
        Assert.DoesNotContain(lines!, l => l.StartsWith("Working now"));
    }

    [Fact]
    public void ComposeNoticeLines_Mixed_Tier2SectionComesFirst()
    {
        var report = Report("mod.a",
            (RibbonSyncTier.RestartRequired, "Tools", "StackBtn", "restart-bound"),
            (RibbonSyncTier.ApproximatelyPlaced, "Tools", "NewBtn", "appended"),
            (RibbonSyncTier.Applied, "Tools", "OldBtn", "restored"));

        var lines = RibbonSyncReport.ComposeNoticeLines(new[] { report })!;

        var workingIdx = lines.ToList().FindIndex(l => l.StartsWith("Working now"));
        var restartIdx = lines.ToList().FindIndex(l => l.StartsWith("Applies only after"));
        Assert.True(workingIdx >= 0 && restartIdx > workingIdx);
        // Applied items never appear in the notice.
        Assert.DoesNotContain(lines, l => l.Contains("OldBtn"));
    }

    [Fact]
    public void ComposeNoticeLines_MultiModuleBatch_PrefixesModuleIds()
    {
        var a = Report("mod.a", (RibbonSyncTier.ApproximatelyPlaced, "P", "BtnA", "appended"));
        var b = Report("mod.b", (RibbonSyncTier.RestartRequired, "P", "BtnB", "restart-bound"));

        var lines = RibbonSyncReport.ComposeNoticeLines(new[] { a, b })!;

        Assert.Contains(lines, l => l.Contains("[mod.a]") && l.Contains("BtnA"));
        Assert.Contains(lines, l => l.Contains("[mod.b]") && l.Contains("BtnB"));
    }

    [Fact]
    public void ComposeNoticeLines_SingleModuleWithAdvisories_NoModulePrefix()
    {
        // A second module with only Applied items must not force prefixes onto the batch.
        var a = Report("mod.a", (RibbonSyncTier.ApproximatelyPlaced, "P", "BtnA", "appended"));
        var b = Report("mod.b", (RibbonSyncTier.Applied, "P", "BtnB", "restored"));

        var lines = RibbonSyncReport.ComposeNoticeLines(new[] { a, b })!;

        Assert.DoesNotContain(lines, l => l.Contains("[mod.a]"));
    }

    [Fact]
    public void ComposeNoticeLines_PanelLevelItem_RendersPanelWording()
    {
        var report = Report("mod.a",
            (RibbonSyncTier.RestartRequired, "New Panel", "", "new panel cannot be created in this context"));

        var lines = RibbonSyncReport.ComposeNoticeLines(new[] { report })!;

        Assert.Contains(lines, l => l.Contains("panel 'New Panel'"));
    }
}
