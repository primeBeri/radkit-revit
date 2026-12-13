using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.Core.Updates;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>
/// Injection seam for the disabled-modules set (TASK-043) — mirrors the <see cref="IModuleActivator"/>
/// pattern: <see cref="ModuleLoader"/> takes it via an optional constructor parameter so a headless
/// test can supply a known disabled set without touching the real per-user file. Internal to Core
/// (reached from tests via the existing <c>InternalsVisibleTo</c>); not a module-facing SDK contract.
/// </summary>
internal interface IDisabledModulesStore
{
    /// <summary>Returns the persisted set of disabled module GUIDs.</summary>
    HashSet<Guid> Load();

    /// <summary>Persists the full set of disabled module GUIDs.</summary>
    void Save(HashSet<Guid> guids);
}

/// <summary>
/// Production <see cref="IDisabledModulesStore"/>: delegates to the static <see cref="DisabledModulesStore"/>. The
/// store file is <b>year-scoped</b> (%APPDATA%\RadKit\Revit\{year}\disabled-modules.txt, MV-03/TASK-081): module
/// sets, and so the sensible disable sets, differ per Revit year, and side-by-side hosts must not fight over one file.
/// Disabling a module in Revit 2026 does not disable it in Revit 2025 (docs/conventions/core-config.md). The
/// pre-MV-03 un-scoped file is never read (TASK-111). The explicit-path constructor exists for tests.
/// </summary>
internal sealed class FileDisabledModulesStore : IDisabledModulesStore
{
    private readonly string _path;

    public FileDisabledModulesStore(int revitYear)
        : this(DisabledModulesStore.DefaultPathFor(revitYear))
    {
    }

    internal FileDisabledModulesStore(string path) => _path = path;

    /// <inheritdoc />
    public HashSet<Guid> Load() => DisabledModulesStore.Load(_path);

    /// <inheritdoc />
    public void Save(HashSet<Guid> guids) => DisabledModulesStore.Save(guids, _path);
}

/// <summary>
/// The store a <see cref="ModuleLoader"/> with no Revit year uses: it keeps disables for the loader's lifetime and touches
/// no file. App always passes the running year, so only a test's bare <c>new ModuleLoader()</c> gets it, and such a
/// test cannot read or change the developer's real store (TASK-111).
/// </summary>
internal sealed class SessionDisabledModulesStore : IDisabledModulesStore
{
    private HashSet<Guid> _disabled = [];

    /// <inheritdoc />
    public HashSet<Guid> Load() => [.. _disabled];

    /// <inheritdoc />
    public void Save(HashSet<Guid> guids) => _disabled = [.. guids];
}

/// <summary>
/// Persists the set of explicitly disabled module GUIDs across Revit sessions.
/// File: %APPDATA%\RadKit\Revit\{year}\disabled-modules.txt — one lower-case GUID per line
/// (year-scoped since MV-03/TASK-081; see <see cref="FileDisabledModulesStore"/>).
/// Always reads fresh from disk; no in-memory cache (load is cheap, avoids stale state).
/// The explicit-path overloads exist for the QC-19 characterisation tests
/// (<c>DisabledModulesStoreTests</c>) — production code goes through
/// <see cref="FileDisabledModulesStore"/>.
/// </summary>
internal static class DisabledModulesStore
{
    /// <summary>The year-scoped store path.</summary>
    internal static string DefaultPathFor(int revitYear) => new RadKitPaths(revitYear).DisabledModulesFile!;

    public static HashSet<Guid> Load(string path)
    {
        var set = new HashSet<Guid>();
        if (!File.Exists(path))
            return set;

        try
        {
            foreach (var line in File.ReadAllLines(path))
            {
                var trimmed = line.Trim();
                if (Guid.TryParse(trimmed, out var guid))
                    set.Add(guid);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not read disabled modules list from {Path} — treating all as enabled", path);
        }

        return set;
    }

    public static void Save(HashSet<Guid> guids, string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllLines(path, guids.Select(g => g.ToString("D")));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not save disabled modules list to {Path}", path);
        }
    }
}
