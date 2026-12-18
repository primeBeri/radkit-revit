using System.Linq;
using System.Windows;
using System.Windows.Controls;
using RadKit.Revit.Core.Output;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// The Output tab's root (TASK-31): a master <see cref="OutputCommandList"/> (left) and the detail
/// <see cref="OutputPane"/> (right), split by a draggable <see cref="GridSplitter"/>. Owns the
/// <see cref="OutputViewSelection"/> and <b>all</b> <see cref="OutputHistory"/> subscriptions, turning
/// each history change into a master-list update + a detail action (full re-render for structural
/// changes; an incremental live append for new entries). Replaces the bare <see cref="OutputPane"/> as
/// the Output-tab content in <see cref="OutputWindow"/>.
/// </summary>
/// <remarks>
/// <para><b>Lifecycle:</b> like the former pane, this view is swapped out of the tab-content host on
/// every tab switch (raising <see cref="FrameworkElement.Unloaded"/>). The history subscriptions must
/// therefore be released <b>only</b> via <see cref="Detach"/> (called from <c>OutputWindow.OnClosed</c>),
/// never on <c>Unloaded</c> — output must keep accumulating into the renderers while the Log tab is shown
/// (the TASK-30 rule, now applied at this single subscription point).</para>
///
/// <para><b>Atomicity:</b> the constructor snapshots <c>History.Blocks</c> (prefill) and subscribes in
/// one synchronous stretch — no dispatcher yield between — so the entry stream is partitioned cleanly
/// (nothing missed or double-rendered) even when the window is created mid-stream.</para>
/// </remarks>
internal sealed class OutputTabView : Grid
{
    private readonly OutputCommandList _list = new(OutputState.Instance.History.Capacity);
    private readonly OutputPane _pane = new();
    private readonly OutputViewSelection _selection = new();

    public OutputTabView()
    {
        // [ list (190, min 120) ] [ splitter (auto) ] [ detail (* , min 200) ]
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190), MinWidth = 120 });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 200 });

        SetColumn(_list, 0);
        Children.Add(_list);

        var splitter = new GridSplitter
        {
            Width = 5,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Stretch,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
            ResizeDirection = GridResizeDirection.Columns,
        };
        splitter.SetResourceReference(BackgroundProperty, "RadBorderBrush");
        SetColumn(splitter, 1);
        Children.Add(splitter);

        SetColumn(_pane, 2);
        Children.Add(_pane);

        _list.SelectionChanged = OnUserSelected;

        // ---- Prefill + subscribe (one synchronous stretch — see the class remarks) ----
        var history = OutputState.Instance.History;
        foreach (var block in history.Blocks) // oldest-first; AddBlockRow inserts at top → newest-first
            _list.AddBlockRow(block);
        _selection.Select(OutputViewMode.LastCommand);
        _list.SetSelectedMode(_selection.Mode);
        _pane.ShowView(_selection.Mode, history);

        history.BlockStarted += OnBlockStarted;
        history.EntryAppended += OnEntryAppended;
        history.BlockTruncated += OnBlockTruncated;
        history.BlockEnded += OnBlockEnded;
        history.BlockEvicted += OnBlockEvicted;
        history.BlockRemoved += OnBlockRemoved;
        history.Cleared += OnCleared;
    }

    /// <summary>Releases every <see cref="OutputHistory"/> subscription. Call from <c>OutputWindow.OnClosed</c> only.</summary>
    public void Detach()
    {
        var history = OutputState.Instance.History;
        history.BlockStarted -= OnBlockStarted;
        history.EntryAppended -= OnEntryAppended;
        history.BlockTruncated -= OnBlockTruncated;
        history.BlockEnded -= OnBlockEnded;
        history.BlockEvicted -= OnBlockEvicted;
        history.BlockRemoved -= OnBlockRemoved;
        history.Cleared -= OnCleared;
        _pane.Detach();
    }

    // -----------------------------------------------------------------------
    // Master-list selection (user click)
    // -----------------------------------------------------------------------

    private void OnUserSelected(OutputViewMode mode)
    {
        _selection.Select(mode);
        _pane.ShowView(mode, OutputState.Instance.History);
    }

    /// <summary>
    /// Pins the view to the block with <paramref name="sequence"/>, as if its row were clicked (TASK-394: a toast's
    /// click). A block since evicted falls back to the last command.
    /// </summary>
    public void ShowBlock(long sequence)
    {
        var history = OutputState.Instance.History;
        var mode = history.Blocks.Any(b => b.Sequence == sequence) ? OutputViewMode.Pinned(sequence) : OutputViewMode.LastCommand;
        _selection.Select(mode);
        _list.SetSelectedMode(mode);
        _pane.ShowView(mode, history);
    }

    // -----------------------------------------------------------------------
    // History events (fire on the UI thread — OutputState marshals the mutations)
    // -----------------------------------------------------------------------

    private void OnBlockStarted(OutputCommandBlock block)
    {
        _list.AddBlockRow(block);
        Apply(_selection.OnBlockStarted(block, OutputState.Instance.History.LastCommandBlock));
        _list.SetSelectedMode(_selection.Mode); // keep the pinned view-mode row highlighted, not the new row
    }

    private void OnEntryAppended(OutputCommandBlock block, OutputEntry entry)
    {
        if (_selection.OnEntryAppended(block, OutputState.Instance.History.LastCommandBlock) == OutputViewAction.AppendLive)
            _pane.AppendLive(entry);
    }

    /// <summary>The running block started dropping entries: noted wherever its entries would have appeared (TASK-200).</summary>
    private void OnBlockTruncated(OutputCommandBlock block)
    {
        if (_selection.OnEntryAppended(block, OutputState.Instance.History.LastCommandBlock) == OutputViewAction.AppendLive)
            _pane.AppendTruncationNotice(block);
    }

    private void OnBlockEnded(OutputCommandBlock block)
    {
        _list.UpdateBlockRow(block);
        Apply(_selection.OnBlockEnded(block, OutputState.Instance.History.LastCommandBlock));
    }

    private void OnBlockEvicted(OutputCommandBlock block)
    {
        _list.RemoveBlockRow(block.Sequence);
        Apply(_selection.OnBlockEvicted(block));
        _list.SetSelectedMode(_selection.Mode); // reflect a possible FallBackToLastCommand
    }

    private void OnBlockRemoved(OutputCommandBlock block)
    {
        _list.RemoveBlockRow(block.Sequence);
        Apply(_selection.OnBlockRemoved(block));
        _list.SetSelectedMode(_selection.Mode); // reflect a possible FallBackToLastCommand
    }

    private void OnCleared()
    {
        _list.ClearBlockRows();
        _selection.OnCleared();
        _list.SetSelectedMode(_selection.Mode);
        _pane.ShowView(_selection.Mode, OutputState.Instance.History);
    }

    /// <summary>
    /// Applies a re-render <see cref="OutputViewAction"/> by rendering the current
    /// <see cref="OutputViewSelection.Mode"/>. <see cref="OutputViewAction.AppendLive"/> and
    /// <see cref="OutputViewAction.Ignore"/> are handled at their call sites.
    /// </summary>
    private void Apply(OutputViewAction action)
    {
        switch (action)
        {
            case OutputViewAction.AdvanceToNewest:
            case OutputViewAction.RerenderAll:
            case OutputViewAction.RenderPinned:
            case OutputViewAction.FallBackToLastCommand:
                _pane.ShowView(_selection.Mode, OutputState.Instance.History);
                break;
            default:
                break;
        }
    }
}
