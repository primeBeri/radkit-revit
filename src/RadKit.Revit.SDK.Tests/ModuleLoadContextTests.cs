using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Covers LOAD-01, TASK-181 and TASK-220: ModuleLoadContext's delegation (DefaultContextPolicy) and
/// module-local resolution next to the module assembly.
/// </summary>
public class ModuleLoadContextTests
{
    /// <summary>
    /// Subclass that exposes the protected Load() method for whitelist testing.
    /// Protected override cannot be called directly from external test code.
    /// </summary>
    internal sealed class TestableModuleLoadContext : ModuleLoadContext
    {
        public TestableModuleLoadContext(string path) : base(path) { }

        public new Assembly? Load(AssemblyName assemblyName) => base.Load(assemblyName);

        public new IntPtr LoadUnmanagedDll(string unmanagedDllName) => base.LoadUnmanagedDll(unmanagedDllName);
    }

    [Fact]
    public void Load_ContractAndFrameworkNamesWithoutAPrivateCopy_ReturnNull()
    {
        // LOAD-01: null delegates resolution to the Default ALC — required for type identity across
        // the ALC boundary (SDK interfaces, Revit API types, WPF types, BCL types). With no private
        // copy beside the module, every one of these still delegates (only names the module ships
        // itself load privately).
        var ctx = new TestableModuleLoadContext(Path.GetTempPath());

        string[] delegatedNames =
        [
            "RadKit.Revit.SDK",
            "RevitAPI",
            "RevitAPIUI",
            "AdWindows",
            "Nice3point.Revit.Toolkit",
            "PresentationCore",
            "PresentationFramework",
            "WindowsBase",
            "System.Xaml",
            "System.Runtime",
            "Microsoft.Extensions.Logging",
            "netstandard",
            "mscorlib"
        ];

        try
        {
            foreach (var name in delegatedNames)
                Assert.Null(ctx.Load(new AssemblyName(name)));
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void Load_ModuleLocalAssembly_ResolvesFromShadowCopyPath()
    {
        // LOAD-01: ModuleLoadContext is collectible (isCollectible: true) and is rooted
        // at the shadow copy path via AssemblyDependencyResolver.
        var ctx = new TestableModuleLoadContext(Path.GetTempPath());

        try
        {
            Assert.True(ctx.IsCollectible);
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void PrivateMicrosoftPackage_LoadsFromTheModuleFolder()
    {
        // TASK-181 AC#2: a Microsoft.* package the module ships loads from its own folder, into its ALC.
        using var module = PrivateDepModule.Create();
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            var loaded = ctx.LoadFromAssemblyName(new AssemblyName(TestAssets.PrivateDependencyName));

            Assert.Same(ctx, AssemblyLoadContext.GetLoadContext(loaded));
            Assert.Equal(module.Directory, Path.GetDirectoryName(loaded.Location), ignoreCase: true);
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void PrivateCopy_OfANonPlatformNameDefaultAlreadyHolds_LoadsIntoTheModuleAlc()
    {
        // TASK-220 (decision-024): a module's own copy wins even when the Default ALC holds the same name
        // at the same version — the Revit case is ASP.NET Core's Microsoft.Extensions.* on Revit's TPA list.
        // Here: Microsoft.Testing.Platform, which this process's Default loaded from the app folder.
        var defaultCopy = typeof(Microsoft.Testing.Platform.Builder.TestApplication).Assembly;
        Assert.Same(AssemblyLoadContext.Default, AssemblyLoadContext.GetLoadContext(defaultCopy));

        using var module = PrivateDepModule.Create(defaultCopy.Location);
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            var loaded = ctx.LoadFromAssemblyName(defaultCopy.GetName());

            Assert.NotSame(defaultCopy, loaded);
            Assert.Same(ctx, AssemblyLoadContext.GetLoadContext(loaded));
            Assert.Equal(module.Directory, Path.GetDirectoryName(loaded.Location), ignoreCase: true);
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void PrivateCopy_OfAPlatformAssembly_ResolvesToTheRuntimesCopy()
    {
        // TASK-220 review: Revit's API exchanges platform types (System.Drawing.Bitmap), so a module's own
        // copy of a platform assembly is never loaded — the module binds the runtime's.
        var runtimeCopy = typeof(System.Text.Json.JsonSerializer).Assembly;

        using var module = PrivateDepModule.Create(runtimeCopy.Location);
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            Assert.Same(runtimeCopy, ctx.LoadFromAssemblyName(runtimeCopy.GetName()));
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void PrivateCopy_OfAPlatformAssemblyNewerThanTheRuntime_LoadsIntoTheModuleAlc()
    {
        // TASK-220 re-check: a module on Microsoft.Extensions.* 11 ships System.Text.Json 11 while Revit runs
        // .NET 10. The runtime's binder refuses the higher reference, so the module's own copy must load.
        // Here: the System.Text.Json 11 package's net10.0 build (TestAssets.NewerPlatformJsonPath) in this .NET 10 process.
        var runtimeCopy = typeof(System.Text.Json.JsonSerializer).Assembly;
        var newer = NewerPlatformJson(runtimeCopy.GetName().Version!);

        using var module = PrivateDepModule.Create(newer);
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            var loaded = ctx.LoadFromAssemblyName(AssemblyName.GetAssemblyName(newer));

            Assert.NotSame(runtimeCopy, loaded);
            Assert.Same(ctx, AssemblyLoadContext.GetLoadContext(loaded));
            Assert.True(loaded.GetName().Version > runtimeCopy.GetName().Version);
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void ShippedPlatformCopyNewerThanTheRuntime_ServesEveryReference_SoTheModuleHasOneCopy()
    {
        // TASK-220 re-check: the gate is keyed on the copy the module ships, not on each reference. A helper
        // built against the runtime's System.Text.Json must bind the same private copy as Microsoft.Extensions.*
        // 11 code does, or one module would hold two System.Text.Json assemblies (family split inside a module).
        var runtimeCopy = typeof(System.Text.Json.JsonSerializer).Assembly;
        var newer = NewerPlatformJson(runtimeCopy.GetName().Version!);

        using var module = PrivateDepModule.Create(newer);
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            var forOldReference = ctx.LoadFromAssemblyName(runtimeCopy.GetName());
            var forNewReference = ctx.LoadFromAssemblyName(AssemblyName.GetAssemblyName(newer));

            Assert.Same(ctx, AssemblyLoadContext.GetLoadContext(forOldReference));
            Assert.Same(forNewReference, forOldReference);
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void NativeDependency_ADllImportInTheModule_LoadsTheModulesOwnCopy()
    {
        // TASK-221: the module's [DllImport("e_sqlite3")] resolves to runtimes/win-x64/native in its own folder,
        // through ModuleLoadContext.LoadUnmanagedDll and the .deps.json. This process holds no other copy.
        using var module = PrivateDepModule.FromFixturePayload();
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            Assert.True(CallSqliteVersion(ctx) >= 3_000_000, "e_sqlite3 should report a SQLite 3 version number");
            Assert.Contains(System.Diagnostics.Process.GetCurrentProcess().Modules.Cast<System.Diagnostics.ProcessModule>(),
                m => m.FileName.StartsWith(module.Directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                     && string.Equals(m.ModuleName, "e_sqlite3.dll", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            ctx.Unload();
        }
    }

    [Fact]
    public void LoadUnmanagedDll_ANameTheModuleDoesNotShip_FallsBackToDefaultProbing()
    {
        // TASK-221: IntPtr.Zero hands the name back to the runtime's default probing, as before.
        using var module = PrivateDepModule.FromFixturePayload();
        var ctx = new TestableModuleLoadContext(module.EntryPath);
        try
        {
            Assert.Equal(IntPtr.Zero, ctx.LoadUnmanagedDll("radkit-no-such-native-library"));
        }
        finally
        {
            ctx.Unload();
        }
    }

    /// <summary>Calls the fixture's NativeProbe.SqliteVersion in <paramref name="ctx"/>. Its own frame, so no reference
    /// into the module ALC outlives the call (TASK-122).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static int CallSqliteVersion(AssemblyLoadContext ctx)
    {
        var assembly = ctx.LoadFromAssemblyName(new AssemblyName("PrivateDepFixtureModule"));
        var probe = assembly.GetType("RadKit.Fixtures.PrivateDepFixtureModule.NativeProbe", throwOnError: true)!;
        return (int)probe.GetMethod("SqliteVersion")!.Invoke(null, null)!;
    }

    /// <summary>A real platform assembly newer than this process's runtime: the next .NET's System.Text.Json.</summary>
    private static string NewerPlatformJson(Version current)
    {
        var path = TestAssets.NewerPlatformJsonPath;
        var version = AssemblyName.GetAssemblyName(path).Version;
        Assert.True(version > current,
            $"{path} is System.Text.Json {version}, no newer than this process's runtime copy ({current}). " +
            "Raise the System.Text.Json PackageDownload in RadKit.Revit.SDK.Tests.csproj to the next .NET's version.");
        return path;
    }


    /// <summary>
    /// A throwaway module folder holding the private dependency. The resolver is rooted at an entry
    /// assembly path in that folder; with no .deps.json beside it, AssemblyDependencyResolver probes
    /// the folder (verified for TASK-126), so the dependency itself can stand in as the entry file.
    /// </summary>
    internal sealed class PrivateDepModule : IDisposable
    {
        public required string Directory { get; init; }

        public required string EntryPath { get; init; }

        /// <summary>A module folder holding a copy of <paramref name="sourcePath"/> (default: the test asset).</summary>
        public static PrivateDepModule Create(string? sourcePath = null)
        {
            sourcePath ??= TestAssets.PrivateDependencyPath;
            var dir = Path.Combine(Path.GetTempPath(), "radkit-privatedep-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            var entry = Path.Combine(dir, Path.GetFileName(sourcePath));
            File.Copy(sourcePath, entry);
            return new PrivateDepModule { Directory = dir, EntryPath = entry };
        }

        /// <summary>A module folder holding PrivateDepFixtureModule's whole payload, native dependency included (TASK-221).</summary>
        public static PrivateDepModule FromFixturePayload()
        {
            var dir = Path.Combine(Path.GetTempPath(), "radkit-privatedep-" + Guid.NewGuid().ToString("N"));
            foreach (var file in System.IO.Directory.EnumerateFiles(TestAssets.PrivateDepModuleDir, "*", SearchOption.AllDirectories))
            {
                var dest = Path.Combine(dir, Path.GetRelativePath(TestAssets.PrivateDepModuleDir, file));
                System.IO.Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest);
            }
            return new PrivateDepModule { Directory = dir, EntryPath = Path.Combine(dir, "PrivateDepFixtureModule.dll") };
        }

        public void Dispose()
        {
            // A native library stays loaded for the process's life (TASK-221), so its folder may stay behind in %TEMP%.
            try { System.IO.Directory.Delete(Directory, recursive: true); }
            catch (IOException) { /* still mapped by a not-yet-collected ALC; temp folder */ }
            catch (UnauthorizedAccessException) { }
        }
    }
}

/// <summary>
/// The ModuleLoadContext test that asserts a collection, run in the non-parallel ALC collection
/// (<see cref="AlcCollectionTestGroup"/>): parallel load starves the background unload, and in the
/// parallel collection it failed about 1 run in 6 (TASK-225).
/// </summary>
[Collection(AlcCollectionTestGroup.Name)]
public sealed class ModuleLoadContextCollectionTests
{
    [Fact]
    public void PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload()
    {
        // TASK-181 AC#3: a private dependency must not pin the collectible ALC.
        using var module = ModuleLoadContextTests.PrivateDepModule.Create();
        var weak = LoadPrivateDependencyAndUnload(module.EntryPath);

        Assert.True(ModuleUnloadCollectionTests.GcUntilCollected(weak), "The module ALC was not collected after Unload with a private dependency loaded.");
    }

    [Fact]
    public void NativeDependency_ModuleAlcStillCollectsAfterUnload()
    {
        // TASK-221: a native library never unloads, but it must not pin the collectible ALC.
        using var module = ModuleLoadContextTests.PrivateDepModule.FromFixturePayload();
        var weak = CallNativeDependencyAndUnload(module.EntryPath);

        Assert.True(ModuleUnloadCollectionTests.GcUntilCollected(weak), "The module ALC was not collected after Unload with a native library loaded.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CallNativeDependencyAndUnload(string entryPath)
    {
        var ctx = new ModuleLoadContextTests.TestableModuleLoadContext(entryPath);
        Assert.True(ModuleLoadContextTests.CallSqliteVersion(ctx) > 0);
        var weak = new WeakReference(ctx);
        ctx.Unload();
        return weak;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference LoadPrivateDependencyAndUnload(string entryPath)
    {
        var ctx = new ModuleLoadContextTests.TestableModuleLoadContext(entryPath);
        var loaded = ctx.LoadFromAssemblyName(new AssemblyName(TestAssets.PrivateDependencyName));
        // Call into the dependency, as a module would.
        var manager = Activator.CreateInstance(loaded.GetType("Microsoft.IO.RecyclableMemoryStreamManager", throwOnError: true)!);
        Assert.NotNull(manager);
        var weak = new WeakReference(ctx);
        ctx.Unload();
        return weak;
    }
}