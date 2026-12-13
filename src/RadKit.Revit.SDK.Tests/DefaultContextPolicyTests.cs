using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using RadKit.Revit.Core.Loader;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-181, TASK-220 (decision-024): which assembly names a module ALC sends to the Default ALC. The
/// contract names and Revit's .NET platform always go there (type identity with the Revit API, WPF and
/// Core); any other name goes there only when the module does not ship it.
/// </summary>
public class DefaultContextPolicyTests
{
    private static readonly Version V8 = new(8, 0, 0, 0);
    private static readonly Version V10 = new(10, 0, 0, 0);
    private static readonly Version V11 = new(11, 0, 0, 0);

    private static AssemblyName Name(string name, Version? version = null) => new(name) { Version = version ?? V11 };

    private static Version? NotPlatform(string _) => null;

    private static Func<string, Version?> PlatformServes(Version version) => _ => version;

    [Theory]
    [InlineData("RadKit.Revit.SDK")]
    [InlineData("RevitAPI")]
    [InlineData("RevitAPIUI")]
    [InlineData("AdWindows")]
    [InlineData("AdskRcManaged")]
    [InlineData("Nice3point.Revit.Toolkit")]
    [InlineData("Wpf.Ui")]
    [InlineData("Wpf.Ui.Abstractions")]
    [InlineData("PresentationFramework")]
    [InlineData("System.Xaml")]
    [InlineData("netstandard")]
    [InlineData("mscorlib")]
    public void Contract_AlwaysDelegates_EvenWithAPrivateCopy(string name)
    {
        // A private copy of a contract assembly would load into the collectible ALC and break type
        // identity with Core's copy — it must never be used, whatever the module ships.
        Assert.True(DefaultContextPolicy.ShouldDelegate(Name(name), hasPrivateCopy: true, shippedVersion: null, NotPlatform));
    }

    [Theory]
    [InlineData("System.Drawing.Common")]
    [InlineData("System.Collections.Immutable")]
    [InlineData("System.Text.Json")]
    public void PlatformName_RuntimeAtLeastAsNewAsTheShippedCopy_Delegates(string name)
    {
        // The Revit API and the shared libraries exchange platform types (RevitAPI returns
        // System.Drawing.Bitmap; Nice3point.Revit.Extensions returns ImmutableDictionary). When Revit's runtime
        // is at least as new as the module's copy, the module binds the runtime's, never a second one.
        Assert.True(DefaultContextPolicy.ShouldDelegate(Name(name, V10), hasPrivateCopy: true, shippedVersion: V10, PlatformServes(V10)));
        Assert.True(DefaultContextPolicy.ShouldDelegate(Name(name, V8), hasPrivateCopy: true, shippedVersion: V8, PlatformServes(V10)));
    }

    [Fact]
    public void PlatformName_ShippedCopyNewerThanTheRuntime_LoadsItForEveryReference()
    {
        // Microsoft.Extensions.* 11 brings System.Text.Json 11; Revit runs .NET 10, whose binder refuses the higher
        // reference. The decision follows the shipped copy, so a helper's reference to 10.0 lands on the same
        // private 11 as the rest of the module: one copy per name per module.
        Assert.False(DefaultContextPolicy.ShouldDelegate(Name("System.Text.Json", V11), hasPrivateCopy: true, shippedVersion: V11, PlatformServes(V10)));
        Assert.False(DefaultContextPolicy.ShouldDelegate(Name("System.Text.Json", V10), hasPrivateCopy: true, shippedVersion: V11, PlatformServes(V10)));
    }

    [Fact]
    public void PlatformName_UnversionedShippedCopy_Delegates()
    {
        Assert.True(DefaultContextPolicy.ShouldDelegate(Name("System.Text.Json"), hasPrivateCopy: true, shippedVersion: null, PlatformServes(V10)));
    }

    [Theory]
    [InlineData("Microsoft.Extensions.ObjectPool")]
    [InlineData("Microsoft.IO.RecyclableMemoryStream")]
    [InlineData("Humanizer")]
    public void ShippedNonPlatformName_LoadsThePrivateCopy(string name)
    {
        // decision-024: what the module ships, it gets — even a name Default also holds (Revit's TPA list
        // carries the ASP.NET Core shared framework, so most Microsoft.Extensions.*), so a family never splits.
        Assert.False(DefaultContextPolicy.ShouldDelegate(Name(name), hasPrivateCopy: true, shippedVersion: null, NotPlatform));
    }

    [Theory]
    [InlineData("System.Runtime")]
    [InlineData("Microsoft.Extensions.ObjectPool")]
    [InlineData("Humanizer")]
    public void NameTheModuleDoesNotShip_Delegates(string name)
    {
        Assert.True(DefaultContextPolicy.ShouldDelegate(Name(name), hasPrivateCopy: false, shippedVersion: null, NotPlatform));
    }

    [Fact]
    public void RuntimePlatform_IsTheBaseAndWindowsDesktopSharedFrameworks_FromTheTpaList()
    {
        string[] tpa =
        [
            @"C:\Program Files\dotnet\shared\Microsoft.NETCore.App\10.0.1\System.Text.Json.dll",
            @"C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.1\System.Drawing.Common.dll",
            @"C:\Program Files\dotnet\shared\Microsoft.AspNetCore.App\10.0.1\Microsoft.Extensions.ObjectPool.dll",
            @"C:\Program Files\Autodesk\Revit 2026\RevitAPI.dll",
            @"C:\Program Files\Autodesk\Revit 2026\Microsoft.NETCore.App\x\Odd.dll",
        ];

        var platform = RuntimePlatform.FromTpa(string.Join(Path.PathSeparator, tpa));

        Assert.Equal(["System.Drawing.Common", "System.Text.Json"], platform.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(tpa[0], platform["System.Text.Json"]);
    }

    [Fact]
    public void RuntimePlatform_ThisProcess_ProvidesTheBclAndWpfRuntimeButNotAppAssemblies()
    {
        Assert.True(RuntimePlatform.Provides("System.Text.Json"));
        Assert.True(RuntimePlatform.Provides("System.Collections.Immutable"));
        Assert.True(RuntimePlatform.Provides("System.Drawing.Common"));
        Assert.False(RuntimePlatform.Provides("Microsoft.Testing.Platform")); // on the TPA list, from the app folder
        Assert.False(RuntimePlatform.Provides(TestAssets.PrivateDependencyName));
    }

    [Fact]
    public void RuntimePlatform_VersionOf_ReadsTheRuntimesCopy()
    {
        Assert.Equal(typeof(System.Text.Json.JsonSerializer).Assembly.GetName().Version, RuntimePlatform.VersionOf("System.Text.Json"));
        Assert.Null(RuntimePlatform.VersionOf("Microsoft.Testing.Platform"));
    }

    [Fact]
    public void ContractPrefixes_MatchTheSdkTargetsBuildFilter()
    {
        // The build (RadKitResolveModulePayload) keeps these names out of every module folder and zip;
        // the runtime never loads a module's copy of them. If the lists drift, a module either ships a
        // copy the runtime ignores or misses one it needs. Edit both together.
        var targets = File.ReadAllText(Path.Combine(TestAssets.RepoRoot, "src", "RadKit.Revit.SDK", "build", "RadKit.Revit.SDK.targets"));
        var match = Regex.Match(targets, @"<_RadKitSharedAssemblyPrefixes>(?<list>[^<]*)</_RadKitSharedAssemblyPrefixes>");
        Assert.True(match.Success, "RadKit.Revit.SDK.targets must define _RadKitSharedAssemblyPrefixes.");
        var buildList = match.Groups["list"].Value
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .OrderBy(s => s, StringComparer.Ordinal);

        Assert.Equal(DefaultContextPolicy.ContractPrefixes.OrderBy(s => s, StringComparer.Ordinal), buildList);
    }

    [Fact]
    public void CorePackagePattern_CoversEveryPackageCoreSharesWithModules()
    {
        // The module payload drops copy-local files from the packages Core ships (_RadKitCorePackagePattern),
        // because the module gets Core's copy. A runtime package Core gains must be classified: shared with
        // modules (add it to the pattern) or Core-only (add it to CoreOnly below, with the reason in its comment).
        string[] coreOnly = ["Huml.Net", "Material.Icons.WPF", "Serilog", "Serilog.Sinks.File", "Serilog.Sinks.Debug"];
        var src = Path.Combine(TestAssets.RepoRoot, "src");
        var targets = File.ReadAllText(Path.Combine(src, "RadKit.Revit.SDK", "build", "RadKit.Revit.SDK.targets"));
        var match = Regex.Match(targets, @"<_RadKitCorePackagePattern>(?<p>[^<]*)</_RadKitCorePackagePattern>");
        Assert.True(match.Success, "RadKit.Revit.SDK.targets must define _RadKitCorePackagePattern.");

        var runtimePackages = XDocument.Load(Path.Combine(src, "RadKit.Revit.Core", "RadKit.Revit.Core.csproj"))
            .Descendants("PackageReference")
            .Where(e => (string?)e.Attribute("ExcludeAssets") != "runtime")
            .Select(e => (string)e.Attribute("Include")!)
            .Except(coreOnly, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Assert.NotEmpty(runtimePackages);
        foreach (var id in runtimePackages)
            Assert.True(Regex.IsMatch(id, match.Groups["p"].Value),
                $"Core ships package '{id}' but _RadKitCorePackagePattern in RadKit.Revit.SDK.targets does not cover it. " +
                "If modules share it through the Default ALC, add it to the pattern; if only Core uses it, add it to CoreOnly in this test.");
    }
}
