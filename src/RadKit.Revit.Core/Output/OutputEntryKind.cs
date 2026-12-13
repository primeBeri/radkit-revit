namespace RadKit.Revit.Core.Output;

/// <summary>
/// Discriminates the visual kind of an <see cref="OutputEntry"/>,
/// so <see cref="UI.OutputWindow"/> renders each variant distinctly.
/// </summary>
internal enum OutputEntryKind
{
    /// <summary>
    /// A complete line of text — rendered with a <c>[Module] [Command]</c> attribution
    /// prefix and treated as a whole logical line.
    /// </summary>
    Line,

    /// <summary>
    /// An inline text fragment — no attribution prefix, no trailing newline.
    /// Continues the current visual line.
    /// </summary>
    Inline,

    /// <summary>
    /// A bold heading decorated with em-dash delimiters (e.g. <c>── Title ──</c>).
    /// Used by <see cref="SDK.IOutputChannel.WriteHeader"/>.
    /// </summary>
    Header,

    /// <summary>
    /// A horizontal rule separating logically distinct output blocks.
    /// Used by <see cref="SDK.IOutputChannel.WriteSeparator"/>.
    /// </summary>
    Separator,

    /// <summary>
    /// A structured exception traceback — rendered as a red monospace block,
    /// with no <c>[Module][Command]</c> attribution prefix.
    /// Written by <see cref="CoreOutputChannel.WriteError"/> when the command proxy
    /// catches an unhandled exception from a <see cref="SDK.RadKitCommandBase"/> command (TASK-2.2).
    /// </summary>
    Error,

    /// <summary>
    /// A clickable element link — rendered as a <c>RadAccentBrush</c> hyperlink that selects
    /// the carried element in the active Revit document on click. The element id is carried in
    /// <see cref="OutputEntry.ElementIdValue"/>. PyRevit's <c>output.linkify</c> equivalent.
    /// Written by <see cref="SDK.IOutputChannel.WriteElementLink"/>.
    /// </summary>
    ElementLink,

    /// <summary>
    /// Reserved — no longer emitted on the live path (TASK-31). Command blocks now live in
    /// <see cref="OutputHistory"/> and the bold accented start header is derived from the block's
    /// metadata (<see cref="OutputBlockText.StartHeader"/>) at render time, not carried as an entry.
    /// </summary>
    CommandStart,

    /// <summary>
    /// Reserved — no longer emitted on the live path (TASK-31). The italic accented footer (outcome +
    /// duration) is derived from the closed block's metadata (<see cref="OutputBlockText.EndFooter"/>)
    /// at render time, not carried as an entry.
    /// </summary>
    CommandEnd,
}
