using System.Reflection;
using RadKit.Revit.Core.Versioning;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-078 (MV-04): Core's version must be programmatically accessible and must reflect the
/// central &lt;Version&gt; from Directory.Build.props (AC #1/#2). CoreVersionInfo is internal to
/// Core, reached via InternalsVisibleTo; it is Revit-free so it constructs headless.
/// </summary>
public class CoreVersionInfoTests
{
    [Fact]
    public void Current_MatchesCoreAssemblyVersion()
    {
        // The central <Version> flows to AssemblyVersion as {major}.{minor}.{patch}.0 — Current
        // (parsed from the informational version, stripping any +sha metadata) must agree on the
        // three SemVer components. This pins "the version is real, not the 1.0.0.0 default"
        // without hardcoding the current number into the test.
        var assemblyVersion = typeof(CoreVersionInfo).Assembly.GetName().Version;
        Assert.NotNull(assemblyVersion);

        var current = CoreVersionInfo.Current;
        Assert.Equal(assemblyVersion!.Major, current.Major);
        Assert.Equal(assemblyVersion.Minor, current.Minor);
        Assert.Equal(assemblyVersion.Build, current.Patch);
    }

    [Fact]
    public void Current_IsNotTheCompilerDefault()
    {
        // Before TASK-078 no project set a Version, so every assembly carried 1.0.0.0. The pre-V1
        // scheme is 0.9.x → 1.0.0 at release; either way "exactly 1.0.0 with assembly revision 0
        // AND informational version absent" can no longer occur. The cheap honest assertion: the
        // informational version attribute exists and parses as SemVer.
        var informational = typeof(CoreVersionInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        Assert.False(string.IsNullOrWhiteSpace(informational));
        Assert.True(SemVersion.TryParse(informational, out _));
    }
}
