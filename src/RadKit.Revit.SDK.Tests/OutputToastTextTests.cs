using System;
using RadKit.Revit.Core.Output;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-394: a toast's first line and its "N more lines" count are the block's lines as the Output window composes them
/// (<see cref="OutputLineLayout"/>): inline writes join the line they open, without the attribution prefix.
/// </summary>
public sealed class OutputToastTextTests
{
    private static OutputCommandBlock Block(params (OutputEntryKind Kind, string Text)[] entries)
    {
        var history = new OutputHistory();
        history.BeginCommand("acme.tools", "Tidy", "Tidy Tags", DateTimeOffset.Now);
        foreach (var (kind, text) in entries)
            history.AppendEntry(new OutputEntry("acme.tools", "Tidy", text, kind) { ElementIdValue = kind == OutputEntryKind.ElementLink ? 42 : null });
        return history.EndCommand("done", DateTimeOffset.Now)!;
    }

    [Fact]
    public void InlineWrites_JoinTheLineTheyOpen()
    {
        var lines = OutputToastText.Lines(Block(
            (OutputEntryKind.Inline, "Deleted "), (OutputEntryKind.Line, "12 tags"), (OutputEntryKind.Line, "Done")));

        Assert.Equal(["Deleted 12 tags", "Done"], lines);
    }

    [Fact]
    public void AnElementLink_EndsTheOpenLine_AndIsALineOfItsOwn()
    {
        var lines = OutputToastText.Lines(Block(
            (OutputEntryKind.Inline, "Created: "), (OutputEntryKind.ElementLink, "Wall 42")));

        Assert.Equal(["Created:", "Wall 42"], lines);
    }

    [Fact]
    public void MultiLineText_CountsEachLine_AndSeparatorsAndBlankLinesCountNone()
    {
        var lines = OutputToastText.Lines(Block(
            (OutputEntryKind.Header, "Report"), (OutputEntryKind.Separator, ""), (OutputEntryKind.Line, ""),
            (OutputEntryKind.Line, "one\ntwo")));

        Assert.Equal(["Report", "one", "two"], lines);
    }

    [Theory]
    [InlineData(0, "Click to open Output")]
    [InlineData(1, "Click to open Output")]
    [InlineData(2, "and 1 more line · Click to open Output")]
    [InlineData(5, "and 4 more lines · Click to open Output")]
    public void TheHint_CountsTheLinesAfterTheFirst(int lines, string expected)
        => Assert.Equal(expected, OutputToastText.Hint(lines));
}
