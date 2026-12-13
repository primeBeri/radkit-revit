using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Services;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests.SettingsGuide;

// ---- the example in docs/conventions/module-settings.md, verbatim (TheGuidesExample_IsThisCode checks it) ----
public enum SyncUnits { Millimetres, Metres }

public sealed class RoomSyncSettings
{
    public string LastFolder { get; set; } = "";
    public SyncUnits Units { get; set; } = SyncUnits.Millimetres;
    public List<string> RecentProjects { get; set; } = new();
}

public sealed class RoomSyncModule : IRadKitModule
{
    private IRadKitServiceProvider _services = NullRadKitServiceProvider.Instance;
    private RoomSyncSettings _settings = new();

    public void OnLoad(IRadKitServiceProvider services)
    {
        _services = services;
        _settings = services.GetSettings<RoomSyncSettings>(); // defaults the first time
    }

    public void Remember(string folder)
    {
        _settings.LastFolder = folder;
        _services.SaveSettings(_settings);
    }
}
// ---- end of the example ----

/// <summary>TASK-086 AC#6: the guide's example compiles, runs, and is the code shown in the guide.</summary>
public sealed class ModuleSettingsGuideTests
{
    [Fact]
    public void TheGuidesExample_RemembersAFolder_AcrossLoads()
    {
        var services = new FakeRadKitServiceProvider();
        var module = new RoomSyncModule();
        module.OnLoad(services);

        module.Remember(@"D:\Jobs\North");

        Assert.Equal(@"D:\Jobs\North", services.GetSettings<RoomSyncSettings>().LastFolder);
    }

    [Fact]
    public void TheGuidesExample_RoundTripsThroughCoresStore()
    {
        var dir = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "guide-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new ModuleSettingsStore(dir, new FakeRadKitLogger());
            store.Save(new RoomSyncSettings { LastFolder = "D:\\Jobs", Units = SyncUnits.Metres, RecentProjects = { "North" } });

            var loaded = store.Load<RoomSyncSettings>();

            Assert.Equal(SyncUnits.Metres, loaded.Units);
            Assert.Equal(new[] { "North" }, loaded.RecentProjects);
            Assert.Contains("recent-projects:", File.ReadAllText(Path.Combine(dir, "settings.huml")));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void TheGuidesExample_IsThisCode()
    {
        var guide = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "docs", "conventions", "module-settings.md"));
        var start = guide.IndexOf("```csharp", StringComparison.Ordinal) + "```csharp".Length;
        var shown = guide[start..guide.IndexOf("```", start, StringComparison.Ordinal)];

        var source = File.ReadAllText(Path.Combine(
            TestAssets.RepoRoot, "src", "RadKit.Revit.SDK.Tests", "ModuleSettingsGuideTests.cs"));
        var from = source.IndexOf("public enum SyncUnits", StringComparison.Ordinal);
        var tested = source[from..source.IndexOf("// ---- end of the example", StringComparison.Ordinal)];

        Assert.True(Lines(shown).SequenceEqual(Lines(tested)),
            "docs/conventions/module-settings.md's example and the classes in ModuleSettingsGuideTests.cs differ: " +
            "change both together, so the guide shows code that compiles and runs.");
    }

    private static IEnumerable<string> Lines(string text)
        => text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
}
