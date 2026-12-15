using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI;
using RadKit.Revit.SDK;

namespace AlphaModule;

public class AlphaModuleEntry : IRadKitModule
{
    private IRadKitLogger? _log;
    private EventTracker? _tracker;

    public void OnLoad(IRadKitServiceProvider services)
    {
        _log = services.GetLogger();
        _tracker = new EventTracker(_log);
        _log.Info("AlphaModule loaded");
    }

    // decision-015: RevitHost.WhenReady replaces the UIControlledApplication / UIApplication type switch.
    public void OnRevitStartup(object revitApp)
        => RevitHost.WhenReady(revitApp, uiApp =>
        {
            var app = uiApp.Application;
            app.DocumentOpened += OnDocumentOpened;
            _tracker!.Register(() => app.DocumentOpened -= OnDocumentOpened);
        }, _log!);

    public void OnRevitShutdown(object revitApp) { }

    public void OnUnload()
    {
        _tracker?.UnsubscribeAll();
        _log?.Info("AlphaModule unloaded");
    }

    private void OnDocumentOpened(object? sender, DocumentOpenedEventArgs e)
        => _log!.Info("AlphaModule: document opened: {DocumentTitle}", e.Document.Title);
}

/// <summary>
/// The Hello buttons: a themed alert through the UI service, the path a module copies (TASK-087). It logs the modifier
/// keys it was clicked with (TASK-351), which smoke leg 351-1 reads.
/// </summary>
public class HelloCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        Log.Info("HelloCommand ran with modifier keys {ModifierKeys}", Context.ModifierKeys);
        Ui.Alert("Hello from AlphaModule v2!", "Alpha");
        return Result.Succeeded;
    }
}

public class ThrowTestCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        Output.WriteHeader("Throw Test");
        Output.WriteLine("Step 1: command started.");
        Output.WriteLine("Step 2: about to do some fake work…");
        Output.WriteLine("Step 3: something went wrong — throwing now.");

        throw new InvalidOperationException("This is a deliberate test exception from AlphaModule.");
    }
}

/// <summary>
/// Creates a few persistent model lines and writes a clickable Output element link for each one,
/// so the output-link click-through (select + zoom) can be demonstrated against live elements
/// (unlike the element-deleting demos). Model lines on a sketch plane through the origin are used
/// because their creation does not depend on the active view's type.
/// </summary>
public class CreateDemoElementsCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        Output.WriteHeader("Create Demo Elements");

        if (!Context.HasActiveDocument)
        {
            Output.WriteLine("No active document — open a project and try again.");
            return Result.Cancelled;
        }

        // A 10-foot right triangle of model lines in the world XY plane (z = 0). Its geometry is the Revit-free
        // DemoTriangle, which AlphaModule.Tests checks headless.
        var created = new List<ElementId>();
        var status = Context.RunTransaction("Create demo model lines", doc =>
        {
            var sketch = SketchPlane.Create(doc, Plane.CreateByNormalAndOrigin(XYZ.BasisZ, XYZ.Zero));
            foreach (var (start, end) in DemoTriangle.Edges(size: 10))
            {
                var line = Line.CreateBound(new XYZ(start.X, start.Y, 0), new XYZ(end.X, end.Y, 0));
                var curve = doc.Create.NewModelCurve(line, sketch);
                created.Add(curve.Id);
            }
        });

        if (status != TransactionStatus.Committed)
        {
            Output.WriteLine($"Transaction did not commit ({status}) — no elements created.");
            return Result.Failed;
        }

        Output.WriteLine($"Created {created.Count} model line(s). Click a link to select and zoom:");
        for (var i = 0; i < created.Count; i++)
            Output.WriteElementLink(created[i], DemoTriangle.LinkLabel(i, created[i].Value));

        return Result.Succeeded;
    }
}
