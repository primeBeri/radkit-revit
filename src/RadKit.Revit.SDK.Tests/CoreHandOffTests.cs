using System;
using System.IO;
using System.Linq;
using System.Runtime.Loader;
using RadKit.Revit.Bootstrap;
using RadKit.Revit.SDK.Testing;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// The Bootstrap's hand-off to Core (TASK-165 AC#1): Core loads into the context that holds the
/// Bootstrap (Default on 2025-2027 today; an add-in context under Revit's native isolation later), and
/// Core's own dependencies resolve from the install directory into that same context. The PrivateDep
/// fixture stands in for Core here: its private dependency is in no context of the test process.
/// </summary>
public sealed class CoreHandOffTests : IDisposable
{
    private const string FixtureCoreFile = "PrivateDepFixtureModule.dll";
    private const string FixtureEntryType = "RadKit.Fixtures.PrivateDepFixtureModule.PrivateDepEntry";

    private readonly string _installDir =
        Path.Combine(Path.GetTempPath(), "RadKitTests", "handoff-" + Guid.NewGuid().ToString("N"));

    public CoreHandOffTests()
    {
        // Created first: it also creates RadKitTests, which a fresh machine (CI) does not have yet.
        Directory.CreateDirectory(_installDir);

        // An unloaded context frees its files only after a later GC, so Dispose often cannot delete them:
        // sweep what earlier runs left behind instead (a day old, so never a parallel run's folder).
        foreach (var stale in Directory.EnumerateDirectories(Path.GetDirectoryName(_installDir)!, "handoff-*")
                     .Where(d => Directory.GetLastWriteTimeUtc(d) < DateTime.UtcNow.AddDays(-1)))
            try { Directory.Delete(stale, recursive: true); } catch { /* still locked by a live process */ }

        File.Copy(typeof(CoreStagedUpdate).Assembly.Location, Path.Combine(_installDir, "RadKit.Revit.Bootstrap.dll"));
        File.Copy(Path.Combine(AppContext.BaseDirectory, "TestAssets", "HandOff", FixtureCoreFile),
            Path.Combine(_installDir, FixtureCoreFile));
        File.Copy(TestAssets.PrivateDependencyPath, Path.Combine(_installDir, TestAssets.PrivateDependencyName + ".dll"));
        // The fixture's OnLoad also calls its native dependency (TASK-221). This context has no .deps.json resolver, so
        // the DllImport finds it beside the assembly, as a Core's own native file would be. Without it the test passes
        // only when an earlier test in the process happened to load e_sqlite3.
        File.Copy(Path.Combine(TestAssets.PrivateDepModuleDir, "runtimes", "win-x64", "native", "e_sqlite3.dll"),
            Path.Combine(_installDir, "e_sqlite3.dll"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_installDir, recursive: true); } catch { /* files of an unloaded context may stay locked a while */ }
    }

    [Fact]
    public void Activate_LoadsCoreAndItsSibling_IntoTheBootstrapsContext()
    {
        var context = new AssemblyLoadContext("handoff-test", isCollectible: true);
        try
        {
            // The Bootstrap itself is loaded into a non-Default context, as Revit's add-in isolation would.
            var bootstrap = context.LoadFromAssemblyPath(Path.Combine(_installDir, "RadKit.Revit.Bootstrap.dll"));
            var handOffType = bootstrap.GetType(typeof(CoreHandOff).FullName!, throwOnError: true)!;
            using var handOff = (IDisposable)Activator.CreateInstance(handOffType, _installDir)!;
            Func<Type, object> factory = type =>
            {
                // OnLoad uses the private dependency, so it must resolve as Core's would.
                var module = (IRadKitModule)Activator.CreateInstance(type)!;
                module.OnLoad(new FakeRadKitServiceProvider());
                return module;
            };

            var entry = handOffType.GetMethod(nameof(CoreHandOff.Activate))!
                .Invoke(handOff, new object[] { factory, FixtureCoreFile, FixtureEntryType })!;

            Assert.Same(context, AssemblyLoadContext.GetLoadContext(entry.GetType().Assembly));
            var sibling = Assert.Single(context.Assemblies, a => a.GetName().Name == TestAssets.PrivateDependencyName);
            Assert.Equal(Path.GetFullPath(_installDir), Path.GetDirectoryName(sibling.Location));
            Assert.DoesNotContain(AssemblyLoadContext.Default.Assemblies, a => a.GetName().Name == TestAssets.PrivateDependencyName);
        }
        finally
        {
            context.Unload();
        }
    }

    [Fact]
    public void Resolve_ServesOnlyRequestsFromAssembliesInTheInstallDir()
    {
        // Another add-in's failed lookup must never get RAD·kit's copy: the requester here is the test assembly.
        using var handOff = new CoreHandOff(_installDir);

        Assert.Null(handOff.Resolve(null, new ResolveEventArgs(TestAssets.PrivateDependencyName, typeof(CoreHandOffTests).Assembly)));
        Assert.Null(handOff.Resolve(null, new ResolveEventArgs(TestAssets.PrivateDependencyName, requestingAssembly: null)));
    }

    [Theory]
    [InlineData("", true)]                     // {installDir}\x.dll
    [InlineData("RvtMcp", false)]              // a neighbour add-in's subfolder (Addins\{year}\RvtMcp)
    [InlineData("..\\{leaf}x", false)]         // a sibling folder whose name only starts with the install dir's
    public void IsInInstallDir_IsExactDirectoryEquality(string relativeDir, bool expected)
    {
        using var handOff = new CoreHandOff(_installDir);
        var dir = Path.GetFullPath(Path.Combine(_installDir, relativeDir.Replace("{leaf}", Path.GetFileName(_installDir))));

        Assert.Equal(expected, handOff.IsInInstallDir(Path.Combine(dir, "x.dll")));
        Assert.Equal(expected, handOff.IsInInstallDir(Path.Combine(dir.ToUpperInvariant(), "x.dll"))); // Windows paths
        Assert.False(handOff.IsInInstallDir(null));
        Assert.False(handOff.IsInInstallDir(""));
    }

    [Fact]
    public void Resolve_RefusesARequesterOutsideDefault_AsLoadFromDid()
    {
        // The AppDomain event may not return an assembly into a collectible context (NotSupportedException); a
        // non-Default requester is never ours to serve there. RAD·kit's own context uses Resolving instead.
        var context = new AssemblyLoadContext("handoff-resolve-test", isCollectible: true);
        try
        {
            var requester = context.LoadFromAssemblyPath(Path.Combine(_installDir, FixtureCoreFile));
            using var handOff = new CoreHandOff(_installDir);

            Assert.Null(handOff.Resolve(null, new ResolveEventArgs(TestAssets.PrivateDependencyName, requester)));
            Assert.DoesNotContain(context.Assemblies, a => a.GetName().Name == TestAssets.PrivateDependencyName);
        }
        finally
        {
            context.Unload();
        }
    }

    [Fact]
    public void Activate_MissingEntryType_ThrowsNamingTypeAndFile()
    {
        // In a collectible context of its own, so the fixture never lands in the test process's Default.
        var context = new AssemblyLoadContext("handoff-missing-entry-test", isCollectible: true);
        try
        {
            var bootstrap = context.LoadFromAssemblyPath(Path.Combine(_installDir, "RadKit.Revit.Bootstrap.dll"));
            var handOffType = bootstrap.GetType(typeof(CoreHandOff).FullName!, throwOnError: true)!;
            using var handOff = (IDisposable)Activator.CreateInstance(handOffType, _installDir)!;
            Func<Type, object> factory = t => t;

            var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() => handOffType
                .GetMethod(nameof(CoreHandOff.Activate))!
                .Invoke(handOff, new object[] { factory, FixtureCoreFile, "RadKit.Fixtures.NoSuchEntry" }));
            var inner = Assert.IsType<InvalidOperationException>(ex.InnerException);
            Assert.Contains("RadKit.Fixtures.NoSuchEntry", inner.Message);
            Assert.Contains(FixtureCoreFile, inner.Message);
        }
        finally
        {
            context.Unload();
        }
    }

    [Theory]
    [InlineData(null, null)]          // no floor declared: any Bootstrap hosts it
    [InlineData("0.9.1", null)]
    [InlineData("0.9.0", null)]
    [InlineData("0.9.2", "needs Bootstrap 0.9.2 or later")]
    [InlineData("1.0.0", "needs Bootstrap 1.0.0 or later")]
    [InlineData("abc", "unreadable minimum Bootstrap version 'abc'")]
    [InlineData("1.0", "unreadable minimum Bootstrap version '1.0'")]
    [InlineData("1.0.0-rc.1", "unreadable minimum Bootstrap version '1.0.0-rc.1'")]
    public void BootstrapFloor_ComparesMajorMinorPatch(string? declared, string? expectedProblem)
    {
        var problem = BootstrapFloor.Problem(new Version(0, 9, 1, 0), declared);

        if (expectedProblem is null)
            Assert.Null(problem);
        else
            Assert.Contains(expectedProblem, problem);
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, true)]
    [InlineData(10, false)]
    [InlineData(11, false)]
    public void RuntimeFloor_RefusesARuntimeBelowDotNet10(int major, bool refused)
    {
        var problem = RuntimeFloor.Problem(new Version(major, 0, 5));

        Assert.Equal(refused, problem is not null);
        if (refused)
            Assert.Contains("RAD·kit needs Revit 2025.5 / 2026.5 or later", problem);
    }
}
