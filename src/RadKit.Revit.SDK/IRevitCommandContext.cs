using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

namespace RadKit.Revit.SDK;

/// <summary>
/// Thin, fakeable <b>orchestration</b> surface handed to a <see cref="RadKitCommandBase"/> command:
/// active document/UIDocument handles, the current selection, and a named-transaction runner.
/// </summary>
/// <remarks>
/// <para>
/// <b>Deliberately not a wrapper.</b> RAD·kit does <i>not</i> abstract the Revit object model —
/// <see cref="Document"/>, <see cref="Autodesk.Revit.DB.Element"/> and <see cref="Autodesk.Revit.DB.ElementId"/> are
/// surfaced as-is and you use them directly. Only orchestration (which document, what is selected, run-this-in-a-named-
/// transaction) sits behind this interface, which keeps the framework's maintenance bounded.
/// </para>
/// <para>
/// <b>How this enables headless testing.</b> Real <see cref="Document"/>/<see cref="Autodesk.Revit.DB.Element"/> are
/// native-backed and cannot be constructed in a headless test process, so this context is not the
/// unit you test directly. Its value is the seam it creates for the <i>imperative-shell /
/// functional-core</i> pattern: your command's <see cref="RadKitCommandBase.Run"/> (the shell) reads
/// this context, pulls plain values off Revit objects (ids, doubles, strings), and delegates the
/// decisions to pure <see langword="static"/> functions that take POCOs and return POCOs — and those
/// functions are unit-tested headless. See <c>docs/conventions/command-authoring.md</c>.
/// </para>
/// </remarks>
public interface IRevitCommandContext
{
    /// <summary>
    /// <see langword="true"/> when a document is open and active. Guard with this before reading
    /// <see cref="ActiveDocument"/> or calling <see cref="RunTransaction"/>; a command with nothing
    /// to act on should typically return <see cref="Result.Cancelled"/>.
    /// </summary>
    bool HasActiveDocument { get; }

    /// <summary>
    /// The active <see cref="UIApplication"/>. Always non-null on the normal proxy dispatch path.
    /// This is the documented escape hatch for anything the thin context deliberately does not cover
    /// (app events, posting commands); reaching for it re-couples the command to Revit and is not
    /// headless-testable.
    /// </summary>
    /// <exception cref="System.InvalidOperationException">
    /// Thrown by the null-object default when the command is invoked outside the RAD·kit proxy.
    /// </exception>
    UIApplication UiApplication { get; }

    /// <summary>The active <see cref="UIDocument"/>, or <see langword="null"/> when no document is open.</summary>
    UIDocument? ActiveUiDocument { get; }

    /// <summary>
    /// Convenience for <c>ActiveUiDocument?.Document</c> — the active <see cref="Document"/>, or
    /// <see langword="null"/> when no document is open.
    /// </summary>
    Document? ActiveDocument { get; }

    /// <summary>
    /// An immutable snapshot of the currently selected element ids (empty, never <see langword="null"/>).
    /// This is the value you hand to a pure functional core; it does not change if the selection does.
    /// </summary>
    IReadOnlyCollection<ElementId> SelectedIds { get; }

    /// <summary>
    /// The live <see cref="Autodesk.Revit.UI.Selection.Selection"/> handle — the escape hatch for
    /// <i>changing</i> the selection (<c>SetElementIds</c>) or interactive picking (<c>PickObject</c>).
    /// <see langword="null"/> when no document is open. Prefer <see cref="SelectedIds"/> for reading.
    /// </summary>
    Selection? Selection { get; }

    /// <summary>
    /// The modifier keys held when the command started: for a ribbon click, including a pulldown's item or a split
    /// button's face or drop-down item, the keys held as it was clicked. Use it to give a Shift-click an alternative behaviour, as pyRevit does.
    /// </summary>
    /// <remarks>
    /// RAD·kit reads the keys before it does anything else for the command, including loading it on its first run.
    /// A default member (<see cref="CommandModifierKeys.None"/>), so an implementation written before it still compiles.
    /// Decide what the keys mean in your pure core, and test it with <c>FakeRevitCommandContext.ModifierKeys</c>.
    /// </remarks>
    CommandModifierKeys ModifierKeys => CommandModifierKeys.None;

    /// <summary>
    /// Runs <paramref name="action"/> inside a single named Revit transaction over the active document.
    /// The named entry appears in Revit's undo history.
    /// </summary>
    /// <param name="name">The transaction name shown in the undo history.</param>
    /// <param name="action">
    /// The model edits to perform; receives the active <see cref="Document"/> so the body never has to
    /// re-resolve or null-check it.
    /// </param>
    /// <returns>The <see cref="Autodesk.Revit.DB.TransactionStatus"/> returned by the commit (e.g. <c>Committed</c>, <c>RolledBack</c>).</returns>
    /// <remarks>
    /// On an exception from <paramref name="action"/> the transaction is rolled back and the exception
    /// is re-thrown — the RAD·kit proxy routes the traceback to the Output window. Never swallow it here.
    /// </remarks>
    /// <exception cref="System.InvalidOperationException">Thrown when no document is active (guard with <see cref="HasActiveDocument"/>).</exception>
    TransactionStatus RunTransaction(string name, Action<Document> action);
}
