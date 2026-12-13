using Autodesk.Revit.UI;
using NUnit.Framework;

namespace RadKit.Revit.SDK.IntegrationTests;

/// <summary>
/// End-to-end smoke test for the ricaun.RevitTest integration tier (TASK-025).
/// <para>
/// This runs <b>inside a live Revit</b> (the year configured by the build): the ricaun.RevitTest adapter launches Revit on
/// <c>dotnet test</c>, injects the live <see cref="UIApplication"/> into the
/// <see cref="OneTimeSetUpAttribute"/> method, then executes the parameterless <c>[Test]</c>s.
/// </para>
/// <para>
/// Deliberately <b>read-only</b> — no document mutation, transaction or save — so it passes against
/// Revit running in <b>Viewer mode</b> (no licence checkout; 2025 and 2026 — 2027 has none, TASK-258). Keep it that way: the moment a test
/// here writes to a model it stops being a harness smoke test and risks failing in Viewer mode.
/// </para>
/// </summary>
public class RevitSmokeTests
{
    private UIApplication _uiapp = null!;

    /// <summary>
    /// The ricaun.RevitTest adapter injects the live <see cref="UIApplication"/> here.
    /// Test methods themselves take no parameters and read it from this field.
    /// </summary>
    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void Harness_InjectsLiveUiApplication()
    {
        Assert.That(_uiapp, Is.Not.Null, "ricaun.RevitTest should inject a live UIApplication.");
        Assert.That(_uiapp.Application, Is.Not.Null);
    }

    [Test]
    public void Harness_LaunchesConfiguredRevitYear()
    {
        // The adapter selects the Revit to launch from this assembly's RevitAPI reference
        // (the Nice3point.Revit.Api package pinned per $(RevitYear) — MV-02, TASK-089). Derive
        // the expected year from that same reference, so this asserts the harness targets the
        // CONFIGURED year rather than a hardcoded literal: RevitAPI's assembly major version is
        // the two-digit year (26 → 2026) for every supported Revit.
        var expectedYear = 2000 + typeof(Autodesk.Revit.ApplicationServices.ControlledApplication)
            .Assembly.GetName().Version!.Major;
        Assert.That(_uiapp.Application.VersionNumber, Is.EqualTo(expectedYear.ToString()));
    }
}
