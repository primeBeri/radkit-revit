namespace RadKit.Revit.Core.Output;

/// <summary>
/// What the detail pane should do in response to a history change, given the current view selection
/// (TASK-31). The re-render actions all map to "render the current <see cref="OutputViewSelection.Mode"/>";
/// they are distinct only to make the decision table self-documenting and testable.
/// </summary>
internal enum OutputViewAction
{
    /// <summary>Do nothing — the change does not affect the current view.</summary>
    Ignore,

    /// <summary>Re-render: the newest block (Last command) is now a different/updated block.</summary>
    AdvanceToNewest,

    /// <summary>Re-render: every block (the "Last N commands" view), e.g. a new block at top or an evicted block.</summary>
    RerenderAll,

    /// <summary>Re-render: the pinned block changed state (e.g. closed).</summary>
    RenderPinned,

    /// <summary>Incrementally append the new entry to the live block already on screen.</summary>
    AppendLive,

    /// <summary>The pinned block was evicted; selection reset to Last command and the pane must re-render.</summary>
    FallBackToLastCommand,
}

/// <summary>
/// The pure, Revit-free + WPF-free reducer for the Output tab's master/detail view (TASK-31). Holds the
/// current <see cref="OutputViewMode"/> and turns each <see cref="OutputHistory"/> change into an
/// <see cref="OutputViewAction"/> for the WPF layer to execute. This is the functional core for the
/// auto-advance rule (AC #3) and the view-selection semantics (AC #2), so it is unit-tested headless;
/// the UI only carries out the returned action.
/// </summary>
internal sealed class OutputViewSelection
{
    /// <summary>The current view selection. Defaults to <see cref="OutputViewMode.LastCommand"/>.</summary>
    public OutputViewMode Mode { get; private set; } = OutputViewMode.LastCommand;

    /// <summary>Sets the current selection (a master-list row click).</summary>
    public void Select(OutputViewMode mode) => Mode = mode;

    /// <summary>
    /// True only when "Last command" is selected — the one mode a newly started command follows into
    /// view (AC #3). A pinned individual command or the "Last N commands" view is never hijacked.
    /// </summary>
    public bool ShouldAutoAdvanceOnNewBlock() => Mode.Kind == OutputViewKind.LastCommand;

    /// <summary>
    /// A new block was created. <paramref name="shown"/> is the block "Last command" shows after the change
    /// (<see cref="OutputHistory.LastCommandBlock"/>); in that view an event for any other block is ignored, so a block
    /// written outside a command never moves it off the command the user ran (TASK-274). The same holds for
    /// <see cref="OnEntryAppended"/> and <see cref="OnBlockEnded"/>.
    /// </summary>
    public OutputViewAction OnBlockStarted(OutputCommandBlock block, OutputCommandBlock? shown) => Mode.Kind switch
    {
        OutputViewKind.LastCommand => Shows(shown, block) ? OutputViewAction.AdvanceToNewest : OutputViewAction.Ignore, // AC #3
        OutputViewKind.AllCommands => OutputViewAction.RerenderAll,     // new block appears at top
        _ => OutputViewAction.Ignore,          // Pinned — not hijacked
    };

    /// <summary>A body entry was appended to the open block.</summary>
    public OutputViewAction OnEntryAppended(OutputCommandBlock block, OutputCommandBlock? shown) => Mode.Kind switch
    {
        // All shows every block, so the open one too; Last command only the block it shows (AC #4, TASK-274).
        OutputViewKind.LastCommand => Shows(shown, block) ? OutputViewAction.AppendLive : OutputViewAction.Ignore,
        OutputViewKind.AllCommands => OutputViewAction.AppendLive,
        // Pinned: only if the explicitly pinned block is the one still running (AC #4 when pinned).
        OutputViewKind.Pinned => block.Sequence == Mode.PinnedSequence && block.IsOpen
                                          ? OutputViewAction.AppendLive
                                          : OutputViewAction.Ignore,
        _ => OutputViewAction.Ignore,
    };

    private static bool Shows(OutputCommandBlock? shown, OutputCommandBlock block) => shown?.Sequence == block.Sequence;

    /// <summary>The open block was closed (outcome + elapsed now known).</summary>
    public OutputViewAction OnBlockEnded(OutputCommandBlock block, OutputCommandBlock? shown) => Mode.Kind switch
    {
        OutputViewKind.LastCommand => Shows(shown, block) ? OutputViewAction.AdvanceToNewest : OutputViewAction.Ignore, // its footer
        OutputViewKind.AllCommands => OutputViewAction.RerenderAll,
        OutputViewKind.Pinned => block.Sequence == Mode.PinnedSequence
                                          ? OutputViewAction.RenderPinned
                                          : OutputViewAction.Ignore,
        _ => OutputViewAction.Ignore,
    };

    /// <summary>
    /// A block was rolled out of the ring. If the pinned block itself was evicted, the selection falls
    /// back to Last command (a pinned view of a gone block would be stale).
    /// </summary>
    public OutputViewAction OnBlockEvicted(OutputCommandBlock block)
    {
        switch (Mode.Kind)
        {
            case OutputViewKind.AllCommands:
                return OutputViewAction.RerenderAll;
            case OutputViewKind.Pinned when block.Sequence == Mode.PinnedSequence:
                Mode = OutputViewMode.LastCommand;
                return OutputViewAction.FallBackToLastCommand;
            default:
                // Last command shows the newest block, which an oldest-eviction never affects.
                return OutputViewAction.Ignore;
        }
    }

    /// <summary>
    /// A channel removed its own open block (<see cref="OutputHistory.ClearOwn"/>, TASK-186). Unlike an eviction it
    /// is the newest block, so Last command re-renders what is now newest; a pinned view of it falls back.
    /// </summary>
    public OutputViewAction OnBlockRemoved(OutputCommandBlock block)
    {
        switch (Mode.Kind)
        {
            case OutputViewKind.LastCommand:
                return OutputViewAction.AdvanceToNewest;
            case OutputViewKind.AllCommands:
                return OutputViewAction.RerenderAll;
            case OutputViewKind.Pinned when block.Sequence == Mode.PinnedSequence:
                Mode = OutputViewMode.LastCommand;
                return OutputViewAction.FallBackToLastCommand;
            default:
                return OutputViewAction.Ignore;
        }
    }

    /// <summary>The ring was cleared. Selection resets to Last command (which then renders empty).</summary>
    public OutputViewAction OnCleared()
    {
        Mode = OutputViewMode.LastCommand;
        return OutputViewAction.AdvanceToNewest;
    }
}
