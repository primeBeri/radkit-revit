using System;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers the Revit-free + WPF-free <see cref="OutputHistoryText"/> serialiser (TASK-32): the per-kind
/// text mapping, inline composition, the Save-only divergences (oldest-first ordering, rule text for
/// separators, <c>(id: N)</c> on element links), and the block header/footer/truncation framing. Pure
/// POCO logic, so it runs headless like <see cref="OutputHistoryTests"/>. This is the contract that pins
/// fidelity with <c>OutputPane.RenderEntryInto</c>.
/// </summary>
public class OutputHistoryTextTests
{
    private static readonly DateTimeOffset T0 = new(2026, 6, 26, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Builds a one-command history and returns its single block (open if <paramref name="close"/> is false).</summary>
    private static OutputCommandBlock SingleBlock(Action<OutputHistory> body, bool close = true)
    {
        var history = new OutputHistory();
        history.BeginCommand("mod", "Greet", "Greet", T0);
        body(history);
        if (close) history.EndCommand("completed successfully", T0.AddSeconds(2));
        return Assert.Single(history.Blocks);
    }

    private static OutputEntry E(string text, OutputEntryKind kind, long? id = null, string module = "mod", string cmd = "Greet")
        => new(module, cmd, text, kind) { ElementIdValue = id };

    private static void RunCmd(OutputHistory h, string cmd, DateTimeOffset start)
    {
        h.BeginCommand("mod", cmd, cmd, start);
        h.AppendEntry(new OutputEntry("mod", cmd, $"body-{cmd}", OutputEntryKind.Line));
        h.EndCommand("completed successfully", start.AddSeconds(1));
    }

    // ---- block framing --------------------------------------------------------------------------

    [Fact]
    public void Block_ClosedCommand_RendersHeaderBodyFooter()
    {
        var block = SingleBlock(h => h.AppendEntry(E("hello", OutputEntryKind.Line)));
        var text = OutputHistoryText.Block(block);

        Assert.Contains(OutputBlockText.StartHeader("mod", "Greet", "Greet", T0), text);
        Assert.Contains("[mod] [Greet] hello", text);
        Assert.Contains("Command completed successfully", text); // footer
        Assert.Contains("Duration", text);
    }

    [Fact]
    public void Block_OpenCommand_OmitsFooter()
    {
        var block = SingleBlock(h => h.AppendEntry(E("working", OutputEntryKind.Line)), close: false);
        var text = OutputHistoryText.Block(block);

        Assert.Contains("[mod] [Greet] working", text);
        Assert.DoesNotContain("Command completed", text);
        Assert.DoesNotContain("Duration", text);
    }

    [Fact]
    public void Block_WithTruncation_IncludesMarker()
    {
        var history = new OutputHistory(size: 5, entryCap: 2);
        history.BeginCommand("mod", "Chatty", "Chatty", T0);
        for (var i = 0; i < 4; i++)
            history.AppendEntry(new OutputEntry("mod", "Chatty", $"line{i}", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        var text = OutputHistoryText.Block(Assert.Single(history.Blocks));
        Assert.Contains(OutputBlockText.TruncationMarker(2), text); // 4 entries, cap 2 → 2 dropped
    }

    // ---- per-kind mapping -----------------------------------------------------------------------

    [Fact]
    public void Block_AttributionPrefix_OnLine_NotHeaderOrSeparator()
    {
        var block = SingleBlock(h =>
        {
            h.AppendEntry(E("a line", OutputEntryKind.Line));
            h.AppendEntry(E("a header", OutputEntryKind.Header));
            h.AppendEntry(E("", OutputEntryKind.Separator));
        });
        var text = OutputHistoryText.Block(block);

        Assert.Contains("[mod] [Greet] a line", text);
        Assert.Contains("── a header ──", text);
        Assert.DoesNotContain("[mod] [Greet] ── a header", text); // header carries no prefix
    }

    [Fact]
    public void Block_InlineThenLine_ComposeOnOneLine_WithSinglePrefix()
    {
        var block = SingleBlock(h =>
        {
            h.AppendEntry(E("a=", OutputEntryKind.Inline));
            h.AppendEntry(E("5", OutputEntryKind.Line));
        });
        var text = OutputHistoryText.Block(block);

        Assert.Contains("[mod] [Greet] a=5\n", text);
        Assert.DoesNotContain("a=[mod]", text); // the continuing Line is not re-prefixed
    }

    [Fact]
    public void Block_Separator_RendersRuleText()
    {
        var block = SingleBlock(h => h.AppendEntry(E("", OutputEntryKind.Separator)));
        Assert.Contains("────", OutputHistoryText.Block(block)); // box-drawing rule, not the em-dash header
    }

    [Fact]
    public void Block_ElementLink_RendersLabelAndId()
    {
        var block = SingleBlock(h => h.AppendEntry(E("Wall 12", OutputEntryKind.ElementLink, id: 348201L)));
        Assert.Contains("[mod] [Greet] Wall 12 (id: 348201)", OutputHistoryText.Block(block));
    }

    [Fact]
    public void Block_Error_RendersVerbatim_NoPrefix()
    {
        var block = SingleBlock(h => h.AppendEntry(E("[ERROR] mod · Greet\nBoom", OutputEntryKind.Error)));
        var text = OutputHistoryText.Block(block);

        Assert.Contains("[ERROR] mod · Greet\nBoom", text);
        Assert.DoesNotContain("[mod] [Greet] [ERROR]", text);
    }

    [Fact]
    public void Block_EmptyAttribution_OmitsPrefix()
    {
        var history = new OutputHistory();
        history.BeginCommand("", "", "Anon", T0);
        history.AppendEntry(new OutputEntry("", "", "hi", OutputEntryKind.Line));
        history.EndCommand("completed successfully", T0.AddSeconds(1));

        // The header always carries bracketed attribution; only the per-line body prefix is omitted.
        var text = OutputHistoryText.Block(Assert.Single(history.Blocks));
        Assert.Contains("\nhi\n", text);
        Assert.DoesNotContain("[] [] hi", text);
    }

    // ---- All() ----------------------------------------------------------------------------------

    [Fact]
    public void All_RendersBlocksOldestFirst_WithInterBlockSeparator()
    {
        var history = new OutputHistory();
        RunCmd(history, "A", T0);
        RunCmd(history, "B", T0.AddMinutes(1));

        var text = OutputHistoryText.All(history);
        var idxA = text.IndexOf("body-A", StringComparison.Ordinal);
        var idxB = text.IndexOf("body-B", StringComparison.Ordinal);

        Assert.True(idxA >= 0 && idxB >= 0);
        Assert.True(idxA < idxB, "oldest command (A) should appear before newest (B)");
        Assert.Contains("────", text); // inter-block rule
    }

    [Fact]
    public void All_SingleBlock_NoSeparator()
    {
        var history = new OutputHistory();
        RunCmd(history, "A", T0);
        Assert.DoesNotContain("────", OutputHistoryText.All(history)); // no divider, no separator entry
    }

    [Fact]
    public void All_EmptyHistory_ReturnsEmptyString()
        => Assert.Equal(string.Empty, OutputHistoryText.All(new OutputHistory()));
}
