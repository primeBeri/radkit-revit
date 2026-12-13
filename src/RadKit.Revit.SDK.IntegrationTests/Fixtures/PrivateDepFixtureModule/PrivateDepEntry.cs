using Microsoft.IO;
using RadKit.Revit.SDK;

namespace RadKit.Fixtures.PrivateDepFixtureModule;

/// <summary>
/// Integration-test fixture (TASK-126/181/221): calls into its private dependencies in <see cref="OnLoad"/>, so
/// the module reaches Active only if the module ALC resolved <c>Microsoft.IO.RecyclableMemoryStream</c> and the
/// native <c>e_sqlite3</c> from the module's own folder. Holds the dependency's manager until <see cref="OnUnload"/>, so a reload
/// proves the dependency does not pin the collectible ALC. Revit-free: no Revit event subscription.
/// </summary>
public sealed class PrivateDepEntry : IRadKitModule
{
    private RecyclableMemoryStreamManager? _streams;
    private IRadKitLogger? _log;

    public void OnLoad(IRadKitServiceProvider services)
    {
        _log = services.GetLogger();
        _streams = new RecyclableMemoryStreamManager();
        using (var stream = _streams.GetStream("PrivateDepFixtureModule"))
            stream.WriteByte(1);
        // TASK-221: the native dependency resolves too (OnLoad throws DllNotFoundException otherwise).
        var sqlite = NativeProbe.SqliteVersion();
        _log.Info("PrivateDepFixtureModule loaded; RecyclableMemoryStream from {Location}; e_sqlite3 {SqliteVersion}",
            typeof(RecyclableMemoryStreamManager).Assembly.Location, sqlite);
    }

    public void OnRevitStartup(object revitApp) { }

    public void OnRevitShutdown(object revitApp) { }

    public void OnUnload()
    {
        _streams = null;
        _log?.Info("PrivateDepFixtureModule unloaded");
    }
}
