using RadKit.Revit.SDK;

namespace RadKit.Fixtures.RibbonFixtureModule;

/// <summary>
/// Integration-test fixture entry (TASK-027): loads cleanly. Its only purpose is to carry a ribbon
/// manifest (tab/panel/button) and the <see cref="PingCommand"/> for the ribbon-build, dispatch and
/// proxy-slot-stability tests.
/// </summary>
public sealed class RibbonEntry : IRadKitModule
{
    public void OnLoad(IRadKitServiceProvider services) { }
    public void OnRevitStartup(object revitApp) { }
    public void OnRevitShutdown(object revitApp) { }
    public void OnUnload() { }
}
