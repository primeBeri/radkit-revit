using Autodesk.Revit.DB;

namespace RadKit.Revit.SDK;

/// <summary>
/// User-facing output surface for RAD·kit commands.
/// Commands write human-readable results and progress to this channel;
/// the framework routes the output to the Output pane of the Output &amp; Log window.
/// </summary>
/// <remarks>
/// Commands access this via <see cref="RadKitCommandBase.Output"/>, which is pre-wired
/// by the proxy before <see cref="RadKitCommandBase.Run"/> is called.
/// When invoked outside the RAD·kit proxy (e.g. directly by Revit during testing),
/// the property defaults to <see cref="NullOutputChannel.Instance"/> so no null-check
/// is required in command code.
/// <para><b>Where output goes (TASK-186).</b> While the channel's command runs, writes go to that command's
/// block in the Output window. A channel from <see cref="IRadKitServiceProvider.GetOutputChannel"/> used with no
/// command running, from an event handler or <see cref="IRadKitModule.OnRevitStartup"/>, gets a block of its own,
/// named for the channel; later writes from it join that block until the next command starts or another
/// channel writes. A write from such a channel while some other command runs lands in that command's block,
/// marked with its own module and name. The window opens on the first <see cref="WriteLine"/>, <see cref="WriteHeader"/> or element link, never empty.</para>
/// <para>Writes are queued to Revit's UI thread, so any thread may write; a background write appears when the UI
/// thread is next free.</para>
/// </remarks>
public interface IOutputChannel
{
    /// <summary>Writes <paramref name="message"/> followed by a newline to the Output pane.</summary>
    void WriteLine(string message);

    /// <summary>Writes <paramref name="message"/> to the Output pane without appending a newline.</summary>
    void Write(string message);

    /// <summary>
    /// Clears this channel's open block: the running command's output so far, including lines other channels wrote
    /// into it while the command ran, or the channel's block outside a command. Other blocks are untouched, a channel
    /// with no open block of its own clears nothing, and a running command's later writes still appear. The Output
    /// window's own Clear button clears everything.
    /// </summary>
    void Clear();

    /// <summary>
    /// Writes a formatted header line for visual separation between command sections.
    /// The concrete implementation may surround <paramref name="title"/> with decorators
    /// (e.g. <c>── Title ──</c>) to make it visually distinct from body text.
    /// </summary>
    void WriteHeader(string title);

    /// <summary>
    /// Writes a horizontal separator line to the Output pane.
    /// Use between logically distinct blocks of output within a single command execution.
    /// </summary>
    void WriteSeparator();

#pragma warning disable RS0026 // Two overloads with an optional label: their first parameters (long, ElementId) never
    // compete for one argument, and a null id binds only to ElementId, so no call is ambiguous.
    /// <summary>
    /// Writes a clickable line that selects the element whose id value is <paramref name="id"/> in the active
    /// Revit document when clicked (PyRevit's <c>output.linkify</c> equivalent).
    /// </summary>
    /// <param name="id">The <c>ElementId.Value</c> of the element to select on click.</param>
    /// <param name="label">
    /// The link text. When <see langword="null"/> or empty, the element id value is used.
    /// </param>
    /// <remarks>
    /// The member an implementer writes. It takes the id as a <see cref="long"/>, so an implementation names no
    /// Revit type and constructs outside Revit, as a headless test double does (TASK-186).
    /// </remarks>
    void WriteElementLink(long id, string? label = null);

    /// <summary>
    /// Writes a clickable line that selects element <paramref name="id"/> in the active
    /// Revit document when clicked.
    /// </summary>
    /// <param name="id">The element to select on click. A <see langword="null"/> id writes an invalid-element link.</param>
    /// <param name="label">
    /// The link text. When <see langword="null"/> or empty, the element id value is used.
    /// </param>
    /// <remarks>
    /// A default interface member that forwards to <see cref="WriteElementLink(long, string?)"/>; implementers
    /// don't override it.
    /// </remarks>
    void WriteElementLink(ElementId id, string? label = null)
        => WriteElementLink(id?.Value ?? ElementId.InvalidElementId.Value, label);
#pragma warning restore RS0026
}
