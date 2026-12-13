using System;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;
using Serilog;

namespace RadKit.Revit.Core.Icons;

/// <summary>
/// Resolves an icon name + size + theme to a frozen BitmapImage.
/// Falls back to an embedded placeholder PNG when the module icon file is missing.
/// Phase 4 — file-based icons only; custom path prefix support deferred to future phase.
/// Resolved bitmaps are cached (TASK-037) — see .claude/rules/icons.md for the cache design.
/// </summary>
internal static class IconResolver
{
    // Placeholders loaded once at startup from embedded Core resources.
    // These are the fallback shown when a module's icon file is missing.
    // Static initialiser — class loaded on first use.
    private static readonly BitmapImage? _placeholder16D = LoadEmbeddedPlaceholder("placeholder_16_D.png");
    private static readonly BitmapImage? _placeholder16L = LoadEmbeddedPlaceholder("placeholder_16_L.png");
    private static readonly BitmapImage? _placeholder32D = LoadEmbeddedPlaceholder("placeholder_32_D.png");
    private static readonly BitmapImage? _placeholder32L = LoadEmbeddedPlaceholder("placeholder_32_L.png");

    // TASK-037: resolved-icon cache, keyed by (dir|)name|size|variant. Only successful loads are
    // cached — misses keep falling through to the static placeholders so a file added later in a
    // dev session is still picked up. _moduleCache is evicted per-directory via ClearModuleCache
    // (called from ThemeManager.ClearModule on hot-reload); _coreCache never is — embedded Core
    // resources cannot change at runtime.
    private static readonly ConcurrentDictionary<string, BitmapImage> _moduleCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, BitmapImage> _coreCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Test-only: clears BOTH process-wide caches so <c>IconResolverTests</c> are order-independent
    /// (TASK-075, QC-22). Never called in production — module eviction goes through
    /// <see cref="ClearModuleCache"/> and the core cache is deliberately never evicted at runtime.
    /// </summary>
    internal static void ResetCachesForTests()
    {
        _moduleCache.Clear();
        _coreCache.Clear();
    }

    /// <summary>
    /// Resolves a Core embedded icon by the standard resource-name convention:
    /// RadKit.Revit.Core.Resources.{iconName}_{size}_{D|L}.png.
    /// Mirrors <see cref="Resolve"/> but reads from this assembly's manifest resources
    /// rather than an on-disk module directory.
    /// Falls back to the embedded placeholder. Never throws.
    /// </summary>
    public static BitmapImage? ResolveCore(string iconName, int size, bool isDark)
    {
        var variant = isDark ? "D" : "L";
        var cacheKey = $"{iconName.ToLowerInvariant()}|{size}|{variant}";

        if (_coreCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var resourceName = $"RadKit.Revit.Core.Resources.{iconName.ToLowerInvariant()}_{size}_{variant}.png";
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
                var bmp = LoadFromStream(stream);
                if (bmp is not null) return _coreCache[cacheKey] = bmp;
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "IconResolver: failed to load embedded Core icon {ResourceName}", resourceName);
        }
        return GetPlaceholder(size, isDark);
    }

    /// <summary>
    /// Resolves an icon to a BitmapImage.
    /// Looks for {iconName}_{size}_{D|L}.png in moduleIconDir.
    /// Falls back to embedded placeholder on any failure.
    /// Never throws — missing icons are non-fatal (ribbon button shows without icon).
    /// </summary>
    public static BitmapImage? Resolve(string iconName, int size, bool isDark, string moduleIconDir)
    {
        // Reject path separators / traversal in the icon name so it cannot read outside moduleIconDir.
        if (iconName != Path.GetFileName(iconName))
            return GetPlaceholder(size, isDark);

        var variant = isDark ? "D" : "L";
        var cacheKey = $"{moduleIconDir.ToLowerInvariant()}|{iconName.ToLowerInvariant()}|{size}|{variant}";

        if (_moduleCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var fileName = $"{iconName.ToLowerInvariant()}_{size}_{variant}.png";
        var fullPath = Path.Combine(moduleIconDir, fileName);

        if (File.Exists(fullPath))
        {
            try
            {
                using var stream = File.OpenRead(fullPath);
                var bmp = LoadFromStream(stream);
                if (bmp is not null) return _moduleCache[cacheKey] = bmp;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "IconResolver: failed to load icon {FilePath}", fullPath);
            }
        }

        // Fallback: embedded placeholder — always available, never null if csproj is correct
        return GetPlaceholder(size, isDark);
    }

    /// <summary>
    /// Evicts all cached bitmaps for a module's icon directory.
    /// Call before re-resolving that module's icons from disk (hot-reload) so an edited PNG is
    /// picked up rather than serving a stale cached frozen BitmapImage.
    /// Call from ThemeManager.ClearModule, which already runs at both reload call sites
    /// before buttons are re-resolved — keeps cache invalidation in lockstep with tracking.
    /// </summary>
    public static void ClearModuleCache(string moduleIconDir)
    {
        var prefix = $"{moduleIconDir.ToLowerInvariant()}|";
        foreach (var key in _moduleCache.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                _moduleCache.TryRemove(key, out _);
        }
    }

    private static BitmapImage? GetPlaceholder(int size, bool isDark) => (size, isDark) switch
    {
        (16, true) => _placeholder16D,
        (16, false) => _placeholder16L,
        (32, true) => _placeholder32D,
        (32, false) => _placeholder32L,
        _ => _placeholder32D, // safe default for unexpected sizes
    };

    private static BitmapImage? LoadEmbeddedPlaceholder(string resourceFileName)
    {
        // Embedded resource name convention: "RadKit.Revit.Core.Resources.{filename}"
        // This matches the EmbeddedResource Include="Resources\{filename}" in the csproj.
        var resourceName = $"RadKit.Revit.Core.Resources.{resourceFileName}";
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                Log.Warning("IconResolver: embedded resource {ResourceName} not found", resourceName);
                return null;
            }
            return LoadFromStream(stream);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "IconResolver: failed to load embedded placeholder {ResourceName}", resourceName);
            return null;
        }
    }

    /// <summary>
    /// Loads a BitmapImage from a stream using the established BeginInit/EndInit/Freeze pattern.
    /// CacheOption.OnLoad is required — ensures the stream can be closed after EndInit.
    /// Freeze() is required — makes the BitmapImage cross-thread safe for Revit's ribbon.
    /// Pattern source: App.cs::LoadEmbeddedIcon.
    /// </summary>
    private static BitmapImage? LoadFromStream(Stream stream)
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze(); // REQUIRED: cross-thread safe for Revit ribbon
            return image;
        }
        catch
        {
            return null; // Missing icon is not fatal — ribbon button shows without icon
        }
    }
}
