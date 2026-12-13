using Autodesk.Revit.DB.Events;
using RadKit.Revit.SDK;

namespace TemplateAuthor.Modules.TemplateModule;

/// <summary>
/// The module's entry point (module.huml's <c>entry-type</c>). RAD·kit calls <see cref="OnLoad"/> when it loads the
/// module, <see cref="OnRevitStartup"/> once Revit is ready, and <see cref="OnUnload"/> before a reload or an update,
/// so everything subscribed here must be unsubscribed there, or the module can't be unloaded. Only OnLoad is
/// required: <c>OnRevitShutdown</c> is left to the interface's empty default, so add it only if you need it.
/// </summary>
public sealed class TemplateSubModuleEntry : IRadKitModule
{
    private IRadKitLogger _log = NullLogger.Instance;
    private EventTracker? _tracker;

    public void OnLoad(IRadKitServiceProvider services)
    {
        _log = services.GetLogger();
        _tracker = new EventTracker(_log);
    }

    // RevitHost.WhenReady runs the callback with a UIApplication both at Revit startup and after a reload.
    public void OnRevitStartup(object revitApp)
        => RevitHost.WhenReady(revitApp, uiApp =>
        {
            var app = uiApp.Application;
            app.DocumentOpened += OnDocumentOpened;
            _tracker!.Register(() => app.DocumentOpened -= OnDocumentOpened);
        }, _log);

    public void OnUnload() => _tracker?.UnsubscribeAll();

    private void OnDocumentOpened(object? sender, DocumentOpenedEventArgs e)
        => _log.Info("Document opened: {DocumentTitle}", e.Document.Title);
}
