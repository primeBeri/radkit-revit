using System.IO;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Versioning;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-079 (MV-05) + TASK-062 (MV-06): the Revit-free load-time compatibility gate.
/// ModuleCompatibilityGate is internal to Core, reached via InternalsVisibleTo; it takes the
/// running year / core version as plain parameters, so the whole matrix runs headless.
/// </summary>
public class ModuleCompatibilityGateTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), "RadKitTests", "sdk-gate-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { /* best effort */ }
    }

    private static readonly SemVersion Core090 = SemVersion.Parse("0.9.0");

    private static ModuleManifest Manifest(
        int minRevit = 0, int? maxRevit = null, string minCore = "")
        => new()
        {
            Guid = System.Guid.NewGuid(),
            Id = "rad.test.gate",
            Assembly = "fake.dll",
            EntryType = "Test.Entry",
            MinRevitVersion = minRevit,
            MaxRevitVersion = maxRevit,
            MinCoreVersion = minCore,
        };

    // ---- Revit-year gates (TASK-079) ----

    [Fact]
    public void Check_YearBelowMin_FailsNamingBothSides()
    {
        var errors = ModuleCompatibilityGate.Check(Manifest(minRevit: 2027), 2026, Core090);

        var error = Assert.Single(errors);
        Assert.Contains("2027", error);
        Assert.Contains("2026", error);
        Assert.Contains("min-revit-version", error);
    }

    [Fact]
    public void Check_YearAboveMax_FailsNamingBothSides()
    {
        var errors = ModuleCompatibilityGate.Check(Manifest(maxRevit: 2025), 2026, Core090);

        var error = Assert.Single(errors);
        Assert.Contains("2025", error);
        Assert.Contains("2026", error);
        Assert.Contains("max-revit-version", error);
    }

    [Theory]
    [InlineData(2025, null)]     // min only, satisfied
    [InlineData(2026, 2026)]     // exact single-year range
    [InlineData(2025, 2027)]     // inside a range
    [InlineData(0, null)]        // nothing declared (min defaults to 0 = no lower bound)
    [InlineData(0, 2026)]        // max only, satisfied
    public void Check_YearInRangeOrUnset_Passes(int minRevit, int? maxRevit)
    {
        Assert.Empty(ModuleCompatibilityGate.Check(Manifest(minRevit, maxRevit), 2026, Core090));
    }

    [Fact]
    public void Check_ImpossibleRange_ReportsBothViolations()
    {
        // min 2027 + max 2025 with running 2026: both bounds are violated — both messages
        // surface, making the contradictory declaration obvious to the author.
        var errors = ModuleCompatibilityGate.Check(Manifest(minRevit: 2027, maxRevit: 2025), 2026, Core090);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Check_UnknownYear_SkipsRevitGates()
    {
        // Null year = host version unknown (headless, or unparseable VersionNumber): the gate
        // must not fail modules on missing information.
        Assert.Empty(ModuleCompatibilityGate.Check(Manifest(minRevit: 2099, maxRevit: 2000), null, Core090));
    }

    // ---- min-core-version gate (TASK-062) ----

    [Fact]
    public void Check_MinCoreAboveInstalled_FailsNamingBothVersions()
    {
        var errors = ModuleCompatibilityGate.Check(Manifest(minCore: "1.0.0"), 2026, Core090);

        var error = Assert.Single(errors);
        Assert.Contains("1.0.0", error);
        Assert.Contains("0.9.0", error);
        Assert.Contains("min-core-version", error);
    }

    [Theory]
    [InlineData("0.9.0")]   // exactly the installed version
    [InlineData("0.8.5")]   // older than installed
    [InlineData("0.9")]     // lenient short form
    [InlineData("")]        // omitted — no gate
    [InlineData("   ")]     // blank — treated as omitted
    public void Check_MinCoreSatisfiedOrOmitted_Passes(string minCore)
    {
        Assert.Empty(ModuleCompatibilityGate.Check(Manifest(minCore: minCore), 2026, Core090));
    }

    [Fact]
    public void Check_MinCorePrerelease_InstalledReleaseSatisfiesIt()
    {
        // 0.9.0-beta.1 < 0.9.0 — a release Core satisfies a prerelease minimum of the same core.
        Assert.Empty(ModuleCompatibilityGate.Check(Manifest(minCore: "0.9.0-beta.1"), 2026, Core090));
    }

    [Theory]
    [InlineData("1.0.0a")]     // BetaModule's historical malformed value
    [InlineData("not-a-version")]
    [InlineData("1.2.3.4")]
    public void Check_MalformedMinCore_FailsNamingTheValue(string minCore)
    {
        // A compatibility gate that cannot be read must not be silently ignored (hard-fail
        // contract from the TASK-061 audit).
        var errors = ModuleCompatibilityGate.Check(Manifest(minCore: minCore), 2026, Core090);

        var error = Assert.Single(errors);
        Assert.Contains(minCore, error);
        Assert.Contains("min-core-version", error);
    }

    [Fact]
    public void Check_RevitAndCoreViolations_AllReported()
    {
        // Every violated gate reports — the author sees the full problem list at once, matching
        // ModuleManifest.Validate()'s never-first-error-fatal convention.
        var errors = ModuleCompatibilityGate.Check(
            Manifest(minRevit: 2027, minCore: "1.0.0"), 2026, Core090);
        Assert.Equal(2, errors.Count);
    }

    // ---- RevitAPI reference major (TASK-127) ----
    // The staged HappyFixtureModule.dll is built with the test configuration's RevitYear, so its
    // RevitAPI major is read rather than assumed — the same assertions hold for R25 and R26 runs.

    private static string FixtureDll => Path.Combine(
        AppContext.BaseDirectory, "Fixtures", "HappyFixtureModule", "HappyFixtureModule.dll");

    private static int FixtureBuiltForYear()
    {
        using var stream = File.OpenRead(FixtureDll);
        using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
        var md = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
        foreach (var handle in md.AssemblyReferences)
        {
            var reference = md.GetAssemblyReference(handle);
            if (md.GetString(reference.Name) == "RevitAPI")
                return 2000 + reference.Version.Major;
        }
        throw new InvalidOperationException("fixture has no RevitAPI reference");
    }

    [Fact]
    public void CheckRevitApiReference_MatchingYear_Passes()
        => Assert.Null(ModuleCompatibilityGate.CheckRevitApiReference(FixtureDll, FixtureBuiltForYear()));

    [Theory]
    [InlineData(-1)]
    [InlineData(+1)]
    public void CheckRevitApiReference_OtherYear_FailsNamingBothSides(int offset)
    {
        var builtFor = FixtureBuiltForYear();
        var running = builtFor + offset;

        var error = ModuleCompatibilityGate.CheckRevitApiReference(FixtureDll, running);

        Assert.NotNull(error);
        Assert.Contains("HappyFixtureModule.dll", error);
        Assert.Contains($"Revit {builtFor}", error);          // what the module was built for
        Assert.Contains($"running Revit is {running}", error); // what is running
    }

    [Fact]
    public void CheckRevitApiReference_UnknownYear_IsSkipped()
        => Assert.Null(ModuleCompatibilityGate.CheckRevitApiReference(FixtureDll, null));

    [Fact]
    public void CheckRevitApiReference_RevitFreeAssembly_Passes()
    {
        // A module with no RevitAPI reference is year-agnostic — nothing to compare.
        var revitFree = typeof(Huml.Net.HumlSerializer).Assembly.Location;
        Assert.Null(ModuleCompatibilityGate.CheckRevitApiReference(revitFree, 2025));
    }

    [Fact]
    public void CheckRevitApiReference_MissingOrUnreadableFile_IsSkipped()
    {
        // Activation reports missing/invalid assemblies with its own message; the gate must not
        // pre-empt that with a misleading year error.
        Assert.Null(ModuleCompatibilityGate.CheckRevitApiReference(
            Path.Combine(AppContext.BaseDirectory, "does-not-exist.dll"), 2026));

        var notAnAssembly = Path.Combine(AppContext.BaseDirectory, "TestData", "valid-module.huml");
        Assert.Null(ModuleCompatibilityGate.CheckRevitApiReference(notAnAssembly, 2026));
    }

    // ---- RadKit.Revit.SDK reference gate (TASK-125) ----

    private static readonly System.Version CoreSdk = new(0, 9, 0, 0);

    private string ModuleBuiltAgainstSdk(System.Version? sdk)
    {
        var path = Path.Combine(_tempRoot, Guid.NewGuid().ToString("N"), "Acme.Survey.dll");
        if (sdk is null)
            FakeCoreAssembly.Write(path, null, assemblyName: "Acme.Survey");
        else
            FakeCoreAssembly.Write(path, null, assemblyName: "Acme.Survey", references: ("RadKit.Revit.SDK", sdk));
        return path;
    }

    [Theory]
    [InlineData(0, 10)] // a newer minor
    [InlineData(1, 0)]  // a newer major
    public void CheckSdkReference_NewerThanCores_FailsNamingBothVersions(int major, int minor)
    {
        var error = ModuleCompatibilityGate.CheckSdkReference(ModuleBuiltAgainstSdk(new(major, minor, 0, 0)), CoreSdk);

        Assert.NotNull(error);
        Assert.Contains("Acme.Survey.dll", error);
        Assert.Contains($"RadKit.Revit.SDK {major}.{minor}", error); // what the module was built against
        Assert.Contains("SDK 0.9", error);                           // what this RAD·kit has
    }

    [Theory]
    [InlineData(0, 9)] // the same
    [InlineData(0, 8)] // older: the binder takes Core's copy
    public void CheckSdkReference_SameOrOlder_Passes(int major, int minor)
        => Assert.Null(ModuleCompatibilityGate.CheckSdkReference(ModuleBuiltAgainstSdk(new(major, minor, 0, 0)), CoreSdk));

    [Fact]
    public void CheckSdkReference_AnOlderMajor_Passes()
    {
        // TASK-131 AC#5 (Must-v1): a module built on SDK 0.9.1 loads on RAD·kit 1.0. Older-major compatibility is the
        // API freeze's job (V1-27, compatibility.md), not this gate's, which refuses only what the binder will refuse.
        Assert.Null(ModuleCompatibilityGate.CheckSdkReference(ModuleBuiltAgainstSdk(new(0, 9, 0, 0)), new System.Version(1, 0, 0, 0)));
    }

    [Fact]
    public void CheckSdkReference_NoSdkReference_Passes()
        => Assert.Null(ModuleCompatibilityGate.CheckSdkReference(ModuleBuiltAgainstSdk(null), CoreSdk));

    [Fact]
    public void CheckSdkReference_MissingOrUnreadableFile_IsSkipped()
    {
        Assert.Null(ModuleCompatibilityGate.CheckSdkReference(Path.Combine(AppContext.BaseDirectory, "does-not-exist.dll"), CoreSdk));
        Assert.Null(ModuleCompatibilityGate.CheckSdkReference(
            Path.Combine(AppContext.BaseDirectory, "TestData", "valid-module.huml"), CoreSdk));
    }

    // ---- the activation backstop (TASK-125 AC#4) ----

    private const string NewerSdkName = "RadKit.Revit.SDK, Version=0.10.0.0, Culture=neutral, PublicKeyToken=null";

    public static TheoryData<Exception> SdkBindFailures => new()
    {
        new FileLoadException("Could not load file or assembly.", NewerSdkName),
        new FileNotFoundException("Could not load file or assembly.", NewerSdkName),
        new System.Reflection.TargetInvocationException(new FileLoadException("Could not load.", NewerSdkName)),
        new TypeInitializationException("Acme.Survey.Entry", new FileLoadException("Could not load.", NewerSdkName)),
    };

    [Theory]
    [MemberData(nameof(SdkBindFailures))]
    public void DescribeSdkBindFailure_NamesTheSdkAndBothVersions(Exception failure)
    {
        var message = ModuleCompatibilityGate.DescribeSdkBindFailure(failure, CoreSdk);

        Assert.NotNull(message);
        Assert.Contains("RadKit.Revit.SDK 0.10", message); // what the module needs
        Assert.Contains("SDK 0.9", message);              // what this RAD·kit has
    }

    [Fact]
    public void DescribeSdkBindFailure_WithoutAVersion_StillNamesTheSdkAndCoresVersion()
    {
        var message = ModuleCompatibilityGate.DescribeSdkBindFailure(
            new FileLoadException("Could not load.", "RadKit.Revit.SDK"), CoreSdk);

        Assert.NotNull(message);
        Assert.Contains("RadKit.Revit.SDK", message);
        Assert.Contains("SDK 0.9", message);
    }

    [Fact]
    public void DescribeSdkBindFailure_TheSameOrAnOlderSdk_SaysItCouldNotBeLoaded_WithoutTheUpdateAdvice()
    {
        // A missing SDK file, or a context without the SDK, is not a version mismatch: advising a build for the same
        // version would mislead.
        var message = ModuleCompatibilityGate.DescribeSdkBindFailure(
            new FileNotFoundException("Could not load file or assembly.", "RadKit.Revit.SDK, Version=0.9.0.0"), CoreSdk);

        Assert.NotNull(message);
        Assert.Contains("RadKit.Revit.SDK 0.9 could not be loaded", message);
        Assert.DoesNotContain("Install a build", message);
    }

    [Fact]
    public void DescribeSdkBindFailure_TheRuntimesOwnRefusal_IsRecognised()
    {
        // The real shape: a module load context delegates the SDK to the Default context, which holds Core's lower
        // version and refuses a higher reference.
        var context = new ModuleLoadContext(typeof(ModuleCompatibilityGateTests).Assembly.Location);
        Exception? thrown = null;
        try
        {
            context.LoadFromAssemblyName(new System.Reflection.AssemblyName("RadKit.Revit.SDK, Version=99.0.0.0"));
        }
        catch (Exception ex)
        {
            thrown = ex;
        }
        finally
        {
            context.Unload();
        }

        Assert.NotNull(thrown);
        var message = ModuleCompatibilityGate.DescribeSdkBindFailure(thrown!, ModuleCompatibilityGate.LoadedSdkVersion);
        Assert.NotNull(message);
        Assert.Contains("RadKit.Revit.SDK 99.0", message);
    }

    [Fact]
    public void DescribeSdkBindFailure_AnyOtherFailure_IsNotTheSdks()
    {
        Assert.Null(ModuleCompatibilityGate.DescribeSdkBindFailure(
            new FileLoadException("Could not load.", "Newtonsoft.Json, Version=13.0.0.0"), CoreSdk));
        Assert.Null(ModuleCompatibilityGate.DescribeSdkBindFailure(new InvalidOperationException("no entry type"), CoreSdk));
    }

    [Fact]
    public void LoadedSdkVersion_IsTheSdkAssemblysVersion()
        => Assert.Equal(typeof(ModuleManifest).Assembly.GetName().Version, ModuleCompatibilityGate.LoadedSdkVersion);
}
