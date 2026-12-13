using System;
using System.Reflection;
using RadKit.Revit.SDK;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-121: the SDK's AssemblyVersion is pinned to {major}.{minor}.0.0 so a patch release never
/// raises the Core floor of modules rebuilt against it. Core's ModuleLoadContext hands
/// RadKit.Revit.SDK to the Default ALC by name, and the Default ALC refuses a reference to a HIGHER
/// version than the copy Core loaded — so an SDK 0.9.1.0 reference cannot bind on Core 0.9.0.
/// FileVersion/InformationalVersion still carry the full version (docs/conventions/versioning.md).
/// </summary>
public class SdkAssemblyVersionTests
{
    private static readonly Assembly Sdk = typeof(ModuleManifest).Assembly;

    [Fact]
    public void AssemblyVersion_IsPinnedToMajorMinor()
    {
        var assemblyVersion = Sdk.GetName().Version!;
        var full = FullVersion();

        Assert.True(
            assemblyVersion == new Version(full.Major, full.Minor, 0, 0),
            $"RadKit.Revit.SDK AssemblyVersion is {assemblyVersion}, expected {full.Major}.{full.Minor}.0.0. " +
            "Pin it in RadKit.Revit.SDK.csproj: modules bind the SDK by version through the Default ALC, so " +
            "a patch-level AssemblyVersion makes every module rebuilt against it fail to load on an older " +
            "Core of the same minor (docs/conventions/versioning.md).");
    }

    [Fact]
    public void FileVersion_CarriesTheFullVersion()
    {
        var fileVersion = Sdk.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
        var full = FullVersion();

        Assert.Equal($"{full.Major}.{full.Minor}.{full.Build}.0", fileVersion);
    }

    /// <summary>The central &lt;Version&gt;, read from InformationalVersion (prerelease and
    /// +commit metadata stripped).</summary>
    private static Version FullVersion()
    {
        var informational = Sdk.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        var core = informational.Split('+', '-')[0];
        return Version.Parse(core);
    }
}
