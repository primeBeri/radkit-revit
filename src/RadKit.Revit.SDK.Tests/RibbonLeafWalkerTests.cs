using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.SDK.Config;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Pins <see cref="RibbonLeafWalker"/>'s presence gates (TASK-064, QC-03): only leaves the build
/// path materialises are enumerated, so the icon/highlight map builders can never assign a
/// permanent proxy slot for a soft-skipped button (push without command / link without url).
/// This is the "zero slots consumed" assertion at the level the logic is headless-testable —
/// <c>ProxyTypePool</c> itself is behind the RevitAPIUI load wall (see .claude/rules/testing.md),
/// and its map-building callers resolve slots exclusively for leaves this walker yields.
/// </summary>
public class RibbonLeafWalkerTests
{
    private static List<RibbonConfig> Ribbon(params ButtonConfig[] buttons) =>
    [
        new RibbonConfig
        {
            Tab = "Test Tab",
            Panels =
            [
                new PanelConfig { Name = "Panel A", Order = 10, Buttons = [.. buttons] },
            ],
        },
    ];

    [Fact]
    public void EnumeratePanels_YieldsEveryPanelWithItsTab_InDeclarationOrder_DuplicatesIncluded()
    {
        List<RibbonConfig> ribbon =
        [
            new() { Tab = "T1", Panels = [new PanelConfig { Name = "A" }, new PanelConfig { Name = "A" }] },
            new() { Tab = "T2", Panels = [new PanelConfig { Name = "B" }] },
        ];

        Assert.Equal([("T1", "A"), ("T1", "A"), ("T2", "B")],
            RibbonLeafWalker.EnumeratePanels(ribbon).Select(x => (x.Tab, x.Panel.Name)));
    }

    [Fact]
    public void PushWithoutCommand_YieldsNoLeaf()
    {
        // QC-03: the builder warns and skips this button — it must consume zero proxy slots.
        var ribbon = Ribbon(new ButtonConfig { Type = ButtonType.Push, Name = "NoCmd" });

        Assert.Empty(RibbonLeafWalker.EnumerateBuildableLeaves(ribbon));
    }

    [Fact]
    public void PushWithWhitespaceCommand_YieldsNoLeaf()
    {
        var ribbon = Ribbon(new ButtonConfig { Type = ButtonType.Push, Name = "Blank", Command = "   " });

        Assert.Empty(RibbonLeafWalker.EnumerateBuildableLeaves(ribbon));
    }

    [Fact]
    public void ResourceLinkWithoutUrl_YieldsNoLeaf()
    {
        var ribbon = Ribbon(new ButtonConfig { Type = ButtonType.ResourceLink, Name = "NoUrl" });

        Assert.Empty(RibbonLeafWalker.EnumerateBuildableLeaves(ribbon));
    }

    [Fact]
    public void BuildablePushAndLink_YieldWithKindPanelAndProjections()
    {
        var ribbon = Ribbon(
            new ButtonConfig
            {
                Type = ButtonType.Push,
                Name = "Cmd",
                Command = "Ns.Cmd",
                Icon = "sync",
                Highlight = ModuleHighlightMode.New,
            },
            new ButtonConfig { Type = ButtonType.ResourceLink, Name = "Docs", Url = "https://example.com" });

        var leaves = RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).ToList();

        Assert.Equal(2, leaves.Count);
        Assert.Equal(("Panel A", "Cmd", RibbonLeafWalker.LeafKind.Command, "sync", (ModuleHighlightMode?)ModuleHighlightMode.New),
            (leaves[0].PanelName, leaves[0].Name, leaves[0].Kind, leaves[0].Icon, leaves[0].Highlight));
        Assert.Equal(("Panel A", "Docs", RibbonLeafWalker.LeafKind.Link, (string?)null, (ModuleHighlightMode?)null),
            (leaves[1].PanelName, leaves[1].Name, leaves[1].Kind, leaves[1].Icon, leaves[1].Highlight));
    }

    [Fact]
    public void StackChildren_OfValidStack_AreRecursed()
    {
        var ribbon = Ribbon(new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "QuickTools",
            Stacked =
            [
                new ButtonConfig { Type = ButtonType.Push, Name = "One", Command = "Ns.One" },
                new ButtonConfig { Type = ButtonType.ResourceLink, Name = "Two", Url = "https://x.example" },
            ],
        });

        var leaves = RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).ToList();

        Assert.Equal(["One", "Two"], leaves.Select(l => l.Name));
    }

    [Fact]
    public void StackWithOneInvalidChild_YieldsNoLeaves_AllOrNothing()
    {
        // BuildStack aborts the WHOLE stack when any child produces no button data, so the
        // gate-passing sibling is never materialised either — it must not reach Assign*.
        var ribbon = Ribbon(new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "QuickTools",
            Stacked =
            [
                new ButtonConfig { Type = ButtonType.Push, Name = "One", Command = "Ns.One" },
                new ButtonConfig { Type = ButtonType.Push, Name = "Broken" }, // no command — invalidates the stack
            ],
        });

        Assert.Empty(RibbonLeafWalker.EnumerateBuildableLeaves(ribbon));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void StackWithWrongChildCount_YieldsNoLeaves(int childCount)
    {
        // BuildStack requires 2 or 3 children and warns + skips otherwise.
        var children = Enumerable.Range(1, childCount)
            .Select(i => new ButtonConfig { Type = ButtonType.Push, Name = $"C{i}", Command = $"Ns.C{i}" })
            .ToList();
        var ribbon = Ribbon(new ButtonConfig { Type = ButtonType.Stack, Name = "Bad", Stacked = children });

        Assert.Empty(RibbonLeafWalker.EnumerateBuildableLeaves(ribbon));
    }

    [Fact]
    public void StackWithPulldownChild_IsValid_AndYieldsTheDropdownItems()
    {
        // CreateButtonData produces data for a Pulldown child, so it does not invalidate the
        // stack; its dropdown items are the leaves (the parent face never is).
        var ribbon = Ribbon(new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "QuickTools",
            Stacked =
            [
                new ButtonConfig { Type = ButtonType.Push, Name = "One", Command = "Ns.One" },
                new ButtonConfig
                {
                    Type = ButtonType.Pulldown,
                    Name = "More",
                    Items = [new PulldownItem { Type = ButtonType.Push, Name = "Item", Command = "Ns.I" }],
                },
            ],
        });

        Assert.Equal(["One", "Item"], RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).Select(l => l.Name));
    }

    [Fact]
    public void PulldownAndSplitButtonItems_AreVisitedWithGates()
    {
        var ribbon = Ribbon(
            new ButtonConfig
            {
                Type = ButtonType.Pulldown,
                Name = "More",
                Items =
                [
                    new PulldownItem { Type = ButtonType.Push, Name = "ToolOne", Command = "Ns.One", Highlight = ModuleHighlightMode.Updated },
                    new PulldownItem { Type = ButtonType.Separator },
                    new PulldownItem { Type = ButtonType.Push, Name = "NoCmdItem" }, // gated
                    new PulldownItem { Type = ButtonType.ResourceLink, Name = "Link", Url = "https://x.example", Icon = "link" },
                ],
            },
            new ButtonConfig
            {
                Type = ButtonType.SplitButton,
                Name = "Export",
                Items = [new PulldownItem { Type = ButtonType.Push, Name = "Pdf", Command = "Ns.Pdf" }],
            });

        var leaves = RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).ToList();

        Assert.Equal(["ToolOne", "Link", "Pdf"], leaves.Select(l => l.Name));
        Assert.Equal(RibbonLeafWalker.LeafKind.Link, leaves[1].Kind);
        Assert.Equal("link", leaves[1].Icon);
        Assert.Equal(ModuleHighlightMode.Updated, leaves[0].Highlight);
    }

    [Fact]
    public void SeparatorAndSlideout_YieldNothing()
    {
        var ribbon = Ribbon(
            new ButtonConfig { Type = ButtonType.Separator, Name = "Sep" },
            new ButtonConfig { Type = ButtonType.Slideout, Name = "Slide" });

        Assert.Empty(RibbonLeafWalker.EnumerateBuildableLeaves(ribbon));
    }

    [Fact]
    public void Leaves_ProjectCommandUrlAndAvailability()
    {
        // TASK-088: the re-registration pass (RegisterModuleButtons) is a projection over the
        // walker, so the leaf must carry the registration payload fields itself.
        var ribbon = Ribbon(
            new ButtonConfig { Type = ButtonType.Push, Name = "Cmd", Command = "Ns.Cmd", Availability = "always" },
            new ButtonConfig { Type = ButtonType.ResourceLink, Name = "Docs", Url = "https://example.com" },
            new ButtonConfig
            {
                Type = ButtonType.Pulldown,
                Name = "More",
                Items = [new PulldownItem { Type = ButtonType.Push, Name = "Item", Command = "Ns.Item", Availability = "document-open" }],
            });

        var leaves = RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).ToList();

        Assert.Equal(("Ns.Cmd", (string?)null, "always"), (leaves[0].Command, leaves[0].Url, leaves[0].Availability));
        Assert.Equal(((string?)null, "https://example.com", (string?)null), (leaves[1].Command, leaves[1].Url, leaves[1].Availability));
        Assert.Equal(("Ns.Item", (string?)null, "document-open"), (leaves[2].Command, leaves[2].Url, leaves[2].Availability));
    }

    [Fact]
    public void EnumerateBuildableLeaves_YieldsDeclarationOrder_AcrossMixedShapes()
    {
        // Slot-assignment order equals enumeration order (TASK-088, AC #2) — pin the DFS:
        // top-level buttons in sequence, Stack children / dropdown items in place of their parent.
        var ribbon = Ribbon(
            new ButtonConfig { Type = ButtonType.Push, Name = "First", Command = "Ns.First" },
            new ButtonConfig
            {
                Type = ButtonType.Stack,
                Name = "Middle",
                Stacked =
                [
                    new ButtonConfig { Type = ButtonType.Push, Name = "StackA", Command = "Ns.A" },
                    new ButtonConfig { Type = ButtonType.ResourceLink, Name = "StackB", Url = "https://b.example" },
                ],
            },
            new ButtonConfig
            {
                Type = ButtonType.SplitButton,
                Name = "Split",
                Items =
                [
                    new PulldownItem { Type = ButtonType.Push, Name = "ItemOne", Command = "Ns.One" },
                    new PulldownItem { Type = ButtonType.Push, Name = "ItemTwo", Command = "Ns.Two" },
                ],
            },
            new ButtonConfig { Type = ButtonType.Push, Name = "Last", Command = "Ns.Last" });

        var names = RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).Select(l => l.Name).ToList();

        Assert.Equal(["First", "StackA", "StackB", "ItemOne", "ItemTwo", "Last"], names);
    }

    [Fact]
    public void EnumerateTopLevel_YieldsEveryTopLevelButton_NoRecursion_NoGates()
    {
        // The hot-reload diff's key universe (RibbonSyncPlanner): all types, gate-free, top level only.
        var ribbon = Ribbon(
            new ButtonConfig { Type = ButtonType.Push, Name = "NoCmd" }, // gate-failing — still a key
            new ButtonConfig
            {
                Type = ButtonType.Stack,
                Name = "TheStack",
                Stacked = [new ButtonConfig { Type = ButtonType.Push, Name = "Child", Command = "Ns.C" }],
            },
            new ButtonConfig { Type = ButtonType.Separator, Name = "Sep" });

        var topLevel = RibbonLeafWalker.EnumerateTopLevel(ribbon).ToList();

        Assert.Equal(["NoCmd", "TheStack", "Sep"], topLevel.Select(x => x.Button.Name));
        Assert.All(topLevel, x => Assert.Equal("Panel A", x.PanelName));
    }

    [Fact]
    public void TryProjectDirectLeaf_ProjectsOnlyGatedPushAndLink()
    {
        var push = new ButtonConfig { Type = ButtonType.Push, Name = "Cmd", Command = "Ns.Cmd" };
        var gateFailPush = new ButtonConfig { Type = ButtonType.Push, Name = "NoCmd" };
        var link = new ButtonConfig { Type = ButtonType.ResourceLink, Name = "Docs", Url = "https://example.com" };
        var stack = new ButtonConfig
        {
            Type = ButtonType.Stack,
            Name = "TheStack",
            Stacked = [new ButtonConfig { Type = ButtonType.Push, Name = "Child", Command = "Ns.C" }],
        };
        var pulldown = new ButtonConfig
        {
            Type = ButtonType.Pulldown,
            Name = "More",
            Items = [new PulldownItem { Type = ButtonType.Push, Name = "Item", Command = "Ns.I" }],
        };

        Assert.Equal("Cmd", RibbonLeafWalker.TryProjectDirectLeaf("Panel A", push)?.Name);
        Assert.Equal(RibbonLeafWalker.LeafKind.Link, RibbonLeafWalker.TryProjectDirectLeaf("Panel A", link)?.Kind);
        // Gate-failing and composite buttons are opaque to the diff — no direct leaf, even when
        // the composite has buildable CHILDREN.
        Assert.Null(RibbonLeafWalker.TryProjectDirectLeaf("Panel A", gateFailPush));
        Assert.Null(RibbonLeafWalker.TryProjectDirectLeaf("Panel A", stack));
        Assert.Null(RibbonLeafWalker.TryProjectDirectLeaf("Panel A", pulldown));
    }

    [Fact]
    public void CompositeParentFaces_AreNotLeaves()
    {
        // The pulldown/split parent has its own live item, but under a different (non-proxy-slot)
        // naming scheme — it must not appear as a leaf.
        var ribbon = Ribbon(new ButtonConfig
        {
            Type = ButtonType.Pulldown,
            Name = "Parent",
            Items = [new PulldownItem { Type = ButtonType.Push, Name = "Child", Command = "Ns.Child" }],
        });

        var leaves = RibbonLeafWalker.EnumerateBuildableLeaves(ribbon).ToList();

        Assert.DoesNotContain(leaves, l => l.Name == "Parent");
        Assert.Single(leaves);
    }

    /// <summary>
    /// TASK-199: a pulldown's face carries its own icon, which must switch theme like a button's; the walker names every
    /// face the builder makes, at the top level and inside a buildable stack. A split button's face is not one: it shows
    /// its current dropdown item, which is tracked as a leaf.
    /// </summary>
    [Fact]
    public void EnumeratePulldownFaces_YieldsEveryBuiltPulldown_TopLevelAndStacked_NotSplitButtons()
    {
        var push = new ButtonConfig { Type = ButtonType.Push, Name = "P", Command = "C.P" };
        var ribbon = Ribbon(
            new ButtonConfig { Type = ButtonType.Pulldown, Name = "Top", Icon = "sync" },
            new ButtonConfig { Type = ButtonType.SplitButton, Name = "Split", Icon = "link" },
            new ButtonConfig
            {
                Type = ButtonType.Stack,
                Name = "S",
                Stacked = [push, new ButtonConfig { Type = ButtonType.Pulldown, Name = "Stacked", Icon = "tools" }],
            },
            new ButtonConfig
            {
                // One stacked child, so the builder aborts the stack and its pulldown is never made.
                Type = ButtonType.Stack,
                Name = "Broken",
                Stacked = [new ButtonConfig { Type = ButtonType.Pulldown, Name = "Never", Icon = "x" }],
            },
            new ButtonConfig { Type = ButtonType.Pulldown, Name = "NoIcon" });

        Assert.Equal(
            [("Panel A", "Top", "sync"), ("Panel A", "Stacked", "tools"), ("Panel A", "NoIcon", null)],
            RibbonLeafWalker.EnumeratePulldownFaces(ribbon).Select(f => (f.PanelName, f.Name, f.Icon)));
    }
}
