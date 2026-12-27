using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Huml.Net;
using RadKit.Revit.Core.Services;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-086 AC#1–3: Core keeps a module's settings in <c>settings.huml</c> in its data directory, with one call each
/// way, and a missing, corrupt or partly wrong file never fails the module.
/// </summary>
public sealed class ModuleSettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "RadKit.Tests", "settings-" + Guid.NewGuid().ToString("N"));
    private readonly FakeRadKitLogger _log = new();

    public ModuleSettingsStoreTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private ModuleSettingsStore Store() => new(_dir, _log);
    private string FilePath => Path.Combine(_dir, "settings.huml");

    public enum Units { Millimetres, Metres }

    public sealed class Point
    {
        public double X { get; set; }
        public double Y { get; set; }
    }

    public sealed class Everything
    {
        public string LastFolder { get; set; } = "C:\\Projects";
        public string? NoteOrNull { get; set; }
        public bool Enabled { get; set; }
        public int Count { get; set; }
        public long Big { get; set; }
        public double Ratio { get; set; }
        public decimal Money { get; set; }
        public Units Units { get; set; }
        public Guid Id { get; set; }
        public DateTimeOffset Stamp { get; set; }
        public TimeSpan Timeout { get; set; }
        public int? MaybeCount { get; set; }
        public List<string> Recent { get; set; } = new();
        public int[] Sizes { get; set; } = Array.Empty<int>();
        public Point Origin { get; set; } = new();
        public List<Point> Path { get; set; } = new();
        public Dictionary<string, int> Widths { get; set; } = new();
    }

    private void AssertNoWarnings()
        => Assert.DoesNotContain(_log.Entries, e => e.Level >= RadKitLogLevel.Warning);

    private void AssertWarnedWith(object arg)
        => Assert.Contains(_log.Entries, e => e.Level == RadKitLogLevel.Warning && Array.Exists(e.Args, a => Equals(a, arg)));

    [Fact]
    public void EveryKindOfProperty_RoundTrips()
    {
        var saved = new Everything
        {
            LastFolder = "D:\\Jobs\\2026 \"North\" Wing: phase #2",
            Enabled = true,
            Count = 42,
            Big = 9_000_000_000,
            Ratio = 0.125,
            Money = 12.34m,
            Units = Units.Metres,
            Id = Guid.Parse("7d4f6d2a-0c55-4c43-9f1c-2f6a0f0a9a11"),
            Stamp = new DateTimeOffset(2026, 12, 10, 7, 30, 15, TimeSpan.FromHours(1)),
            Timeout = TimeSpan.FromSeconds(90),
            MaybeCount = 5,
            Recent = { "a", "b" },
            Sizes = new[] { 1, 2, 3 },
            Origin = new Point { X = 1.5, Y = -2 },
            Path = { new Point { X = 1, Y = 2 }, new Point { X = 3, Y = 4 } },
            Widths = { ["door"] = 900, ["window"] = 1200 },
        };

        Store().Save(saved);
        var loaded = Store().Load<Everything>();

        Assert.Equal(saved.LastFolder, loaded.LastFolder);
        Assert.Null(loaded.NoteOrNull);
        Assert.True(loaded.Enabled);
        Assert.Equal(42, loaded.Count);
        Assert.Equal(9_000_000_000, loaded.Big);
        Assert.Equal(0.125, loaded.Ratio);
        Assert.Equal(12.34m, loaded.Money);
        Assert.Equal(Units.Metres, loaded.Units);
        Assert.Equal(saved.Id, loaded.Id);
        Assert.Equal(saved.Stamp, loaded.Stamp);
        Assert.Equal(saved.Stamp.Offset, loaded.Stamp.Offset);
        Assert.Equal(TimeSpan.FromSeconds(90), loaded.Timeout);
        Assert.Equal(5, loaded.MaybeCount);
        Assert.Equal(new[] { "a", "b" }, loaded.Recent);
        Assert.Equal(new[] { 1, 2, 3 }, loaded.Sizes);
        Assert.Equal(1.5, loaded.Origin.X);
        Assert.Equal(-2, loaded.Origin.Y);
        Assert.Equal(3, loaded.Path[1].X);
        Assert.Equal(1200, loaded.Widths["window"]);
        AssertNoWarnings();
    }

    [Fact]
    public void TheFile_UsesKebabCaseKeys()
    {
        Store().Save(new Everything { LastFolder = "X", MaybeCount = 5 });

        var text = File.ReadAllText(FilePath);
        Assert.Contains("last-folder:", text);
        Assert.Contains("maybe-count:", text);
        Assert.DoesNotContain("LastFolder", text);
    }

    public sealed class WithANullableDefault
    {
        public string? LastProject { get; set; } = "North";
        public int? Limit { get; set; } = 10;
    }

    [Fact]
    public void ANullValue_IsSaved_SoItComesBackNull_NotAsTheDefault()
    {
        Store().Save(new WithANullableDefault { LastProject = null, Limit = null });

        var loaded = Store().Load<WithANullableDefault>();

        Assert.Null(loaded.LastProject);
        Assert.Null(loaded.Limit);
    }

    [Fact]
    public void NoSavedFile_GivesTheDefaults_WithoutAWarning()
    {
        var loaded = Store().Load<Everything>();

        Assert.Equal("C:\\Projects", loaded.LastFolder);
        AssertNoWarnings();
    }

    [Fact]
    public void AFileThatCannotBeParsed_GivesTheDefaults_AWarning_AndIsLeftAlone()
    {
        const string broken = "last-folder: \"unterminated\n  ::: not huml";
        File.WriteAllText(FilePath, broken);

        var loaded = Store().Load<Everything>();

        Assert.Equal("C:\\Projects", loaded.LastFolder);
        Assert.Contains(_log.Entries, e => e.Level == RadKitLogLevel.Warning && e.Exception is not null);
        Assert.Equal(broken, File.ReadAllText(FilePath));
    }

    [Fact]
    public void AValueOfTheWrongType_KeepsThatDefault_WithAWarningNamingTheKey_AndTheRestLoads()
    {
        File.WriteAllText(FilePath, """
            count: "many"
            last-folder: "D:\\Jobs"
            units: "Furlongs"

            """);

        var loaded = Store().Load<Everything>();

        Assert.Equal(0, loaded.Count);
        Assert.Equal(Units.Millimetres, loaded.Units);
        Assert.Equal("D:\\Jobs", loaded.LastFolder);
        AssertWarnedWith("count");
        AssertWarnedWith("units");
    }

    [Fact]
    public void KeysTheClassDoesNotHave_AreIgnored_AndKeysMatchWhateverTheirCase()
    {
        File.WriteAllText(FilePath, """
            retired-setting: true
            LastFolder: "E:\\Old"
            COUNT: 3

            """);

        var loaded = Store().Load<Everything>();

        Assert.Equal("E:\\Old", loaded.LastFolder);
        Assert.Equal(3, loaded.Count);
        AssertNoWarnings();
    }

    [Fact]
    public void ASave_ReplacesTheFile_AndLeavesNoTemporaryFileBehind()
    {
        Store().Save(new Everything { Count = 1 });
        Store().Save(new Everything { Count = 2 });

        Assert.Equal(2, Store().Load<Everything>().Count);
        Assert.Equal(new[] { FilePath }, Directory.GetFiles(_dir));
    }

    public sealed class Unsupported
    {
        public string Name { get; set; } = "x";
        public object? Anything { get; set; } = new();
    }

    [Fact]
    public void AnUnsupportedPropertyType_IsRejectedOnSave_NamingTheProperty_AndNothingIsWritten()
    {
        var error = Assert.Throws<NotSupportedException>(() => Store().Save(new Unsupported()));

        Assert.Contains("Anything", error.Message);
        Assert.False(File.Exists(FilePath));
    }

    public sealed class Picky
    {
        private int _count;
        public string Name { get; set; } = "default";
        public int Count
        {
            get => _count;
            set => _count = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value), "no negatives");
        }
        public Fussy Child { get; set; } = new(ok: true);
    }

    public sealed class Fussy
    {
        public Fussy() => throw new InvalidOperationException("this constructor refuses");
        public Fussy(bool ok) { }
        public int Size { get; set; }
    }

    [Fact]
    public void ASetterOrNestedConstructorThatThrows_KeepsThatDefault_WithAWarning_AndLoadDoesNotThrow()
    {
        File.WriteAllText(FilePath, """
            name: "kept"
            count: -1
            child::
              size: 3

            """);

        var loaded = Store().Load<Picky>();

        Assert.Equal("kept", loaded.Name);
        Assert.Equal(0, loaded.Count);
        AssertWarnedWith("count");
        AssertWarnedWith("child");
    }

    public sealed class Huge
    {
        public ulong Most { get; set; }
    }

    [Fact]
    public void AHandWrittenIntegerAboveLongMaxValue_LoadsIntoAULong()
    {
        // Huml.Net 0.2.0-rc.2 reads it as a ulong (huml-dotnet #55); rc.1 rejected the whole file.
        File.WriteAllText(FilePath, """
            most: 18446744073709551615

            """);

        Assert.Equal(ulong.MaxValue, Store().Load<Huge>().Most);
        AssertNoWarnings();
    }

    [Fact]
    public void AnIntegerTooLargeForItsProperty_KeepsThatDefault_WithAWarning_AndTheRestLoads()
    {
        File.WriteAllText(FilePath, """
            big: 18446744073709551615
            count: 7

            """);

        var loaded = Store().Load<Everything>();

        Assert.Equal(0L, loaded.Big);
        Assert.Equal(7, loaded.Count);
        AssertWarnedWith("big");
    }

    /// <summary>
    /// TASK-384 (owner, 2026-12-17): an integer setting takes an integer literal only, as Huml.Net 0.2.0 and
    /// System.Text.Json do, so a hand-written 3.0 or 1e3 is not rounded into it. SaveSettings never writes one.
    /// </summary>
    [Theory]
    [InlineData("count", "3.0")]
    [InlineData("count", "1e3")]
    [InlineData("count", "3.5")]
    [InlineData("maybe-count", "3.0")]
    [InlineData("big", "-0.0")]
    public void AFloatLiteralForAnIntegerSetting_KeepsThatDefault_WithAWarning_AndTheRestLoads(string key, string literal)
    {
        File.WriteAllText(FilePath, $"""
            {key}: {literal}
            ratio: 2.5

            """);

        var loaded = Store().Load<Everything>();

        Assert.Equal(0, loaded.Count);
        Assert.Null(loaded.MaybeCount);
        Assert.Equal(0L, loaded.Big);
        Assert.Equal(2.5, loaded.Ratio);
        AssertWarnedWith(key);
    }

    [Fact]
    public void AWholeFloatLiteral_StillLoadsIntoAFloatingPointOrDecimalSetting()
    {
        File.WriteAllText(FilePath, """
            ratio: 3.0
            money: 1e3

            """);

        var loaded = Store().Load<Everything>();

        Assert.Equal(3.0, loaded.Ratio);
        Assert.Equal(1000m, loaded.Money);
        AssertNoWarnings();
    }

    [Fact]
    public void HandWrittenNanAndInf_Load_AndInfForAnInteger_KeepsThatDefault_WithAWarning()
    {
        // Huml.Net 0.2.0-rc.2 reads them into an untyped tree as doubles (huml-dotnet #54); rc.1 rejected the file.
        File.WriteAllText(FilePath, """
            ratio: nan
            count: inf
            big: 5

            """);

        var loaded = Store().Load<Everything>();

        Assert.True(double.IsNaN(loaded.Ratio));
        Assert.Equal(0, loaded.Count);
        Assert.Equal(5L, loaded.Big);
        AssertWarnedWith("count");
    }

    [Fact]
    public void AHeaderOnlyFile_AsHumlNetRc1WroteForAnEmptyClass_StillLoadsWithoutAWarning()
    {
        File.WriteAllText(FilePath, "%HUML v0.2.0\n");

        Assert.Equal(0, Store().Load<Everything>().Count);
        AssertNoWarnings();
    }

    [Fact]
    public void AULongAboveLongMaxValue_RoundTrips()
    {
        Store().Save(new Huge { Most = ulong.MaxValue });

        Assert.Equal(ulong.MaxValue, Store().Load<Huge>().Most);
    }

    public sealed class TreeNode
    {
        public string Label { get; set; } = "";
        public TreeNode? Left { get; set; }
        public TreeNode? Right { get; set; }
        public List<TreeNode> Children { get; set; } = new();
    }

    [Fact]
    public void AClassThatRefersToItselfSeveralTimes_SavesAtOnce_AndRoundTrips()
    {
        // Each type is checked once: walking every path through Left/Right/Children would take 3^32 steps.
        var saved = new TreeNode { Label = "root", Left = new TreeNode { Label = "l" }, Children = { new TreeNode { Label = "c" } } };
        var clock = System.Diagnostics.Stopwatch.StartNew();

        Store().Save(saved);

        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"Save took {clock.Elapsed}");
        var loaded = Store().Load<TreeNode>();
        Assert.Equal("l", loaded.Left!.Label);
        Assert.Null(loaded.Right);
        Assert.Equal("c", Assert.Single(loaded.Children).Label);
    }

    [Fact]
    public void AnObjectThatContainsItself_IsRejectedOnSave()
    {
        var loop = new TreeNode();
        loop.Left = loop;

        Assert.Throws<NotSupportedException>(() => Store().Save(loop));
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public async Task ASave_ReplacesTheFile_WhileAnotherSessionIsReadingIt()
    {
        // Another Revit reading the shared file at that moment: Windows refuses to move a file over an open one, so
        // the save waits for the read (milliseconds in practice) rather than failing.
        var cancel = TestContext.Current.CancellationToken;
        Store().Save(new Everything { Count = 1 });
        var reader = ModuleSettingsStore.OpenForReading(FilePath);
        var save = Task.Run(() => Store().Save(new Everything { Count = 2 }), cancel);
        await Task.Delay(150, cancel);
        await reader.DisposeAsync();

        await save.WaitAsync(TimeSpan.FromSeconds(10), cancel);
        Assert.Equal(2, Store().Load<Everything>().Count);
    }

    [Fact]
    public void ASave_SweepsTemporaryFilesAnInterruptedSaveLeftBehind()
    {
        var stale = FilePath + ".0123456789abcdef0123456789abcdef.tmp";
        File.WriteAllText(stale, "half");
        File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-2));

        Store().Save(new Everything());

        Assert.False(File.Exists(stale));
    }

    public sealed class Clashing
    {
        public string Url { get; set; } = "a";
        public string URL { get; set; } = "b";
    }

    [Fact]
    public void TwoPropertiesWithTheSameKey_AreRejectedOnSave_NamingBoth()
    {
        var error = Assert.Throws<NotSupportedException>(() => Store().Save(new Clashing()));

        Assert.Contains("Url", error.Message);
        Assert.Contains("URL", error.Message);
    }

    [Flags]
    public enum Sides { None = 0, Left = 1, Right = 2 }

    public sealed class Collections
    {
        public Units? MaybeUnits { get; set; }
        public Units? NoUnits { get; set; }
        public Sides Sides { get; set; }
        public Units Undefined { get; set; }
        public Point[] Corners { get; set; } = Array.Empty<Point>();
        public Dictionary<string, List<int>> Groups { get; set; } = new();
        public IReadOnlyList<string> ReadOnly { get; set; } = new List<string>();
        public ICollection<string> Collection { get; set; } = new List<string>();
        public IEnumerable<int> Sequence { get; set; } = new List<int>();
        public IReadOnlyDictionary<string, string> Lookup { get; set; } = new Dictionary<string, string>();
        public uint Unsigned { get; set; }
        public ulong UnsignedBig { get; set; }
        public float Single { get; set; }
        public List<string> Empty { get; set; } = new() { "replaced by the saved empty list" };
        public Dictionary<string, int> EmptyMap { get; set; } = new() { ["replaced"] = 1 };
    }

    [Fact]
    public void CollectionsNullablesAndOtherNumberTypes_RoundTrip_EmptyOnesIncluded()
    {
        var saved = new Collections
        {
            MaybeUnits = Units.Metres,
            Sides = Sides.Left | Sides.Right,
            Undefined = (Units)7,
            Corners = new[] { new Point { X = 1 }, new Point { Y = 2 } },
            Groups = { ["walls"] = new List<int> { 1, 2 }, ["none"] = new List<int>() },
            ReadOnly = new List<string> { "r" },
            Collection = new List<string> { "c" },
            Sequence = new List<int> { 5, 6 },
            Lookup = new Dictionary<string, string> { ["k"] = "v" },
            Unsigned = uint.MaxValue,
            UnsignedBig = 12,
            Single = 0.1f,
            Empty = new List<string>(),
            EmptyMap = new Dictionary<string, int>(),
        };

        Store().Save(saved);
        var loaded = Store().Load<Collections>();

        Assert.Equal(Units.Metres, loaded.MaybeUnits);
        Assert.Null(loaded.NoUnits);
        Assert.Equal(Sides.Left | Sides.Right, loaded.Sides);
        Assert.Equal((Units)7, loaded.Undefined);
        Assert.Equal(2, loaded.Corners[1].Y);
        Assert.Equal(new[] { 1, 2 }, loaded.Groups["walls"]);
        Assert.Empty(loaded.Groups["none"]);
        Assert.Equal(new[] { "r" }, loaded.ReadOnly);
        Assert.Equal(new[] { "c" }, loaded.Collection);
        Assert.Equal(new[] { 5, 6 }, loaded.Sequence);
        Assert.Equal("v", loaded.Lookup["k"]);
        Assert.Equal(uint.MaxValue, loaded.Unsigned);
        Assert.Equal(12UL, loaded.UnsignedBig);
        Assert.Equal(0.1f, loaded.Single);
        Assert.Empty(loaded.Empty);
        Assert.Empty(loaded.EmptyMap);
        AssertNoWarnings();
        Assert.Contains("single: 0.1", File.ReadAllText(FilePath));
    }

    [Theory]
    [InlineData("42")]
    [InlineData("- 1\n- 2\n")]
    public void AFileWhoseRootIsNotAMapping_GivesTheDefaults_WithAWarning(string content)
    {
        File.WriteAllText(FilePath, content);

        var loaded = Store().Load<Everything>();

        Assert.Equal("C:\\Projects", loaded.LastFolder);
        Assert.Contains(_log.Entries, e => e.Level == RadKitLogLevel.Warning);
    }

    public sealed class Extremes
    {
        public double NotANumber { get; set; }
        public double Up { get; set; }
        public float Down { get; set; }
        public decimal Largest { get; set; }
        public decimal Precise { get; set; }
        public double Ordinary { get; set; }
    }

    [Fact]
    public void NonFiniteAndLargeOrPreciseNumbers_RoundTrip_AndTheFileStillLoads()
    {
        // Huml.Net 0.2.0-rc.1 could not read nan or inf into an untyped value, nor an integer beyond long: one such value
        // made the whole file unreadable, and the next save then replaced every setting with its default (#54, #55).
        Store().Save(new Extremes
        {
            NotANumber = double.NaN,
            Up = double.PositiveInfinity,
            Down = float.NegativeInfinity,
            Largest = decimal.MaxValue,
            Precise = 1.234567890123456789012345678m,
            Ordinary = 2.5,
        });

        var loaded = Store().Load<Extremes>();

        Assert.True(double.IsNaN(loaded.NotANumber));
        Assert.Equal(double.PositiveInfinity, loaded.Up);
        Assert.Equal(float.NegativeInfinity, loaded.Down);
        Assert.Equal(decimal.MaxValue, loaded.Largest);
        Assert.Equal(1.234567890123456789012345678m, loaded.Precise);
        Assert.Equal(2.5, loaded.Ordinary);
        AssertNoWarnings();
    }

    [Fact]
    public void AnUnreadableFile_IsCopiedAside_BeforeASaveCanReplaceIt_AndTheWarningNamesTheCopy()
    {
        const string broken = "last-folder: \"unterminated\n  ::: not huml";
        File.WriteAllText(FilePath, broken);

        Store().Load<Everything>();
        Store().Save(new Everything());

        var aside = Assert.Single(Directory.GetFiles(_dir, "settings.huml.unreadable-*"));
        Assert.Equal(broken, File.ReadAllText(aside));
        AssertWarnedWith(aside);
    }

    [Fact]
    public void AnEmptyFile_GivesTheDefaults_WithAWarning()
    {
        File.WriteAllText(FilePath, "  \n");

        Assert.Equal("C:\\Projects", Store().Load<Everything>().LastFolder);
        Assert.Contains(_log.Entries, e => e.Level == RadKitLogLevel.Warning);
    }

    public sealed class Window
    {
        public int Width { get; set; } = 800;
    }

    [Fact]
    public void ASave_KeepsTheKeysItsClassDoesNotHave_SoTwoClassesAndOlderVersionsShareTheFile()
    {
        // One file per module: a second settings class, or the module's newer version in another Revit year, wrote
        // keys this class does not know. Replacing the file would delete them.
        File.WriteAllText(FilePath, "added-in-a-later-version: true\ncount: 1\n");
        Store().Save(new Window { Width = 1024 });

        Store().Save(new Everything { Count = 2 });

        var text = File.ReadAllText(FilePath);
        Assert.Contains("added-in-a-later-version: true", text);
        Assert.Equal(1024, Store().Load<Window>().Width);
        Assert.Equal(2, Store().Load<Everything>().Count);
    }

    [Fact]
    public void ASave_KeepsOtherKeysOfEveryShape_ThroughRepeatedSaves()
    {
        // Kept values are what Huml.Net read: maps, lists of maps, escaped strings, doubles. They are written back.
        File.WriteAllText(FilePath, """
            later::
              format: "pdf"
              scale: 0.25
            history::
              - ::
                name: "a \"quoted\" one\nwith a line"
              - ::
                name: ""
            note: null
            """);

        Store().Save(new Window { Width = 1 });
        Store().Save(new Window { Width = 2 });

        var after = HumlSerializer.Deserialize<Dictionary<string, object?>>(File.ReadAllText(FilePath))!;
        var later = Assert.IsType<Dictionary<string, object?>>(after["later"]);
        Assert.Equal("pdf", later["format"]);
        Assert.Equal(0.25, later["scale"]);
        var history = Assert.IsType<List<object?>>(after["history"]);
        Assert.Equal("a \"quoted\" one\nwith a line", Assert.IsType<Dictionary<string, object?>>(history[0])["name"]);
        Assert.Equal("", Assert.IsType<Dictionary<string, object?>>(history[1])["name"]);
        Assert.True(after.ContainsKey("note"));
        Assert.Equal(2, Store().Load<Window>().Width);
    }

    [Fact]
    public async Task ASave_WaitsToReadTheKeysItKeeps_RatherThanDroppingThem()
    {
        // Another session's save holding the file at that moment: giving up on the read would delete the keys the
        // merge exists to keep.
        var cancel = TestContext.Current.CancellationToken;
        File.WriteAllText(FilePath, "added-in-a-later-version: true\n");
        await using var holder = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var save = Task.Run(() => Store().Save(new Window { Width = 2 }), cancel);
        await Task.Delay(150, cancel);
        await holder.DisposeAsync();

        await save.WaitAsync(TimeSpan.FromSeconds(10), cancel);
        Assert.Contains("added-in-a-later-version: true", File.ReadAllText(FilePath));
    }

    [Fact]
    public async Task ALoad_WaitsForAFileAnotherProgramHolds_RatherThanGivingTheDefaults()
    {
        // TASK-401: a virus scan or a sync client can hold the file for a moment. Defaults given then would replace the
        // user's values at the module's next save.
        var cancel = TestContext.Current.CancellationToken;
        Store().Save(new Window { Width = 2 });
        await using var holder = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var starting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var load = Task.Run(() =>
        {
            starting.SetResult();
            return Store().Load<Window>();
        }, cancel);
        await starting.Task.WaitAsync(TimeSpan.FromSeconds(10), cancel);
        await Task.Delay(150, cancel);
        await holder.DisposeAsync();

        Assert.Equal(2, (await load.WaitAsync(TimeSpan.FromSeconds(10), cancel)).Width);
        AssertNoWarnings();
    }

    [Fact]
    public void ALoad_OfAFileHeldThroughout_GivesTheDefaults_WithAWarning()
    {
        Store().Save(new Window { Width = 2 });
        using var holder = new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Equal(800, Store().Load<Window>().Width);
        AssertWarnedWith(FilePath);
    }

    public sealed class NothingToSave
    {
        public List<string> Recent { get; } = new();
    }

    [Fact]
    public void AClassWithNothingToSave_WritesAFileThatLoadsQuietly()
    {
        Store().Save(new NothingToSave());

        // huml-dotnet #53: Huml.Net 0.2.0-rc.1 wrote a header-only document its own parser rejects; rc.2 writes {}.
        Assert.Contains("{}", File.ReadAllText(FilePath));
        Store().Load<NothingToSave>();
        Store().Load<Everything>();

        AssertNoWarnings();
        Assert.Empty(Directory.GetFiles(_dir, "settings.huml.unreadable-*"));
    }

    public sealed class ThrowingGetter
    {
        public int Value => throw new InvalidOperationException("the getter refuses");
        public int Settable { get => throw new InvalidOperationException("the getter refuses"); set { } }
    }

    [Fact]
    public void AGetterThatThrows_SurfacesItsOwnException_NotAReflectionWrapper()
        => Assert.Throws<InvalidOperationException>(() => Store().Save(new ThrowingGetter()));
}
