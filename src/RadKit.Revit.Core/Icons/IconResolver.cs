using System;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;
using Serilog;

namespace RadKit.Revit.Core.Icons;

/// <summary>
/// Resolves an icon name + size + theme to a frozen BitmapImage.
/// Falls back to the RAD·kit mark (<see cref="Fallback"/>) for a button with no icon or a missing icon file (TASK-345).
/// Phase 4 — file-based icons only; custom path prefix support deferred to future phase.
/// Resolved bitmaps are cached (TASK-037) — see .claude/rules/icons.md for the cache design.
/// </summary>
internal static class IconResolver
{
    // The fallback, the RAD·kit mark per size and theme (TASK-345): embedded in Core, drawn by the Icon Helper's mark
    // command; the resource names predate it. Static initialiser: loaded on first use.
    private static readonly BitmapImage? _mark16D = LoadEmbeddedMark("placeholder_16_D.png");
    private static readonly BitmapImage? _mark16L = LoadEmbeddedMark("placeholder_16_L.png");
    private static readonly BitmapImage? _mark32D = LoadEmbeddedMark("placeholder_32_D.png");
    private static readonly BitmapImage? _mark32L = LoadEmbeddedMark("placeholder_32_L.png");

    // TASK-037: resolved-icon cache, keyed by (dir|)name|size|variant. Only successful loads are
    // cached — misses keep falling through to the mark (Fallback) so a file added later in a
    // dev session is still picked up. _moduleCache is evicted per-directory via ClearModuleCache
    // (called from ThemeManager.ClearModule on hot-reload); _coreCache never is — embedded Core
    // resources cannot change at runtime.
    private static readonly ConcurrentDictionary<string, BitmapImage> _moduleCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, BitmapImage> _coreCache = new(StringComparer.OrdinalIgnoreCase);

    // TASK-345, TASK-357: the icon files already warned about (missing, or not a PNG), so a theme switch doesn't repeat the
    // warning. Keyed like
    // _moduleCache, dir|file, so ClearModuleCache re-arms them by the same prefix.
    private static readonly ConcurrentDictionary<string, byte> _warnedFiles = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Test-only: clears BOTH process-wide caches so <c>IconResolverTests</c> are order-independent
    /// (TASK-075, QC-22). Never called in production — module eviction goes through
    /// <see cref="ClearModuleCache"/> and the core cache is deliberately never evicted at runtime.
    /// </summary>
    internal static void ResetCachesForTests()
    {
        _moduleCache.Clear();
        _coreCache.Clear();
        _warnedFiles.Clear();
    }

    /// <summary>
    /// Resolves a Core embedded icon by the standard resource-name convention:
    /// RadKit.Revit.Core.Resources.{iconName}_{size}_{D|L}.png.
    /// Mirrors <see cref="Resolve"/> but reads from this assembly's manifest resources
    /// rather than an on-disk module directory.
    /// Falls back to <see cref="Fallback"/>, the mark. Never throws.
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
        return Fallback(size, isDark);
    }

    /// <summary>
    /// Resolves a module icon: {iconName}_{size}_{D|L}.png in moduleIconDir. A button with no icon (a null or blank
    /// name), a name that is not a plain file name, and a file that is missing or unreadable get <see cref="Fallback"/>,
    /// the RAD·kit mark; a missing file (TASK-345) or one that is not a PNG (TASK-357) is logged once, until the module's
    /// cache is cleared. Never throws.
    /// </summary>
    public static BitmapImage? Resolve(string? iconName, int size, bool isDark, string moduleIconDir)
    {
        if (string.IsNullOrWhiteSpace(iconName))
            return Fallback(size, isDark);

        // Reject path separators / traversal in the icon name so it cannot read outside moduleIconDir.
        if (iconName != Path.GetFileName(iconName))
            return Fallback(size, isDark);

        var variant = isDark ? "D" : "L";
        var cacheKey = $"{DirKey(moduleIconDir)}{iconName.ToLowerInvariant()}|{size}|{variant}";

        if (_moduleCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var fileName = $"{iconName.ToLowerInvariant()}_{size}_{variant}.png";
        var fullPath = Path.Combine(moduleIconDir, fileName);

        if (File.Exists(fullPath))
        {
            Exception? failure = null;
            try
            {
                using var stream = File.OpenRead(fullPath);
                if (LoadFromStream(stream) is { } bmp) return _moduleCache[cacheKey] = bmp;
            }
            catch (Exception ex)
            {
                failure = ex;
            }

            // Not a PNG (corrupt, empty) or unreadable (TASK-357): said once, until a reload clears the module's cache. Not
            // cached, as no miss is (icons.md): the file is read again at the next resolve, so a fixed one shows then.
            if (_warnedFiles.TryAdd(DirKey(moduleIconDir) + fileName, 0))
                Log.Warning(failure, "IconResolver: icon file {FilePath} could not be read as a PNG, so the button shows " +
                    "the RAD·kit mark", fullPath);
        }
        else if (_warnedFiles.TryAdd(DirKey(moduleIconDir) + fileName, 0))
        {
            Log.Warning("IconResolver: icon file {FilePath} is missing, so the button shows the RAD·kit mark", fullPath);
        }

        // Fallback: the embedded RAD·kit mark — always available, never null if csproj is correct
        return Fallback(size, isDark);
    }

    /// <summary>
    /// Evicts all cached bitmaps for a module's icon directory, and re-arms its missing-file warnings, so a reload reports
    /// a still-missing file again in its own log.
    /// Call before re-resolving that module's icons from disk (hot-reload) so an edited PNG is
    /// picked up rather than serving a stale cached frozen BitmapImage.
    /// Call from ThemeManager.ClearModule, which already runs at both reload call sites
    /// before buttons are re-resolved — keeps cache invalidation in lockstep with tracking.
    /// </summary>
    public static void ClearModuleCache(string moduleIconDir)
    {
        var prefix = DirKey(moduleIconDir);
        RemoveByPrefix(_moduleCache, prefix);
        RemoveByPrefix(_warnedFiles, prefix);
    }

    /// <summary>The key prefix of a module icon directory's entries in both <c>_moduleCache</c> and <c>_warnedFiles</c>:
    /// one helper, so <see cref="ClearModuleCache"/> always clears what the two maps hold.</summary>
    private static string DirKey(string moduleIconDir) => $"{moduleIconDir.ToLowerInvariant()}|";

    private static void RemoveByPrefix<T>(ConcurrentDictionary<string, T> entries, string prefix)
    {
        foreach (var key in entries.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                entries.TryRemove(key, out _);
        }
    }

    /// <summary>
    /// The image a button shows with no icon or a missing icon file: the RAD·kit mark for this size and theme, the heavy
    /// cut at 16 px (TASK-345). Null only if Core's embedded resources are missing.
    /// </summary>
    internal static BitmapImage? Fallback(int size, bool isDark) => (size, isDark) switch
    {
        (16, true) => _mark16D,
        (16, false) => _mark16L,
        (32, true) => _mark32D,
        (32, false) => _mark32L,
        _ => isDark ? _mark32D : _mark32L, // an unexpected size: the large mark of its theme (TASK-357)
    };

    private static BitmapImage? LoadEmbeddedMark(string resourceFileName)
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
            Log.Warning(ex, "IconResolver: failed to load the embedded mark {ResourceName}", resourceName);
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
            return null; // not fatal: the caller falls back to the mark
        }
    }
}
