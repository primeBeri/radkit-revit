using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the shared, Revit-free + WPF-free <see cref="OutputLineLayout"/> reducer (TASK-53): the
/// attribution-prefix rule and the per-kind inline-composition state transitions that both the WPF
/// renderer (<c>OutputPane.RenderEntryInto</c>) and the text serialiser (<see cref="OutputHistoryText"/>)
/// consume. Centralising this logic made it headless-testable for the first time — it used to live
/// only inside the WPF renderer. <c>OutputHistoryTextTests</c> still pins the integrated text output.
/// </summary>
public class OutputLineLayoutTests
{
    private static OutputEntry E(OutputEntryKind kind, string text = "x", long? id = null,
                                 string module = "mod", string cmd = "Cmd")
        => new(module, cmd, text, kind) { ElementIdValue = id };

    // ---- Prefix rule -----------------------------------------------------------------------------

    [Fact]
    public void Prefix_BothEmpty_IsEmpty()
        => Assert.Equal(string.Empty, OutputLineLayout.Prefix(string.Empty, string.Empty));

    [Theory]
    [InlineData("mod", "", "[mod] [] ")]
    [InlineData("", "Cmd", "[] [Cmd] ")]
    [InlineData("mod", "Cmd", "[mod] [Cmd] ")]
    public void Prefix_EitherNonEmpty_BracketsBoth(string module, string cmd, string expected)
        => Assert.Equal(expected, OutputLineLayout.Prefix(module, cmd));

    // ---- Stand-alone kinds reset to line start ---------------------------------------------------

    // A [Fact] (not [Theory]) because the case table names internal enum types, which cannot appear
    // in a public test method's signature (CS0051) — they are legal in the body via InternalsVisibleTo.
    [Fact]
    public void StandaloneKinds_AlwaysEndAtLineStart_AndBreak()
    {
        var cases = new[]
        {
            (OutputEntryKind.Header,      OutputSegmentKind.Header),
            (OutputEntryKind.Separator,   OutputSegmentKind.Separator),
            (OutputEntryKind.Error,       OutputSegmentKind.Error),
            (OutputEntryKind.ElementLink, OutputSegmentKind.ElementLink),
        };

        foreach (var (kind, expected) in cases)
        {
            var seg = OutputLineLayout.Resolve(E(kind), atLineStart: false, out var next);

            Assert.Equal(expected, seg.Kind);
            Assert.True(seg.EndsLine);
            Assert.False(seg.ContinuesOpenLine);
            Assert.True(seg.ClosesOpenLineFirst);   // an open inline line preceded → must be closed first
            Assert.True(next);
        }
    }

    [Fact]
    public void StandaloneKind_AtLineStart_DoesNotCloseAPriorLine()
    {
        var seg = OutputLineLayout.Resolve(E(OutputEntryKind.Header), atLineStart: true, out _);
        Assert.False(seg.ClosesOpenLineFirst);
    }

    [Fact]
    public void Header_And_Separator_CarryNoPrefix()
    {
        Assert.Equal(string.Empty, OutputLineLayout.Resolve(E(OutputEntryKind.Header), true, out _).Prefix);
        Assert.Equal(string.Empty, OutputLineLayout.Resolve(E(OutputEntryKind.Separator), true, out _).Prefix);
        Assert.Equal(string.Empty, OutputLineLayout.Resolve(E(OutputEntryKind.Error), true, out _).Prefix);
    }

    [Fact]
    public void ElementLink_CarriesPrefixAndId()
    {
        var seg = OutputLineLayout.Resolve(E(OutputEntryKind.ElementLink, "Wall", id: 42L), true, out _);
        Assert.Equal("[mod] [Cmd] ", seg.Prefix);
        Assert.Equal("Wall", seg.Text);
        Assert.Equal(42L, seg.ElementId);
    }

    // ---- Inline / Line composition ---------------------------------------------------------------

    [Fact]
    public void Inline_AtLineStart_EmitsPrefix_LeavesLineOpen()
    {
        var seg = OutputLineLayout.Resolve(E(OutputEntryKind.Inline, "a="), atLineStart: true, out var next);

        Assert.Equal(OutputSegmentKind.Text, seg.Kind);
        Assert.Equal("[mod] [Cmd] ", seg.Prefix);
        Assert.False(seg.ContinuesOpenLine);
        Assert.False(seg.EndsLine);   // line stays open for the next write
        Assert.False(next);
    }

    [Fact]
    public void Line_ContinuingFromInline_NoPrefix_ContinuesAndCloses()
    {
        // Simulate "a=" (Inline) then "5" (Line): the second resolve starts at !atLineStart.
        var seg = OutputLineLayout.Resolve(E(OutputEntryKind.Line, "5"), atLineStart: false, out var next);

        Assert.Equal(OutputSegmentKind.Text, seg.Kind);
        Assert.Equal(string.Empty, seg.Prefix);   // the continuing Line is not re-prefixed
        Assert.True(seg.ContinuesOpenLine);
        Assert.True(seg.EndsLine);
        Assert.True(next);
    }

    [Fact]
    public void Line_AtLineStart_EmitsPrefix_AndCloses()
    {
        var seg = OutputLineLayout.Resolve(E(OutputEntryKind.Line, "hello"), atLineStart: true, out var next);

        Assert.Equal("[mod] [Cmd] ", seg.Prefix);
        Assert.False(seg.ContinuesOpenLine);
        Assert.True(seg.EndsLine);
        Assert.True(next);
    }

    [Fact]
    public void EmptyAttribution_Text_OmitsPrefix()
    {
        var seg = OutputLineLayout.Resolve(E(OutputEntryKind.Line, "hi", module: "", cmd: ""), true, out _);
        Assert.Equal(string.Empty, seg.Prefix);
    }

    // ---- Reserved kinds are skipped --------------------------------------------------------------

    [Fact]
    public void ReservedKinds_ProduceNone_AndPreserveCursor()
    {
        foreach (var kind in new[] { OutputEntryKind.CommandStart, OutputEntryKind.CommandEnd })
        {
            var seg = OutputLineLayout.Resolve(E(kind), atLineStart: false, out var next);
            Assert.Equal(OutputSegmentKind.None, seg.Kind);
            Assert.False(next);   // cursor unchanged (was mid-line)

            var seg2 = OutputLineLayout.Resolve(E(kind), atLineStart: true, out var next2);
            Assert.Equal(OutputSegmentKind.None, seg2.Kind);
            Assert.True(next2);
        }
    }
}
