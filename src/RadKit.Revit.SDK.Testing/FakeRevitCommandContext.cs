using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RadKit.Revit.SDK;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// In-memory <see cref="IRevitCommandContext"/> for tests.
/// </summary>
/// <remarks>
/// <para>
/// All Revit handles are stored as <see cref="object"/> so that constructing this fake never forces
/// <c>RevitAPI.dll</c> / <c>RevitAPIUI.dll</c> to load — it can be <c>new</c>-ed up in the headless
/// runner. The <b>only</b> member usable headless is <see cref="HasActiveDocument"/>; invoking any
/// Revit-typed member (<see cref="UiApplication"/>, <see cref="ActiveDocument"/>,
/// <see cref="SelectedIds"/>, <see cref="Selection"/>, <see cref="RunTransaction"/>) JIT-resolves a
/// Revit type and therefore only works inside a real Revit process (in-Revit tests; see
/// <see cref="RevitCommandRunner"/>). The
/// <c>Set*</c> helpers exist to populate those handles in that integration context.
/// </para>
/// </remarks>
public sealed class FakeRevitCommandContext : IRevitCommandContext
{
    private object? _uiApplication;
    private object? _activeUiDocument;
    private object? _activeDocument;
    private object? _selection;
    private object? _selectedIds;
    private object? _transactionResult;

    /// <summary>Whether a document is "open". Settable; the only member usable in a headless test.</summary>
    public bool HasActiveDocument { get; set; }

    /// <summary>
    /// The modifier keys the command sees as held at its click, e.g. <see cref="CommandModifierKeys.Shift"/> to run it as
    /// Shift-clicked through <see cref="RevitCommandRunner"/> (<see cref="CommandRunOptions.Context"/>). Default
    /// <see cref="CommandModifierKeys.None"/>, a plain click. To test the decision headless, give your pure core the
    /// <see cref="CommandModifierKeys"/> value itself: the enum loads without Revit.
    /// </summary>
    public CommandModifierKeys ModifierKeys { get; set; }

    /// <summary>Names passed to <see cref="RunTransaction"/>, in order (recorded even headless once invoked under Revit).</summary>
    public List<string> TransactionsRun { get; } = new();

    /// <summary>When true, <see cref="RunTransaction"/> invokes the caller action with the set document (integration use).</summary>
    public bool InvokeTransactionAction { get; set; }

    /// <summary>
    /// When true, <see cref="RunTransaction"/> runs the action in a real Revit <see cref="T:Autodesk.Revit.DB.Transaction"/> on the
    /// active document, as RAD·kit does for a command: it commits and returns the status, and when the action
    /// throws it rolls back and rethrows. Use it to test a command that changes the model, on a document you
    /// opened and close without saving. <see cref="InvokeTransactionAction"/> and
    /// <see cref="SetTransactionResult"/> are then ignored. Default false.
    /// </summary>
    public bool UseRevitTransactions { get; set; }

    /// <summary>Sets the <see cref="UIApplication"/> (integration use).</summary>
    public void SetUiApplication(UIApplication uiApplication) => _uiApplication = uiApplication;

    /// <summary>Sets the active <see cref="UIDocument"/> and its document, and flips <see cref="HasActiveDocument"/> (integration use).</summary>
    public void SetActiveDocument(UIDocument activeUiDocument)
    {
        _activeUiDocument = activeUiDocument;
        _activeDocument = activeUiDocument?.Document;
        HasActiveDocument = activeUiDocument is not null;
    }

    /// <summary>
    /// Sets the snapshot returned by <see cref="SelectedIds"/> (integration use): a copy of <paramref name="ids"/>, so
    /// the Revit API's own collections pass as they are (<c>collector.ToElementIds()</c>,
    /// <c>Selection.GetElementIds()</c>) and changing them later changes nothing here.
    /// </summary>
    public void SetSelectedIds(IEnumerable<ElementId> ids) => _selectedIds = ids?.ToList();

    /// <summary>Sets the live <see cref="Selection"/> handle (integration use).</summary>
    public void SetSelection(Selection selection) => _selection = selection;

    /// <summary>Sets the status <see cref="RunTransaction"/> returns (integration use; defaults to <c>Committed</c>).</summary>
    public void SetTransactionResult(TransactionStatus status) => _transactionResult = status;

    /// <inheritdoc/>
    public UIApplication UiApplication =>
        (UIApplication?)_uiApplication ?? throw new InvalidOperationException("No UIApplication set on the fake context.");

    /// <inheritdoc/>
    public UIDocument? ActiveUiDocument => (UIDocument?)_activeUiDocument;

    /// <inheritdoc/>
    public Document? ActiveDocument => (Document?)_activeDocument;

    /// <inheritdoc/>
    public IReadOnlyCollection<ElementId> SelectedIds =>
        (IReadOnlyCollection<ElementId>?)_selectedIds ?? Array.Empty<ElementId>();

    /// <inheritdoc/>
    public Selection? Selection => (Selection?)_selection;

    /// <inheritdoc/>
    /// <exception cref="T:System.InvalidOperationException">
    /// No document is active (<see cref="HasActiveDocument"/> is false), as RAD·kit's context throws; or
    /// <see cref="UseRevitTransactions"/> is true and no active document is set.
    /// </exception>
    public TransactionStatus RunTransaction(string name, Action<Document> action)
    {
        TransactionsRun.Add(name);
        if (!HasActiveDocument)
            throw new InvalidOperationException(
                "RunTransaction requires an active document — guard with HasActiveDocument first.");
        if (UseRevitTransactions)
            return RunRevitTransaction(name, action);
        if (InvokeTransactionAction && _activeDocument is Document doc)
            action(doc);
        return _transactionResult is TransactionStatus status ? status : TransactionStatus.Committed;
    }

    // Mirrors Core's RevitCommandContext.RunTransaction, so a command behaves here as it does under RAD·kit.
    private TransactionStatus RunRevitTransaction(string name, Action<Document> action)
    {
        var doc = _activeDocument as Document
            ?? throw new InvalidOperationException(
                "RunTransaction requires an active document: pass CommandRunOptions.Document, or guard with HasActiveDocument.");

        using var transaction = new Transaction(doc, name);
        transaction.Start();
        try
        {
            action(doc);
            return transaction.Commit();
        }
        catch
        {
            transaction.RollBack();
            throw;
        }
    }
}
