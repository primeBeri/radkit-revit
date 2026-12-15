using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Commands;

/// <summary>
/// Production <see cref="IRevitCommandContext"/> handed to a <see cref="RadKitCommandBase"/> command by
/// <see cref="RadKitCommandProxy"/>. Thin orchestration only — it never wraps the Revit object model.
/// </summary>
/// <remarks>
/// Stores only the <see cref="UIApplication"/> and resolves <c>ActiveUIDocument</c> <b>lazily</b> on every
/// access — the active document can change mid-command, so a cached <see cref="UIDocument"/> would go stale
/// (same rule the proxy follows for the Output window's element-link handler). This type needs a live
/// <see cref="UIApplication"/>, so it is not headless-testable; command testability lives at the
/// functional-core layer instead. See <c>.claude/rules/commands.md</c>.
/// </remarks>
internal sealed class RevitCommandContext : IRevitCommandContext
{
    private readonly UIApplication _uiApp;

    /// <param name="uiApp">The running Revit.</param>
    /// <param name="modifierKeys">The keys held at the click, read by the proxy before it resolved the command (TASK-351).</param>
    internal RevitCommandContext(UIApplication uiApp, CommandModifierKeys modifierKeys)
    {
        _uiApp = uiApp;
        ModifierKeys = modifierKeys;
    }

    /// <inheritdoc/>
    public bool HasActiveDocument => _uiApp.ActiveUIDocument is not null;

    /// <inheritdoc/>
    public UIApplication UiApplication => _uiApp;

    /// <inheritdoc/>
    public UIDocument? ActiveUiDocument => _uiApp.ActiveUIDocument;

    /// <inheritdoc/>
    public Document? ActiveDocument => _uiApp.ActiveUIDocument?.Document;

    /// <inheritdoc/>
    public IReadOnlyCollection<ElementId> SelectedIds
    {
        get
        {
            var selection = _uiApp.ActiveUIDocument?.Selection;
            // Materialise a fresh snapshot per read so callers hold an immutable list to feed a pure core.
            return selection is null ? Array.Empty<ElementId>() : new List<ElementId>(selection.GetElementIds());
        }
    }

    /// <inheritdoc/>
    public Selection? Selection => _uiApp.ActiveUIDocument?.Selection;

    /// <inheritdoc/>
    public CommandModifierKeys ModifierKeys { get; }

    /// <inheritdoc/>
    public TransactionStatus RunTransaction(string name, Action<Document> action)
    {
        var doc = _uiApp.ActiveUIDocument?.Document
            ?? throw new InvalidOperationException(
                "RunTransaction requires an active document — guard with HasActiveDocument first.");

        using var transaction = new Transaction(doc, name);
        transaction.Start();
        try
        {
            action(doc);
            // Commit returns the outcome (Committed / RolledBack); surface it to the caller as-is.
            return transaction.Commit();
        }
        catch
        {
            // Roll back and re-throw — the proxy's catch routes the traceback to the Output window.
            transaction.RollBack();
            throw;
        }
    }
}
