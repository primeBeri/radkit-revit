using Material.Icons;
using Material.Icons.WPF;
using Xunit;

[assembly: AssemblyFixture(typeof(RadKit.Revit.SDK.Tests.MaterialIconCacheOff))]

namespace RadKit.Revit.SDK.Tests;

/// <summary>Turns Material.Icons' shared cache off for the headless run, before any test (TASK-372). Production keeps it:
/// Revit has one UI thread.</summary>
public sealed class MaterialIconCacheOff
{
    public MaterialIconCacheOff() => MaterialIconDataProvider.DisableCache();
}

/// <summary>
/// TASK-372: Material.Icons caches each icon's data in a static Dictionary, with its parsed WPF Geometry. Revit runs
/// every RAD·kit window on one thread, but the headless suite runs each STA test on its own: concurrent inserts corrupted
/// the dictionary ("Operations that change non-concurrent collections must have exclusive access"), and every icon
/// lookup in the process failed after that, a burst of unrelated window tests at once. The test process runs without
/// the cache: <see cref="MaterialIconCacheOff"/>, an assembly fixture, turns it off before any test.
/// </summary>
public sealed class MaterialIconCacheOffTests
{
    [StaFact]
    public void TheTestProcess_KeepsNoSharedMaterialIconCache()
    {
        _ = new MaterialIcon { Kind = MaterialIconKind.Plus };

        Assert.True(MaterialIconDataProvider.Cache is null || MaterialIconDataProvider.Cache.Count == 0,
            $"Material.Icons' shared cache holds {MaterialIconDataProvider.Cache?.Count} icons: parallel STA tests corrupt " +
            "it, so the test assembly must turn it off (MaterialIconCacheOff).");
    }
}
