using Autodesk.Revit.UI;
using NUnit.Framework;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// TASK-150 AC#1 (decision-015): <see cref="RevitHost.WhenReady"/> removes the
/// <c>OnRevitStartup(object)</c> type switch. In-Revit tier because its signature names
/// <see cref="UIApplication"/>: the headless runner cannot even call it (the RevitAPIUI load wall).
/// The start-up path (a <c>UIControlledApplication</c>, deferred to <c>ApplicationInitialized</c>) cannot
/// be reached from a test, which runs after start-up; the Revit smoke covers it through AlphaModule.
/// Read-only, so it runs in Viewer mode.
/// </summary>
public class RevitHostIntegrationTests
{
    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void WhenReady_OnReload_CallsReadyAtOnceWithTheSameUIApplication()
    {
        UIApplication? seen = null;

        RevitHost.WhenReady(_uiapp, app => seen = app, new CountingLogger());

        Assert.That(seen, Is.SameAs(_uiapp));
    }

    [Test]
    public void WhenReady_RefusesAnythingButTheTwoHostTypes()
    {
        var ex = Assert.Throws<ArgumentException>(() => RevitHost.WhenReady(new object(), _ => { }, new CountingLogger()));
        Assert.That(ex!.Message, Does.Contain("System.Object"));
        Assert.Throws<ArgumentNullException>(() => RevitHost.WhenReady(null!, _ => { }, new CountingLogger()));
        Assert.Throws<ArgumentNullException>(() => RevitHost.WhenReady(_uiapp, null!, new CountingLogger()));
        Assert.Throws<ArgumentNullException>(() => RevitHost.WhenReady(_uiapp, _ => { }, null!));
    }

    [Test]
    public void WhenReady_OnReload_AFailingCallbackPropagates_NotLogged()
    {
        // At reload the call is synchronous inside OnRevitStartup, where Core's per-module isolation
        // catches it and puts the module in Error; the logger is for the deferred start-up call only.
        var log = new CountingLogger();

        Assert.Throws<InvalidOperationException>(
            () => RevitHost.WhenReady(_uiapp, _ => throw new InvalidOperationException("boom"), log));
        Assert.That(log.Count, Is.Zero);
    }

    /// <summary>Counts every call (this project does not reference SDK.Testing's fakes).</summary>
    private sealed class CountingLogger : IRadKitLogger
    {
        public int Count { get; private set; }
        public void Trace(string message, params object[] args) => Count++;
        public void Debug(string message, params object[] args) => Count++;
        public void Info(string message, params object[] args) => Count++;
        public void Warning(string message, params object[] args) => Count++;
        public void Error(string message, params object[] args) => Count++;
        public void Error(Exception ex, string message, params object[] args) => Count++;
        public void Fatal(string message, params object[] args) => Count++;
        public void Fatal(Exception ex, string message, params object[] args) => Count++;
    }
}