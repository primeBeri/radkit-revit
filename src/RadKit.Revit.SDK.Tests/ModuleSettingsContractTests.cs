using System.Collections.Generic;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-086 AC#5: <c>GetSettings&lt;T&gt;</c>/<c>SaveSettings&lt;T&gt;</c> are default members, so an implementer
/// written before them still compiles and runs; and the SDK.Testing fake round-trips settings headless.
/// </summary>
public sealed class ModuleSettingsContractTests
{
    public sealed class SampleSettings
    {
        public string Name { get; set; } = "default";
        public int Count { get; set; }
        public List<string> Tags { get; set; } = new();
    }

    /// <summary>An implementer that knows nothing of settings: only the members that existed before them.</summary>
    private sealed class OlderProvider : IRadKitServiceProvider
    {
        public IRadKitLogger GetLogger() => NullLogger.Instance;
        public ModuleManifest GetManifest() => new();
        public string GetDataDirectory() => string.Empty;
        public IOutputChannel GetOutputChannel(string commandName) => NullOutputChannel.Instance;
        public T? GetService<T>() where T : class => null;
    }

    [Fact]
    public void AnImplementerWithoutSettings_GivesDefaults_AndASaveDoesNothing()
    {
        IRadKitServiceProvider services = new OlderProvider();

        services.SaveSettings(new SampleSettings { Name = "saved" });

        Assert.Equal("default", services.GetSettings<SampleSettings>().Name);
    }

    [Fact]
    public void TheNullProvider_GivesDefaults()
        => Assert.Equal("default", ((IRadKitServiceProvider)NullRadKitServiceProvider.Instance).GetSettings<SampleSettings>().Name);

    [Fact]
    public void TheFake_WithNothingSaved_GivesDefaults()
        => Assert.Equal("default", new FakeRadKitServiceProvider().GetSettings<SampleSettings>().Name);

    [Fact]
    public void TheFake_RoundTripsACopy_OfWhatWasSaved()
    {
        var services = new FakeRadKitServiceProvider();
        var saved = new SampleSettings { Name = "Rooms", Count = 3, Tags = { "a", "b" } };

        services.SaveSettings(saved);
        saved.Name = "changed after saving";
        var loaded = services.GetSettings<SampleSettings>();
        loaded.Tags.Add("changed after loading");

        Assert.Equal("Rooms", loaded.Name);
        Assert.Equal(3, loaded.Count);
        Assert.Equal(new[] { "a", "b" }, services.GetSettings<SampleSettings>().Tags);
    }

    [Fact]
    public void TheFake_CanBeSeeded_ForATestThatStartsFromSavedSettings()
    {
        var services = new FakeRadKitServiceProvider().WithSettings(new SampleSettings { Count = 7 });

        Assert.Equal(7, services.GetSettings<SampleSettings>().Count);
    }

    public sealed class OtherSettings
    {
        public string Name { get; set; } = "other default";
        public int Width { get; set; } = 800;
    }

    [Fact]
    public void TheFake_KeepsOneFileWorth_LikeRadKit_SoTwoClassesShareTheirCommonKeys_AndKeepTheirOwn()
    {
        // RAD·kit keeps one settings file per module: a second class reads the keys it shares with the first.
        var services = new FakeRadKitServiceProvider();

        services.SaveSettings(new SampleSettings { Name = "Rooms", Count = 3 });
        services.SaveSettings(new OtherSettings { Name = "Rooms", Width = 1024 });
        services.SaveSettings(new SampleSettings { Name = "Doors", Count = 3 });

        Assert.Equal("Doors", services.GetSettings<OtherSettings>().Name);
        Assert.Equal(1024, services.GetSettings<OtherSettings>().Width);
        Assert.Equal(3, services.GetSettings<SampleSettings>().Count);
    }
}
