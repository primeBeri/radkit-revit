using System;
using System.IO;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Updates;
using Xunit;
using BootLayout = RadKit.Revit.Bootstrap.CoreStagingLayout;
using BootPaths = RadKit.Revit.Bootstrap.RadKitPaths;
using CoreLayout = RadKit.Revit.Core.Updates.CoreStagingLayout;
using CorePaths = RadKit.Revit.Core.Updates.RadKitPaths;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// TASK-180: every year-scoped path comes from one <c>RadKitPaths</c> (linked source, one copy in the Bootstrap and one
/// in Core), so a change to one place can no longer split the two. The values are user state, and the staging root is
/// frozen for 1.x (compatibility.md › Bootstrap to Core), so each one is pinned here.
/// </summary>
public class RadKitPathsTests
{
    private static readonly string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    private static readonly string Revit = Path.Combine(AppData, "RadKit", "Revit");
    private static readonly string Shadow = Path.Combine(Path.GetTempPath(), "RadKit", "ShadowCopy");
    private static readonly string LocalRevit = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RadKit", "Revit");

    [Fact]
    public void AKnownYear_ScopesEveryPath_InBothCopies()
    {
        var expected = new[]
        {
            Path.Combine(Revit, "2026"),
            Path.Combine(Revit, "2026", "Staging"),
            Path.Combine(Revit, "2026", "UpdateCache"),
            Path.Combine(Revit, "2026", "disabled-modules.txt"),
            Path.Combine(Shadow, "2026"),
        };
        var boot = new BootPaths(2026);
        var core = new CorePaths(2026);

        Assert.Equal(expected, new[] { boot.Root, boot.Staging, boot.UpdateCache, boot.DisabledModulesFile, boot.ShadowCopy });
        Assert.Equal(expected, new[] { core.Root, core.Staging, core.UpdateCache, core.DisabledModulesFile, core.ShadowCopy });
        // TASK-178: a PID means nothing on another machine, so the markers never roam with %APPDATA%.
        Assert.Equal(Path.Combine(LocalRevit, "2026", "Loading"), boot.LoadMarkers);
        Assert.Equal(Path.Combine(LocalRevit, "2026", "Loading"), core.LoadMarkers);
    }

    [Fact]
    public void AnUnknownYear_UsesTheUnscopedRoot_AndNoDisabledModulesFile_InBothCopies()
    {
        // No year in practice means a headless test: never a guessed year, and disables stay in memory (TASK-111).
        var expected = new[]
        {
            Revit,
            Path.Combine(Revit, "Staging"),
            Path.Combine(Revit, "UpdateCache"),
            null,
            Path.Combine(Shadow, "unknown-year"),
        };
        var boot = new BootPaths(null);
        var core = new CorePaths(null);

        Assert.Equal(expected, new[] { boot.Root, boot.Staging, boot.UpdateCache, boot.DisabledModulesFile, boot.ShadowCopy });
        Assert.Equal(expected, new[] { core.Root, core.Staging, core.UpdateCache, core.DisabledModulesFile, core.ShadowCopy });
        Assert.Equal(Shadow, CorePaths.ShadowCopyBase);
        Assert.Equal(Shadow, BootPaths.ShadowCopyBase);
        Assert.Null(boot.LoadMarkers);
        Assert.Null(core.LoadMarkers);
    }

    [Theory]
    [InlineData(2026)]
    [InlineData(null)]
    public void EveryFormerBuilder_ReturnsRadKitPathsValue(int? year)
    {
        var paths = new CorePaths(year);

        Assert.Equal(paths.Staging, CoreLayout.StagingRootFor(year));
        Assert.Equal(new BootPaths(year).Staging, BootLayout.StagingRootFor(year));
        Assert.Equal(paths.Staging, UpdateStaging.DefaultRootFor(year));
        Assert.Equal(paths.UpdateCache, UpdateCatalogue.DefaultCacheDirFor(year));
        Assert.Equal(paths.ShadowCopy, ShadowCopyHelper.RootFor(year));
        if (year is int known)
            Assert.Equal(paths.DisabledModulesFile, DisabledModulesStore.DefaultPathFor(known));
    }

    // TASK-233: Revit gives every session its own TEMP, %TEMP%\{guid}\, so a shadow root under it was new each session
    // and start-up CleanStale never saw an earlier session's copies. The root goes under the user's TEMP instead.
    [Theory]
    [InlineData(@"C:\Users\u\AppData\Local\Temp\81afc0fc-1d2e-4f3a-9b8c-7d6e5f4a3b2c\", @"C:\Users\u\AppData\Local\Temp")]
    [InlineData(@"C:\Users\u\AppData\Local\Temp\81afc0fc-1d2e-4f3a-9b8c-7d6e5f4a3b2c", @"C:\Users\u\AppData\Local\Temp")]
    [InlineData(@"C:\Users\u\AppData\Local\Temp\", @"C:\Users\u\AppData\Local\Temp")]   // outside Revit: unchanged
    [InlineData(@"C:\Users\u\AppData\Local\Temp\2\", @"C:\Users\u\AppData\Local\Temp\2")] // a session number is not a GUID
    [InlineData(@"D:\t\", @"D:\t")]
    public void UserTemp_DropsRevitsPerSessionFolder(string tempPath, string expected)
    {
        Assert.Equal(expected, BootPaths.UserTemp(tempPath));
        Assert.Equal(expected, CorePaths.UserTemp(tempPath));
    }

    [Fact]
    public void TwoRevitSessionsTemps_ShareOneShadowRoot()
    {
        const string user = @"C:\Users\u\AppData\Local\Temp";
        var first = CorePaths.UserTemp(Path.Combine(user, Guid.NewGuid().ToString(), ""));
        var second = CorePaths.UserTemp(Path.Combine(user, Guid.NewGuid().ToString(), ""));

        Assert.Equal(first, second);
    }

    [Fact]
    public void TheShadowBase_IsUnderTheUsersTemp()
        => Assert.Equal(Path.Combine(CorePaths.UserTemp(Path.GetTempPath()), "RadKit", "ShadowCopy"), CorePaths.ShadowCopyBase);
}
