using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The Output tab's master list (TASK-31): two pinned view-mode rows ("Last command", and "Last N commands", the
/// retained ring, TASK-055) separated by a rule, above the individual recent command rows newest-first. A row click raises
/// <see cref="SelectionChanged"/> with the chosen <see cref="OutputViewMode"/>; the host
/// (<see cref="OutputTabView"/>) drives the row set from <see cref="OutputHistory"/> events via
/// <see cref="AddBlockRow"/>/<see cref="UpdateBlockRow"/>/<see cref="RemoveBlockRow"/>/
/// <see cref="ClearBlockRows"/> and keeps the highlight in sync via <see cref="SetSelectedMode"/>.
/// </summary>
/// <remarks>
/// Hand-rolled <see cref="Border"/>-row list (the <see cref="SelectFromListWindow"/> pattern) — the
/// history events hand exact deltas, so there is nothing for data binding to add. Selection visuals
/// reuse the <c>RadBorderBrush</c> background convention. Code-only WPF, no WPF-UI implicit styles
/// (see .claude/rules/wpf.md).
/// </remarks>
internal sealed class OutputCommandList : Border
{
    /// <summary>Raised when the user clicks a row. The host applies the selection and re-renders the detail.</summary>
    public Action<OutputViewMode>? SelectionChanged;

    private readonly Border _lastCommandRow;
    private readonly Border _allCommandsRow;
    private readonly StackPanel _blocksHost;
    private readonly List<BlockRow> _blockRows = new();

    private OutputViewMode _selected = OutputViewMode.LastCommand;

    /// <param name="capacity">The history's effective ring size (<see cref="OutputHistory.Capacity"/>, clamped), which the
    /// ring row names: older commands roll off, so "All commands" would promise more than the list keeps (TASK-055).</param>
    public OutputCommandList(int capacity)
    {
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");

        _lastCommandRow = MakeViewModeRow("Last command", OutputViewMode.LastCommand);
        _allCommandsRow = MakeViewModeRow(RingLabel(capacity), OutputViewMode.AllCommands);
        _allCommandsRow.ToolTip = RingToolTip;
        _blocksHost = new StackPanel();

        var rule = new Border { Height = 1, Margin = new Thickness(8, 4, 8, 4) };
        rule.SetResourceReference(BackgroundProperty, "RadBorderBrush");

        var panel = new StackPanel();
        panel.Children.Add(_lastCommandRow);
        panel.Children.Add(_allCommandsRow);
        panel.Children.Add(rule);
        panel.Children.Add(_blocksHost);

        Child = new ScrollViewer
        {
            Content = panel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };

        UpdateSelectionVisuals();
    }

    // -----------------------------------------------------------------------
    // Host-driven mutations
    // -----------------------------------------------------------------------

    /// <summary>Inserts a row for a newly started block at the top (newest-first).</summary>
    public void AddBlockRow(OutputCommandBlock block)
    {
        var sub = new TextBlock
        {
            Text = SubLabel(block),
            FontSize = 11,
            Margin = new Thickness(0, 1, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        sub.SetResourceReference(TextBlock.ForegroundProperty, "RadDimmedForegroundBrush");

        var main = new TextBlock { Text = MainLabel(block), TextTrimming = TextTrimming.CharacterEllipsis };
        main.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var stack = new StackPanel();
        stack.Children.Add(main);
        stack.Children.Add(sub);

        var row = new Border { Padding = new Thickness(8, 4, 8, 4), Cursor = Cursors.Hand, Child = stack };
        var seq = block.Sequence;
        row.MouseLeftButtonUp += (_, _) => Select(OutputViewMode.Pinned(seq));

        _blocksHost.Children.Insert(0, row);
        _blockRows.Insert(0, new BlockRow(seq, row, sub));
        UpdateSelectionVisuals();
    }

    /// <summary>Refreshes a block row's sublabel (e.g. running → outcome + elapsed on close).</summary>
    public void UpdateBlockRow(OutputCommandBlock block)
    {
        foreach (var br in _blockRows)
        {
            if (br.Sequence != block.Sequence) continue;
            br.SubLabel.Text = SubLabel(block);
            return;
        }
    }

    /// <summary>Removes the row for an evicted block.</summary>
    public void RemoveBlockRow(long sequence)
    {
        for (var i = 0; i < _blockRows.Count; i++)
        {
            if (_blockRows[i].Sequence != sequence) continue;
            _blocksHost.Children.Remove(_blockRows[i].Row);
            _blockRows.RemoveAt(i);
            return;
        }
    }

    /// <summary>Clears all per-block rows (keeps the two pinned view-mode rows + rule).</summary>
    public void ClearBlockRows()
    {
        _blocksHost.Children.Clear();
        _blockRows.Clear();
    }

    /// <summary>Sets the highlighted row to match <paramref name="mode"/> without raising <see cref="SelectionChanged"/>.</summary>
    public void SetSelectedMode(OutputViewMode mode)
    {
        _selected = mode;
        UpdateSelectionVisuals();
    }

    // -----------------------------------------------------------------------
    // Internals
    // -----------------------------------------------------------------------

    /// <summary>The ring row's label: how many commands the list keeps, newest first (TASK-055).</summary>
    internal static string RingLabel(int capacity) =>
        capacity == 1 ? "Last 1 command" : $"Last {capacity.ToString(CultureInfo.InvariantCulture)} commands";

    private const string RingToolTip =
        "Every command the window still keeps. Older ones roll off; output-history-size in config.huml sets how many.";

    private Border MakeViewModeRow(string label, OutputViewMode mode)
    {
        var text = new TextBlock { Text = label, FontWeight = FontWeights.SemiBold };
        text.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var row = new Border { Padding = new Thickness(8, 5, 8, 5), Cursor = Cursors.Hand, Child = text };
        row.MouseLeftButtonUp += (_, _) => Select(mode);
        return row;
    }

    private void Select(OutputViewMode mode)
    {
        _selected = mode;
        UpdateSelectionVisuals();
        SelectionChanged?.Invoke(mode);
    }

    private void UpdateSelectionVisuals()
    {
        SetRowSelected(_lastCommandRow, _selected.Kind == OutputViewKind.LastCommand);
        SetRowSelected(_allCommandsRow, _selected.Kind == OutputViewKind.AllCommands);
        foreach (var br in _blockRows)
            SetRowSelected(
                br.Row,
                _selected.Kind == OutputViewKind.Pinned && _selected.PinnedSequence == br.Sequence);
    }

    private static void SetRowSelected(Border row, bool selected)
    {
        if (selected)
            row.SetResourceReference(BackgroundProperty, "RadBorderBrush");
        else
            row.ClearValue(BackgroundProperty);
    }

    private static string MainLabel(OutputCommandBlock b)
    {
        if (!string.IsNullOrEmpty(b.CommandName)) return b.CommandName;
        if (!string.IsNullOrEmpty(b.Title)) return b.Title;
        return string.IsNullOrEmpty(b.ModuleId) ? "(command)" : b.ModuleId;
    }

    private static string SubLabel(OutputCommandBlock b) =>
        b.IsAdHoc
            ? "outside a command"
            : b.IsOpen
            ? "running…"
            : $"{b.Outcome} · {(b.Elapsed ?? TimeSpan.Zero).TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)}s";

    private readonly record struct BlockRow(long Sequence, Border Row, TextBlock SubLabel);
}
