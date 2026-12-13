using System;
using System.IO;
using System.Linq;

namespace RadKit.Revit.SDK.Tests;

/// <summary>Paths shared by the loader tests: the repo root and the private-dependency test asset.</summary>
internal static class TestAssets
{
    /// <summary>
    /// <c>Microsoft.IO.RecyclableMemoryStream.dll</c> copied into the test output (csproj, never
    /// referenced), so the test process's Default ALC has no copy: a private dependency the tests can
    /// tell apart from anything Default holds.
    /// </summary>
    internal static string PrivateDependencyPath =>
        Path.Combine(AppContext.BaseDirectory, "TestAssets", "PrivateDep", PrivateDependencyName + ".dll");

    internal const string PrivateDependencyName = "Microsoft.IO.RecyclableMemoryStream";

    /// <summary>
    /// PrivateDepFixtureModule's payload (csproj, from <c>RadKitResolveModulePayload</c>): its assembly, its
    /// <c>.deps.json</c> and the native <c>runtimes/win-x64/native/e_sqlite3.dll</c> (TASK-221). The fixture's native
    /// package is PrivateAssets, so this process has no other copy of it.
    /// </summary>
    internal static string PrivateDepModuleDir =>
        Path.Combine(AppContext.BaseDirectory, "TestAssets", "PrivateDepModule");

    /// <summary>
    /// The next .NET's <c>System.Text.Json</c> (its package's <c>net10.0</c> build), copied into the test output
    /// (csproj <c>PackageDownload</c>, never referenced): a platform assembly newer than the test runtime's, as a
    /// module on <c>Microsoft.Extensions.*</c> 11 ships under Revit's .NET 10 (decision-024).
    /// </summary>
    internal static string NewerPlatformJsonPath =>
        Path.Combine(AppContext.BaseDirectory, "TestAssets", "NewerPlatform", "System.Text.Json.dll");

    /// <summary>The Revit year this test assembly was built for (csproj <c>AssemblyMetadata</c> from <c>$(RevitYear)</c>).</summary>
    internal static int RevitYear { get; } = int.Parse(
        typeof(TestAssets).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>().Single(a => a.Key == "RevitYear").Value!,
        System.Globalization.CultureInfo.InvariantCulture);

    internal static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "RadKit.Revit.sln")))
                dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("RadKit.Revit.sln not found above the test output.");
        }
    }
}
