using System;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Services;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-279: named settings files, <c>settings.{name}.huml</c> beside <c>settings.huml</c>, for a module whose settings
/// class changes shape in a way old and new versions cannot share. Default interface members, so an implementer written
/// before them still compiles; Core and the SDK.Testing fake accept and reject the same names.
/// </summary>
public sealed class NamedModuleSettingsTests : IDisposable
{
    public sealed class Layout
    {
        public string Units { get; set; } = "mm";
        public int Columns { get; set; } = 2;
    }

    public sealed class Theme
    {
        public string Accent { get; set; } = "blue";
    }

    private readonly string _root = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "named-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* best effort */ }
    }

    private IRadKitServiceProvider Core() => new RadKitServiceProvider(
        new ModuleManifest { Id = "rad.named", Name = "Named", Version = "1.0.0" }, new CoreConfig(), _root);

    private string DataDirectory => Path.Combine(_root, "rad.named");

    private sealed class OlderProvider : IRadKitServiceProvider
    {
        public IRadKitLogger GetLogger() => NullLogger.Instance;
        public ModuleManifest GetManifest() => new();
        public string GetDataDirectory() => string.Empty;
        public IOutputChannel GetOutputChannel(string commandName) => NullOutputChannel.Instance;
        public T? GetService<T>() where T : class => null;
    }

    [Fact]
    public void AnImplementerWithoutNamedSettings_GivesDefaults_AndANamedSaveDoesNothing()
    {
        IRadKitServiceProvider services = new OlderProvider();

        services.SaveSettings(new Layout { Units = "in" }, "v2");

        Assert.Equal("mm", services.GetSettings<Layout>("v2").Units);
        // The default bodies do not check the name (documented): changing that in 1.x would change behaviour.
        services.SaveSettings(new Layout(), "not/a.name");
        Assert.Equal("mm", services.GetSettings<Layout>("not/a.name").Units);
    }

    [Fact]
    public void Core_WritesANamedFile_BesideTheUnnamedOne_AndReadsItBack()
    {
        var services = Core();

        services.SaveSettings(new Layout { Units = "in", Columns = 3 }, "v2");

        Assert.True(File.Exists(Path.Combine(DataDirectory, "settings.v2.huml")));
        Assert.False(File.Exists(Path.Combine(DataDirectory, "settings.huml")));
        var loaded = services.GetSettings<Layout>("v2");
        Assert.Equal("in", loaded.Units);
        Assert.Equal(3, loaded.Columns);
        Assert.Equal("mm", services.GetSettings<Layout>().Units);
    }

    [Fact]
    public void Core_KeepsEachNameApart_AndTheUnnamedFileUntouched()
    {
        var services = Core();
        services.SaveSettings(new Layout { Units = "unnamed" });

        services.SaveSettings(new Layout { Units = "for 2025" }, "revit2025");
        services.SaveSettings(new Layout { Units = "for 2027" }, "revit2027");

        Assert.Equal("unnamed", services.GetSettings<Layout>().Units);
        Assert.Equal("for 2025", services.GetSettings<Layout>("revit2025").Units);
        Assert.Equal("for 2027", services.GetSettings<Layout>("revit2027").Units);
    }

    [Fact]
    public void Core_AnUnreadableNamedFile_GivesDefaults_AndIsCopiedUnderItsOwnName()
    {
        var services = Core();
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(Path.Combine(DataDirectory, "settings.v2.huml"), "units: \"in\n  : ::: not huml");

        Assert.Equal("mm", services.GetSettings<Layout>("v2").Units);

        Assert.Single(Directory.GetFiles(DataDirectory, "settings.v2.huml.unreadable-*"));
        Assert.Empty(Directory.GetFiles(DataDirectory, "settings.huml.unreadable-*"));
    }

    [Fact]
    public void TheFake_KeepsEachNameApart_AndTheUnnamedSetUntouched()
    {
        var services = new FakeRadKitServiceProvider()
            .WithSettings(new Layout { Units = "unnamed" })
            .WithSettings(new Layout { Units = "seeded v2" }, "v2");

        services.SaveSettings(new Layout { Units = "v3" }, "v3");

        Assert.Equal("unnamed", services.GetSettings<Layout>().Units);
        Assert.Equal("seeded v2", services.GetSettings<Layout>("v2").Units);
        Assert.Equal("v3", services.GetSettings<Layout>("v3").Units);
        Assert.Equal("mm", services.GetSettings<Layout>("never-saved").Units);
    }

    [Fact]
    public void NamesThatDifferOnlyInCase_AreOneFile_InCoreAndTheFake()
    {
        foreach (var services in new IRadKitServiceProvider[] { Core(), new FakeRadKitServiceProvider() })
        {
            services.SaveSettings(new Layout { Columns = 5 }, "V2");
            Assert.Equal(5, services.GetSettings<Layout>("v2").Columns);
        }
        Assert.Single(Directory.GetFiles(DataDirectory, "settings.*.huml"));
    }

    [Fact]
    public void ANamedFile_KeepsTheKeysOfItsOtherClasses_InCoreAndTheFake()
    {
        foreach (var services in new IRadKitServiceProvider[] { Core(), new FakeRadKitServiceProvider() })
        {
            services.SaveSettings(new Layout { Units = "in" }, "v2");
            services.SaveSettings(new Theme { Accent = "red" }, "v2");

            Assert.Equal("in", services.GetSettings<Layout>("v2").Units);
            Assert.Equal("red", services.GetSettings<Theme>("v2").Accent);
            Assert.Equal("blue", services.GetSettings<Theme>().Accent);
        }
    }

    [Fact]
    public void ANamedSave_SweepsItsOwnStaleTemporaryFiles_AndNoOtherFiles()
    {
        Directory.CreateDirectory(DataDirectory);
        var mine = Path.Combine(DataDirectory, "settings.v2.huml.0123.tmp");
        var unnamed = Path.Combine(DataDirectory, "settings.huml.0123.tmp");
        var otherName = Path.Combine(DataDirectory, "settings.v3.huml.0123.tmp");
        foreach (var stale in new[] { mine, unnamed, otherName })
        {
            File.WriteAllText(stale, "left by a crash");
            File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-2));
        }

        Core().SaveSettings(new Layout(), "v2");

        Assert.False(File.Exists(mine));
        Assert.True(File.Exists(unnamed));
        Assert.True(File.Exists(otherName));
    }

    public static TheoryData<string> BadNames() => new()
    {
        "", " ", "v.2", "..", ".", "a/b", @"a\b", "a b", "v2 ", "é", "settings.huml", new string('a', 65), "a:b", "a*",
    };

    [Theory]
    [MemberData(nameof(BadNames))]
    public void ABadName_IsRejected_ByCoreAndTheFake_AndCoreWritesNothing(string name)
    {
        foreach (var services in new IRadKitServiceProvider[] { Core(), new FakeRadKitServiceProvider() })
        {
            var onSave = Assert.Throws<ArgumentException>(() => services.SaveSettings(new Layout(), name));
            Assert.Equal("name", onSave.ParamName);
            Assert.Throws<ArgumentException>(() => services.GetSettings<Layout>(name));
        }
        Assert.Empty(Directory.Exists(DataDirectory) ? Directory.GetFileSystemEntries(DataDirectory) : []);
    }

    [Fact]
    public void ANullName_IsRejected_ByCoreAndTheFake()
    {
        foreach (var services in new IRadKitServiceProvider[] { Core(), new FakeRadKitServiceProvider() })
        {
            Assert.Throws<ArgumentNullException>(() => services.SaveSettings(new Layout(), null!));
            Assert.Throws<ArgumentNullException>(() => services.GetSettings<Layout>(null!));
        }
    }

    [Fact]
    public void ANullSettingsObject_IsRejected_ByCoreAndTheFake_AndNothingIsStored()
    {
        // TASK-379: the fake threw NullReferenceException where Core throws ArgumentNullException, so a module's test of
        // its own null guard passed against the fake and failed in Revit.
        foreach (var services in new IRadKitServiceProvider[] { Core(), new FakeRadKitServiceProvider() })
        {
            Assert.Equal("settings", Assert.Throws<ArgumentNullException>(() => services.SaveSettings<Layout>(null!)).ParamName);
            Assert.Equal("settings", Assert.Throws<ArgumentNullException>(() => services.SaveSettings<Layout>(null!, "v2")).ParamName);
            Assert.Equal("mm", services.GetSettings<Layout>().Units);
            Assert.Equal("mm", services.GetSettings<Layout>("v2").Units);
        }
        Assert.Empty(Directory.Exists(DataDirectory) ? Directory.GetFileSystemEntries(DataDirectory) : []);
    }

    [Theory]
    [InlineData("v2")]
    [InlineData("revit-2025")]
    [InlineData("Schema_3")]
    [InlineData("0")]
    public void AGoodName_IsAccepted_ByCoreAndTheFake(string name)
    {
        foreach (var services in new IRadKitServiceProvider[] { Core(), new FakeRadKitServiceProvider() })
        {
            services.SaveSettings(new Layout { Columns = 7 }, name);
            Assert.Equal(7, services.GetSettings<Layout>(name).Columns);
        }
    }

    [Fact]
    public void ANameOf64Characters_IsAccepted()
    {
        var name = new string('a', 64);

        Core().SaveSettings(new Layout(), name);

        Assert.True(File.Exists(Path.Combine(DataDirectory, $"settings.{name}.huml")));
    }

    [Fact]
    public void TheMessage_SaysWhatANameMayHold()
    {
        var ex = Assert.Throws<ArgumentException>(() => Core().SaveSettings(new Layout(), "a/b"));

        Assert.Contains("1 to 64", ex.Message);
        Assert.Contains("an ASCII letter, a digit", ex.Message);
        Assert.Equal(ex.Message,
            Assert.Throws<ArgumentException>(() => new FakeRadKitServiceProvider().SaveSettings(new Layout(), "a/b")).Message);
        Assert.False(Directory.Exists(DataDirectory) && Directory.EnumerateFileSystemEntries(DataDirectory).Any());
    }
}
