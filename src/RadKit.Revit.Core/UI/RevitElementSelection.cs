using System;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Serilog;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Selects and reveals a Revit element from a UI affordance (Output-pane element link or the
/// SelectFromList per-row Locate button).
/// </summary>
/// <remarks>
/// The Output window is <b>modeless</b> (shown with <c>Show()</c>), so a hyperlink click runs
/// outside Revit's API context — calling <c>Selection.SetElementIds</c> / <c>ShowElements</c>
/// directly there throws <c>Autodesk.Revit.Exceptions.InvalidOperationException</c> ("Cannot execute
/// this API outside of the API context"). The work must therefore be marshalled onto the Revit API
/// thread via an <see cref="ExternalEvent"/> — the same bridge the developer-mode reload prompt uses
/// (<c>DevReloadHandler</c>). <see cref="Initialize"/> creates the event during
/// <c>App.OnStartup</c> (the only phase in which <see cref="ExternalEvent.Create"/> is permitted);
/// <see cref="SelectAndShow"/> records the target id and raises it.
/// </remarks>
internal static class RevitElementSelection
{
    private static SelectionHandler? _handler;
    private static ExternalEvent? _event;

    /// <summary>
    /// Creates the element-selection <see cref="ExternalEvent"/>. Must be called once during
    /// <c>App.OnStartup</c> (UIControlledApplication phase) — <see cref="ExternalEvent.Create"/> is
    /// not permitted later.
    /// </summary>
    public static void Initialize()
    {
        _handler = new SelectionHandler();
        _event = ExternalEvent.Create(_handler);
    }

    /// <summary>
    /// Requests selection + zoom of the element with the given raw id value, marshalling the work
    /// onto Revit's API thread. A no-op when <paramref name="idValue"/> is null or the bridge has
    /// not been initialised (e.g. outside a running Revit session).
    /// </summary>
    public static void SelectAndShow(long? idValue)
    {
        if (idValue is null) return;

        var handler = _handler;
        var ev = _event;
        if (handler is null || ev is null)
        {
            Log.Debug("RevitElementSelection: not initialised — ignoring select request for {ElementId}", idValue);
            return;
        }

        handler.SetPending(idValue.Value);
        ev.Raise();
    }

    /// <summary>
    /// The <see cref="IExternalEventHandler"/> that performs the selection on Revit's API thread.
    /// </summary>
    private sealed class SelectionHandler : IExternalEventHandler
    {
        private long _pendingId;
        private readonly object _lock = new();

        /// <summary>Records the element id to select before <see cref="ExternalEvent.Raise"/>.</summary>
        public void SetPending(long id)
        {
            lock (_lock)
                _pendingId = id;
        }

        /// <inheritdoc />
        public void Execute(UIApplication uiApp)
        {
            long pending;
            lock (_lock)
                pending = _pendingId;

            try
            {
                var uiDoc = uiApp.ActiveUIDocument;
                if (uiDoc is null) return;

                var id = new ElementId(pending);
                if (uiDoc.Document.GetElement(id) is null) return; // deleted — ignore

                uiDoc.Selection.SetElementIds(new[] { id });
                uiDoc.ShowElements(id);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "RevitElementSelection: could not select element {ElementId}", pending);
            }
        }

        /// <inheritdoc />
        public string GetName() => "RadKitElementSelection";
    }
}
