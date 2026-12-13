using System;
using System.IO;
using System.Threading;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers thread-safety of ModuleLoader's module list: SnapshotModules() must not throw
/// when called concurrently with LoadAllWithoutStartup() mutations.
/// </summary>
public class ModuleLoaderConcurrencyTests
{
    [Fact]
    public void SnapshotModules_DuringConcurrentReload_DoesNotThrow()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(tempRoot, "m1"));
        File.WriteAllText(Path.Combine(tempRoot, "m1", "module.huml"), "not valid huml");
        try
        {
            var loader = new ModuleLoader();
            Exception? raced = null;
            var stop = false;
            var reader = new Thread(() =>
            {
                try { while (!Volatile.Read(ref stop)) { foreach (var _ in loader.SnapshotModules()) { } } }
                catch (Exception ex) { raced = ex; }
            });
            reader.Start();
            for (int i = 0; i < 200; i++)
                loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
            Volatile.Write(ref stop, true);
            reader.Join();
            Assert.Null(raced);
        }
        finally { try { Directory.Delete(tempRoot, recursive: true); } catch { } }
    }
}
