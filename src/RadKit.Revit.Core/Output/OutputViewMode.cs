namespace RadKit.Revit.Core.Output;

/// <summary>
/// Which detail view the Output tab's master/detail UI is showing (TASK-31).
/// </summary>
internal enum OutputViewKind
{
    /// <summary>The most recent command's block; auto-advances as new commands start.</summary>
    LastCommand,

    /// <summary>Every retained block, newest-first.</summary>
    AllCommands,

    /// <summary>A specific pinned command block, identified by its <see cref="OutputCommandBlock.Sequence"/>.</summary>
    Pinned,
}

/// <summary>
/// The Output tab's current detail-view selection (TASK-31): one of the two pinned view-modes
/// (<see cref="OutputViewKind.LastCommand"/> / <see cref="OutputViewKind.AllCommands"/>) or a
/// specific pinned command block (<see cref="OutputViewKind.Pinned"/> carrying its
/// <see cref="OutputCommandBlock.Sequence"/>). A Revit-free + WPF-free value type, so the
/// view-selection logic in <see cref="OutputViewSelection"/> is unit-testable headless.
/// </summary>
internal readonly record struct OutputViewMode(OutputViewKind Kind, long PinnedSequence = 0)
{
    /// <summary>The "Last command" pinned view-mode (the default).</summary>
    public static OutputViewMode LastCommand => new(OutputViewKind.LastCommand);

    /// <summary>The ring's pinned view-mode, every retained block; its row reads "Last N commands" (TASK-055).</summary>
    public static OutputViewMode AllCommands => new(OutputViewKind.AllCommands);

    /// <summary>A pinned individual command, identified by its <see cref="OutputCommandBlock.Sequence"/>.</summary>
    public static OutputViewMode Pinned(long sequence) => new(OutputViewKind.Pinned, sequence);
}
