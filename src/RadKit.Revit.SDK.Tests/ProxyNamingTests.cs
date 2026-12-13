using System;
using RadKit.Revit.Core.Ribbon;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins the exhausted-placeholder composite-name format (TASK-076, QC-09). The producer
/// (<c>RibbonBuilder.BuildExhaustedPlaceholder</c>) and every consumer reconstructing the name to
/// match live Revit items on hot-reload now share <see cref="ProxyNaming.ExhaustedProxyName"/> —
/// but the format itself is load-bearing across Revit sessions (a placeholder built by one Core
/// build must still be matchable after a hot-reload under a newer Core build), so a format change
/// must fail THIS test loudly rather than silently break icon/highlight tracking.
/// </summary>
public class ProxyNamingTests
{
    [Fact]
    public void ExhaustedProxyName_MatchesThePinnedFormat()
    {
        var guid = Guid.Parse("a1b2c3d4-e5f6-4a1b-8c2d-3e4f5a6b7c8d");

        var name = ProxyNaming.ExhaustedProxyName(guid, "Panel A", "My Button");

        Assert.Equal("a1b2c3d4e5f64a1b8c2d3e4f5a6b7c8d_Exhausted_Panel A_My Button", name);
    }

    [Fact]
    public void CompositeFaceNames_MatchThePinnedFormats()
    {
        // Shared by CreateButtonData (producer) and the hot-reload diff's hide/restore
        // (TASK-098 consumer) — same cross-session matching concern as the exhausted name.
        var guid = Guid.Parse("a1b2c3d4-e5f6-4a1b-8c2d-3e4f5a6b7c8d");

        Assert.Equal("a1b2c3d4e5f64a1b8c2d3e4f5a6b7c8d_Pulldown_Panel A_More",
            ProxyNaming.PulldownFaceName(guid, "Panel A", "More"));
        Assert.Equal("a1b2c3d4e5f64a1b8c2d3e4f5a6b7c8d_Split_Panel A_Export",
            ProxyNaming.SplitFaceName(guid, "Panel A", "Export"));
    }

    [Fact]
    public void ExhaustedProxyName_IsUniquePerPanelAndButton()
    {
        var guid = Guid.NewGuid();

        Assert.NotEqual(
            ProxyNaming.ExhaustedProxyName(guid, "Panel A", "Btn"),
            ProxyNaming.ExhaustedProxyName(guid, "Panel B", "Btn"));
        Assert.NotEqual(
            ProxyNaming.ExhaustedProxyName(guid, "Panel A", "Btn"),
            ProxyNaming.ExhaustedProxyName(guid, "Panel A", "Other"));
    }
}
