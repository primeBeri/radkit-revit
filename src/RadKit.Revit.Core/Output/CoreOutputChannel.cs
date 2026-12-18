using System;
using System.Globalization;
using System.Text;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Output;

/// <summary>
/// Concrete <see cref="IOutputChannel"/> implementation that routes writes into
/// <see cref="OutputState"/>, where <see cref="UI.OutputWindow"/> picks them up.
/// </summary>
/// <remarks>
/// Each instance is attributed to a specific module and command.  The interface
/// methods carry only the message text; attribution lives on the instance so the
/// proxy (TASK-1.4) creates one channel per command execution:
/// <code>
/// var channel = new CoreOutputChannel(manifest.Id, entry.ButtonName);
/// </code>
/// The channel is safe to call from any thread and never blocks: <see cref="OutputState"/>
/// queues every write and applies it on the UI thread in order. A write from a background
/// thread appears when the UI thread is next free, not when the call returns (TASK-158).
/// </remarks>
public sealed class CoreOutputChannel : IOutputChannel
{
    // -----------------------------------------------------------------------
    // Convenience singleton for Core framework writes
    // -----------------------------------------------------------------------

    /// <summary>
    /// A pre-wired channel attributed to the Core framework itself.
    /// Use for output emitted outside any command context (e.g. startup messages).
    /// </summary>
    public static readonly CoreOutputChannel Core = new("Core", string.Empty);

    // -----------------------------------------------------------------------
    // Fields
    // -----------------------------------------------------------------------

    private readonly string _moduleId;
    private readonly string _commandName;

    // -----------------------------------------------------------------------
    // Constructor
    // -----------------------------------------------------------------------

    /// <summary>
    /// Initialises a new channel attributed to the given module and command.
    /// </summary>
    /// <param name="moduleId">
    /// Module identifier (e.g. <c>acme.roomsync</c>).
    /// Pass <c>"Core"</c> or an empty string for non-module writes.
    /// </param>
    /// <param name="commandName">
    /// Human-readable command name (e.g. <c>RoomSync</c>).
    /// Pass an empty string for writes that are not command-scoped.
    /// </param>
    public CoreOutputChannel(string moduleId, string commandName)
        : this(moduleId, commandName, opensWindow: false)
    {
    }

    /// <param name="moduleId">As above.</param>
    /// <param name="commandName">As above.</param>
    /// <param name="opensWindow">
    /// Whether a write opens the Output window at once (<c>output: window</c>); otherwise the command's end shows a
    /// toast, and a write outside a command toasts its block (TASK-394).
    /// </param>
    internal CoreOutputChannel(string moduleId, string commandName, bool opensWindow)
    {
        _moduleId = moduleId;
        _commandName = commandName;
        OpensWindow = opensWindow;
    }

    /// <summary>
    /// Whether this channel's writes open the Output window at once (TASK-394). The proxy sets it to the command's own
    /// <c>output</c> value on the fresh channel it gets for each run.
    /// </summary>
    internal bool OpensWindow { get; set; }

    // -----------------------------------------------------------------------
    // IOutputChannel
    // -----------------------------------------------------------------------

    /// <inheritdoc/>
    public void WriteLine(string message)
    {
        OutputState.Instance.AppendOutput(
            new OutputEntry(_moduleId, _commandName, message, OutputEntryKind.Line));
        OutputPresenter.Default.Written(OpensWindow);
    }

    /// <inheritdoc/>
    public void Write(string message)
    {
        OutputState.Instance.AppendOutput(
            new OutputEntry(_moduleId, _commandName, message, OutputEntryKind.Inline));
    }

    /// <inheritdoc/>
    public void WriteHeader(string title)
    {
        OutputState.Instance.AppendOutput(
            new OutputEntry(_moduleId, _commandName, title, OutputEntryKind.Header));
        OutputPresenter.Default.Written(OpensWindow);
    }

    /// <inheritdoc/>
    public void WriteElementLink(long id, string? label = null)
    {
        var text = string.IsNullOrEmpty(label) ? id.ToString(CultureInfo.InvariantCulture) : label;
        OutputState.Instance.AppendOutput(
            new OutputEntry(_moduleId, _commandName, text, OutputEntryKind.ElementLink) { ElementIdValue = id });
        OutputPresenter.Default.Written(OpensWindow);
    }

    /// <inheritdoc/>
    public void WriteSeparator()
    {
        OutputState.Instance.AppendOutput(
            new OutputEntry(_moduleId, _commandName, string.Empty, OutputEntryKind.Separator));
    }

    /// <inheritdoc/>
    public void Clear() =>
        OutputState.Instance.ClearOutput(_moduleId, _commandName);

    // -----------------------------------------------------------------------
    // Framework-only error helpers (not part of IOutputChannel — TASK-2.2)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Writes a structured exception traceback to the Output pane as a single
    /// <see cref="OutputEntryKind.Error"/> entry.
    /// </summary>
    /// <remarks>
    /// Called by the command proxy when a <see cref="RadKitCommandBase"/> command throws
    /// an unhandled exception.  The entry is rendered as a red monospace block with no
    /// per-line attribution prefix (the module/command header is embedded in the text).
    /// Inner exceptions are chained with a delimiter line.
    /// </remarks>
    public void WriteError(Exception ex)
    {
        var sb = new StringBuilder();
        sb.Append("[ERROR] ").Append(_moduleId);
        if (!string.IsNullOrEmpty(_commandName))
            sb.Append(" · ").Append(_commandName);
        sb.AppendLine();

        for (var e = ex; e is not null; e = e.InnerException)
        {
            sb.Append("Exception: ").AppendLine(e.GetType().FullName);
            sb.Append("Message: ").AppendLine(e.Message);
            if (!string.IsNullOrEmpty(e.StackTrace))
                sb.AppendLine(e.StackTrace);
            if (e.InnerException is not null)
                sb.AppendLine("--- inner exception ---");
        }

        OutputState.Instance.AppendOutput(
            new OutputEntry(_moduleId, _commandName, sb.ToString().TrimEnd(), OutputEntryKind.Error));
    }

    // -----------------------------------------------------------------------
    // Command-block lifecycle (Core-only; called by RadKitCommandProxy — TASK-17)
    // -----------------------------------------------------------------------

    /// <summary>
    /// Marks the start of a command in the shared output history. Records the title and a millisecond
    /// start timestamp but enrols nothing yet — the block is created lazily on the first body write
    /// (in <see cref="OutputHistory"/>), so commands that print nothing produce no block.
    /// </summary>
    internal void BeginCommand(string title) =>
        OutputState.Instance.BeginCommand(_moduleId, _commandName, title, DateTimeOffset.Now);

    /// <summary>
    /// Marks the end of a command. Closes the open block in the history with the <paramref name="outcome"/>
    /// phrase — a no-op when the command wrote nothing. The footer (and its duration) is rendered from the
    /// block's metadata at display time: the history derives elapsed from the block's start to this end
    /// timestamp, so no caller-supplied duration is needed.
    /// </summary>
    /// <param name="outcome">The footer's phrase.</param>
    /// <param name="end">How the command ended: a failure opens the Output window whatever the channel's presentation
    /// (TASK-394); otherwise the block shows as <see cref="OpensWindow"/> says.</param>
    internal void EndCommand(string outcome, CommandEnd end = CommandEnd.Succeeded) =>
        OutputState.Instance.EndCommand(outcome, DateTimeOffset.Now,
            block => OutputPresenter.Default.CommandEnded(block, OpensWindow, end));
}
