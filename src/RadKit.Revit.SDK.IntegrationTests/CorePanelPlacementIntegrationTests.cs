using System;
using System.IO;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using NUnit.Framework;
using RadKit.Revit.Core.Ribbon;
using RadKit.Revit.SDK.Testing;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-216: where Core's own panel goes when Revit refuses the RAD·kit tab. Revit's exceptions have no public
/// constructor, and an uninitialised one hangs Revit when thrown, so each test provokes a real one; none creates a tab
/// (Revit's 20 are shared by the whole session).
/// </summary>
public class CorePanelPlacementIntegrationTests
{
    private const string CoreTab = "RAD·kit";   // created at startup by the production Core add-in (App.cs)
    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void TheTabIsCreated_ThePanelGoesOnIt()
        => Assert.That(CorePanelPlacement.TryCreateCoreTab(_ => { }, CoreTab), Is.True);

    [Test]
    public void TheTabAlreadyExists_ThePanelGoesOnIt()
        // Core made the tab at startup, so Revit refuses a second one with its "already exists" exception.
        => Assert.That(CorePanelPlacement.TryCreateCoreTab(_uiapp.CreateRibbonTab, CoreTab), Is.True);

    [Test]
    public void RevitRefusesTheTab_ThePanelFallsBackToAddIns()
    {
        var refusal = ARealInvalidOperationException();

        Assert.That(CorePanelPlacement.TryCreateCoreTab(_ => throw refusal, CoreTab), Is.False);
    }

    [Test]
    public void AnyOtherFailure_Propagates_ToTheIsolatedStartupStep()
        => Assert.Throws<IOException>(() => CorePanelPlacement.TryCreateCoreTab(_ => throw new IOException("probe"), CoreTab));

    /// <summary>The exception type Revit throws at its tab limit, from a transaction committed before it started.</summary>
    private Autodesk.Revit.Exceptions.InvalidOperationException ARealInvalidOperationException()
    {
        var copy = Path.Combine(Path.GetTempPath(), $"radkit-sample-{Guid.NewGuid():N}.rvt");
        File.Copy(SampleModels.Basic, copy);
        Document? doc = null;
        try
        {
            doc = _uiapp.Application.OpenDocumentFile(copy);
            using var transaction = new Transaction(doc, "TASK-216 probe");
            return Assert.Throws<Autodesk.Revit.Exceptions.InvalidOperationException>(() => transaction.Commit())!;
        }
        finally
        {
            doc?.Close(false);
            File.Delete(copy);
        }
    }
}
