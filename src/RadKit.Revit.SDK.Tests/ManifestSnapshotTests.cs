using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Services;
using Xunit;
using HumlApi = Huml.Net.HumlSerializer;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-186 AC#3 (CQ-21): <c>IRadKitServiceProvider.GetManifest()</c> hands a module a snapshot, so changing what
/// it returns, ribbon lists included, changes nothing Core holds.
/// </summary>
public sealed class ManifestSnapshotTests
{
    private static ModuleManifest FullManifest()
    {
        var huml = File.ReadAllText(Path.Combine(
            TestAssets.RepoRoot, "src", "RadKit.Revit.SDK.Tests", "GoldenCorpus", "full-manifest.huml"));
        return HumlApi.Deserialize<ModuleManifest>(huml, ManifestHuml.Options)!;
    }

    [Fact]
    public void Snapshot_HoldsEveryValue_AndSharesNoObjectWithTheOriginal()
    {
        var original = FullManifest();
        Assert.NotEmpty(original.Ribbon); // the walk below must reach nested schema types

        var copy = ManifestSnapshot.Of(original);

        AssertDeepCopy(original, copy, nameof(ModuleManifest));
    }

    [Fact]
    public void ChangingTheSnapshot_LeavesTheOriginalAlone()
    {
        var original = FullManifest();
        var name = original.Name;
        var panels = original.Ribbon[0].Panels.Count;

        var copy = ManifestSnapshot.Of(original);
        copy.Name = "changed";
        copy.Ribbon[0].Panels.Clear();

        Assert.Equal(name, original.Name);
        Assert.Equal(panels, original.Ribbon[0].Panels.Count);
    }

    /// <summary>
    /// Walks every public readable instance property: values equal, and no reference-type object other than a string
    /// is shared. A property the copy cannot write back (a private setter, say) fails here rather than being lost.
    /// </summary>
    private static void AssertDeepCopy(object? expected, object? actual, string path)
    {
        if (expected is null || actual is null)
        {
            Assert.True(expected is null && actual is null, $"{path}: one side is null");
            return;
        }

        var type = expected.GetType();
        Assert.Equal(type, actual.GetType());
        if (type.IsValueType || expected is string)
        {
            Assert.True(Equals(expected, actual), $"{path}: {expected} != {actual}");
            return;
        }

        Assert.False(ReferenceEquals(expected, actual), $"{path} is shared with the original");
        if (expected is IList expectedList)
        {
            var actualList = (IList)actual;
            Assert.True(expectedList.Count == actualList.Count, $"{path}: count {expectedList.Count} != {actualList.Count}");
            for (var i = 0; i < expectedList.Count; i++)
                AssertDeepCopy(expectedList[i], actualList[i], $"{path}[{i}]");
            return;
        }

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanRead && p.GetIndexParameters().Length == 0))
            AssertDeepCopy(property.GetValue(expected), property.GetValue(actual), $"{path}.{property.Name}");
    }

    [Fact]
    public void TheFakeProvider_AlsoHandsOutACopy_SoAModuleTestBehavesAsInRevit()
    {
        var services = new RadKit.Revit.SDK.Testing.FakeRadKitServiceProvider();
        services.Manifest.Name = "Rooms";

        var copy = services.GetManifest();
        copy.Name = "changed";

        Assert.Equal("Rooms", services.GetManifest().Name);
        Assert.NotSame(services.Manifest, copy);
    }
}
