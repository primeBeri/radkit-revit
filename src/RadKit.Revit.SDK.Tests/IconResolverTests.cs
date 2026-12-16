// TASK-037 — covers the resolved-icon cache added to IconResolver.
// IconResolver is internal; reached here via InternalsVisibleTo("RadKit.Revit.SDK.Tests")
// declared in RadKit.Revit.Core.csproj. BitmapImage requires an STA thread, hence [StaFact].
using System;
using System.IO;
using RadKit.Revit.Core.Icons;
using Xunit;

namespace RadKit.Revit.SDK.Tests;

/// <summary>
/// Verifies the IconResolver bitmap cache: reuse across calls, frozen instances, no disk
/// access on a cache hit, unchanged placeholder fallback behaviour, and eviction via
/// IconResolver.ClearModuleCache (wired from ThemeManager.ClearModule on hot-reload).
/// The process-wide static caches are reset after every test (QC-22 — order independence).
/// </summary>
public sealed class IconResolverTests : IDisposable
{
    /// <inheritdoc />
    public void Dispose() => IconResolver.ResetCachesForTests();

    // Minimal valid 1x1 transparent PNG.
    private static readonly byte[] OnePixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    private static string CreateModuleIconDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "RadKitIconResolverTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void WriteIcon(string moduleIconDir, string iconName, int size, bool isDark)
    {
        var variant = isDark ? "D" : "L";
        var fileName = $"{iconName.ToLowerInvariant()}_{size}_{variant}.png";
        File.WriteAllBytes(Path.Combine(moduleIconDir, fileName), OnePixelPng);
    }

    // AC #1 — resolved icons are reused on subsequent calls.
    [StaFact]
    public void Resolve_CalledTwice_ReturnsSameCachedInstance()
    {
        var dir = CreateModuleIconDir();
        try
        {
            WriteIcon(dir, "foo", 32, true);

            var first = IconResolver.Resolve("foo", 32, true, dir);
            var second = IconResolver.Resolve("foo", 32, true, dir);

            Assert.NotNull(first);
            Assert.Same(first, second);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // AC #2 — cached images are frozen for cross-thread ribbon use.
    [StaFact]
    public void Resolve_ReturnsFrozenBitmapImage()
    {
        var dir = CreateModuleIconDir();
        try
        {
            WriteIcon(dir, "foo", 32, true);

            var image = IconResolver.Resolve("foo", 32, true, dir);

            Assert.NotNull(image);
            Assert.True(image!.IsFrozen);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // AC #3 — a cache hit performs no disk read: deleting the file after the first resolve
    // must not affect the second resolve (it would fall to the placeholder if disk were touched).
    [StaFact]
    public void Resolve_AfterFileDeleted_StillReturnsCachedInstance()
    {
        var dir = CreateModuleIconDir();
        try
        {
            WriteIcon(dir, "foo", 32, true);

            var first = IconResolver.Resolve("foo", 32, true, dir);
            Assert.NotNull(first);

            File.Delete(Path.Combine(dir, "foo_32_D.png"));

            var second = IconResolver.Resolve("foo", 32, true, dir);

            Assert.Same(first, second);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // AC #4a — missing icon still falls back to the (non-null, frozen) placeholder.
    [StaFact]
    public void Resolve_MissingFile_ReturnsFrozenPlaceholder()
    {
        var dir = CreateModuleIconDir();
        try
        {
            var image = IconResolver.Resolve("does-not-exist", 32, true, dir);

            Assert.NotNull(image);
            Assert.True(image!.IsFrozen);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // TASK-345: a button with no icon shows the fallback, the RAD·kit mark: one image per size and theme.
    [StaFact]
    public void Resolve_NoIconName_ReturnsTheFallback_OfItsSizeAndTheme()
    {
        var dir = CreateModuleIconDir();
        try
        {
            foreach (var size in new[] { 16, 32 })
                foreach (var isDark in new[] { true, false })
                    foreach (var name in new[] { null, "", "  " })
                    {
                        var fallback = IconResolver.Fallback(size, isDark);
                        Assert.NotNull(fallback);
                        Assert.Same(fallback, IconResolver.Resolve(name, size, isDark, dir));
                    }

            Assert.NotSame(IconResolver.Fallback(32, true), IconResolver.Fallback(32, false));
            Assert.NotSame(IconResolver.Fallback(16, true), IconResolver.Fallback(32, true));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // TASK-345: a declared icon whose file is missing shows the fallback and says which file it looked for, once.
    [StaFact]
    public void Resolve_MissingFile_ReturnsTheFallback_AndWarnsOnce_NamingTheFile()
    {
        LogCapture.Install();
        var dir = CreateModuleIconDir();
        try
        {
            var first = IconResolver.Resolve("does-not-exist", 32, true, dir);
            var again = IconResolver.Resolve("does-not-exist", 32, true, dir);

            Assert.Same(IconResolver.Fallback(32, true), first);
            Assert.Same(first, again);
            var logged = Assert.Single(LogCapture.Matching("FilePath", Path.Combine(dir, "does-not-exist_32_D.png")));
            Assert.Equal(Serilog.Events.LogEventLevel.Warning, logged.Level);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // TASK-357: a file that exists but is not a PNG (corrupt, or empty) shows the fallback and says so, once per file.
    [StaTheory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0x6E, 0x6F, 0x74, 0x20, 0x61, 0x20, 0x70, 0x6E, 0x67 })]
    public void Resolve_AFileThatIsNotAPng_ReturnsTheFallback_AndWarnsOnce_NamingTheFile(byte[] content)
    {
        LogCapture.Install();
        var dir = CreateModuleIconDir();
        try
        {
            var path = Path.Combine(dir, "broken_32_D.png");
            File.WriteAllBytes(path, content);

            var first = IconResolver.Resolve("broken", 32, true, dir);
            var again = IconResolver.Resolve("broken", 32, true, dir);

            Assert.Same(IconResolver.Fallback(32, true), first);
            Assert.Same(first, again);
            var logged = Assert.Single(LogCapture.Matching("FilePath", path));
            Assert.Equal(Serilog.Events.LogEventLevel.Warning, logged.Level);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // TASK-357: like a missing file, a file that is not a PNG is never cached as a miss (icons.md), so once fixed it shows
    // at the next resolve; a reload (ClearModuleCache) reports a still-broken one again in its own log.
    [StaFact]
    public void Resolve_AFileThatIsNotAPng_ShowsOnceFixed_AndAReloadReportsItAgain()
    {
        LogCapture.Install();
        var dir = CreateModuleIconDir();
        try
        {
            var path = Path.Combine(dir, "broken_16_L.png");
            File.WriteAllBytes(path, [1, 2, 3]);
            IconResolver.Resolve("broken", 16, false, dir);
            IconResolver.ClearModuleCache(dir);
            IconResolver.Resolve("broken", 16, false, dir);
            Assert.Equal(2, LogCapture.Matching("FilePath", path).Count);

            File.WriteAllBytes(path, OnePixelPng);
            Assert.NotSame(IconResolver.Fallback(16, false), IconResolver.Resolve("broken", 16, false, dir));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // TASK-357 (O2): a size no caller passes today still gets the mark of its theme.
    [StaFact]
    public void Fallback_ForAnUnexpectedSize_FollowsTheTheme()
    {
        Assert.Same(IconResolver.Fallback(32, true), IconResolver.Fallback(24, true));
        Assert.Same(IconResolver.Fallback(32, false), IconResolver.Fallback(24, false));
    }

    // TASK-345: a reload clears the module's cache, and its still-missing files are reported again in that reload's log.
    [StaFact]
    public void ClearModuleCache_ReportsAStillMissingFileAgain()
    {
        LogCapture.Install();
        var dir = CreateModuleIconDir();
        try
        {
            IconResolver.Resolve("does-not-exist", 16, false, dir);
            IconResolver.ClearModuleCache(dir);
            IconResolver.Resolve("does-not-exist", 16, false, dir);

            Assert.Equal(2, LogCapture.Matching("FilePath", Path.Combine(dir, "does-not-exist_16_L.png")).Count);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // TASK-345: the warnings are cleared by the same key as the bitmaps, so any directory string the cache clears by
    // (here with forward slashes) also re-arms its missing-file warnings.
    [StaFact]
    public void ClearModuleCache_ReArmsTheWarnings_ForTheDirectoryStringItCachesBy()
    {
        LogCapture.Install();
        var dir = CreateModuleIconDir();
        var slashed = dir.Replace('\\', '/');
        try
        {
            IconResolver.Resolve("does-not-exist", 16, false, slashed);
            IconResolver.ClearModuleCache(slashed);
            IconResolver.Resolve("does-not-exist", 16, false, slashed);

            Assert.Equal(2, LogCapture.Matching("FilePath", Path.Combine(slashed, "does-not-exist_16_L.png")).Count);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // AC #4b — a placeholder fallback is never cached: once the real file appears, it is picked up.
    [StaFact]
    public void Resolve_MissingThenFileAppears_ReturnsRealIconNotStalePlaceholder()
    {
        var dir = CreateModuleIconDir();
        try
        {
            var placeholder = IconResolver.Resolve("foo", 32, true, dir);

            WriteIcon(dir, "foo", 32, true);

            var resolved = IconResolver.Resolve("foo", 32, true, dir);

            Assert.NotSame(placeholder, resolved);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // AC #4c — traversal/path-separator guard is unchanged: still returns the placeholder.
    [StaFact]
    public void Resolve_NameWithPathSeparator_ReturnsPlaceholder()
    {
        var dir = CreateModuleIconDir();
        try
        {
            var image = IconResolver.Resolve("../foo", 32, true, dir);

            Assert.NotNull(image);
            Assert.True(image!.IsFrozen);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // Eviction — ClearModuleCache forces a fresh disk read on the next resolve, so a
    // hot-reloaded icon edit is observed rather than serving the stale cached bitmap.
    [StaFact]
    public void ClearModuleCache_ForcesFreshResolveOnNextCall()
    {
        var dir = CreateModuleIconDir();
        try
        {
            WriteIcon(dir, "foo", 32, true);
            var first = IconResolver.Resolve("foo", 32, true, dir);

            IconResolver.ClearModuleCache(dir);

            // Re-write the icon (simulates a hot-reloaded edit) and resolve again.
            WriteIcon(dir, "foo", 32, true);
            var second = IconResolver.Resolve("foo", 32, true, dir);

            Assert.NotSame(first, second);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    // ResolveCore — embedded Core resources are cached and reused the same way.
    [StaFact]
    public void ResolveCore_CalledTwice_ReturnsSameCachedInstance()
    {
        var first = IconResolver.ResolveCore("console", 32, true);
        var second = IconResolver.ResolveCore("console", 32, true);

        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.True(first!.IsFrozen);
    }
}
