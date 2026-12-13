using RadKit.Revit.SDK;

namespace RadKit.Fixtures.ThrowingFixtureModule;

/// <summary>
/// Integration-test fixture whose <see cref="OnLoad"/> throws, to verify the loader isolates the
/// failure as <c>Error</c> state without taking down the host or the other (happy) module
/// (TASK-026 AC #4). Revit-free by design — its signatures only name <see cref="object"/>.
/// </summary>
public sealed class ThrowingEntry : IRadKitModule
{
    public void OnLoad(IRadKitServiceProvider services)
        => throw new InvalidOperationException("Deliberate OnLoad failure from ThrowingFixtureModule.");

    public void OnRevitStartup(object revitApp) { }
    public void OnRevitShutdown(object revitApp) { }
    public void OnUnload() { }
}
