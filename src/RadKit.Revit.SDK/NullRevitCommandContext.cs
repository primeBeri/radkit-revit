using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

namespace RadKit.Revit.SDK;

/// <summary>
/// No-op <see cref="IRevitCommandContext"/> used as a safe default when a command is invoked outside
/// the RAD·kit proxy (e.g. directly by Revit, or constructed in a test). It reports no active document
/// so guarded command code short-circuits cleanly rather than throwing a <see cref="NullReferenceException"/>.
/// </summary>
/// <remarks>
/// Use <see cref="Instance"/> rather than constructing a new instance. <see cref="UiApplication"/> and
/// <see cref="RunTransaction"/> throw <see cref="System.InvalidOperationException"/> by design — there is no
/// Revit session to back them, and silently returning a fake would hide the misuse.
/// </remarks>
public sealed class NullRevitCommandContext : IRevitCommandContext
{
    /// <summary>Gets the shared singleton <see cref="NullRevitCommandContext"/> instance.</summary>
    public static readonly NullRevitCommandContext Instance = new();

    private NullRevitCommandContext() { }

    private const string NoContext =
        "No Revit command context is available — the command was invoked outside the RAD·kit proxy.";

    /// <inheritdoc/>
    public bool HasActiveDocument => false;

    /// <inheritdoc/>
    public UIApplication UiApplication => throw new InvalidOperationException(NoContext);

    /// <inheritdoc/>
    public UIDocument? ActiveUiDocument => null;

    /// <inheritdoc/>
    public Document? ActiveDocument => null;

    /// <inheritdoc/>
    public IReadOnlyCollection<ElementId> SelectedIds => Array.Empty<ElementId>();

    /// <inheritdoc/>
    public Selection? Selection => null;

    /// <inheritdoc/>
    public CommandModifierKeys ModifierKeys => CommandModifierKeys.None;

    /// <inheritdoc/>
    public TransactionStatus RunTransaction(string name, Action<Document> action)
        => throw new InvalidOperationException(NoContext);
}
