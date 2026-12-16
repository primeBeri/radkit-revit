using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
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

    /// <summary>
    /// Changes the persisted set in one read-change-write that no other change can interleave with (TASK-301): two Revit
    /// sessions of one year may change it at once. Returns false, with a warning logged and nothing written, when the set
    /// cannot be read, locked or written. Never throws.
    /// </summary>
    bool Change(Action<HashSet<Guid>> change);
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
    public bool Change(Action<HashSet<Guid>> change) => DisabledModulesStore.Change(_path, change);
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
    public bool Change(Action<HashSet<Guid>> change)
    {
        change(_disabled);
        return true;
    }
}

/// <summary>
/// Persists the set of explicitly disabled module GUIDs across Revit sessions.
/// File: %APPDATA%\RadKit\Revit\{year}\disabled-modules.txt — one lower-case GUID per line
/// (year-scoped since MV-03/TASK-081; see <see cref="FileDisabledModulesStore"/>).
/// Always reads fresh from disk; no in-memory cache (load is cheap, avoids stale state).
/// The explicit-path overloads exist for the QC-19 characterisation tests
/// (<c>DisabledModulesStoreTests</c>) — production code goes through
/// <see cref="FileDisabledModulesStore"/>, which changes the file only through <see cref="Change"/> (TASK-301).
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

    /// <summary>Writes the whole set, replacing the file (test seeding: production code changes it through
    /// <see cref="Change"/>, which also takes the lock).</summary>
    public static void Save(HashSet<Guid> guids, string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            WriteAtomically(path, guids);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not save disabled modules list to {Path}", path);
        }
    }

    /// <summary>How long <see cref="Change"/> waits for another session's change to finish.</summary>
    internal static readonly TimeSpan DefaultLockWait = TimeSpan.FromSeconds(5);

    /// <summary>The lock file beside the list. It exists only while a change holds it.</summary>
    internal static string LockPathFor(string path) => path + ".lock";

    /// <summary>
    /// One read-change-write of the list at <paramref name="path"/>, under its lock file (TASK-301). A missing list is
    /// read as empty; a list that cannot be read is left as it is and the change is not made, since saving what was read
    /// would wipe every disable. Returns whether the change was written. Never throws.
    /// </summary>
    /// <param name="readLines">A test seam for the read; <see cref="File.ReadAllLines(string)"/> by default.</param>
    internal static bool Change(string path, Action<HashSet<Guid>> change, TimeSpan? wait = null,
        Func<string, string[]>? readLines = null)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var held = TakeLock(LockPathFor(path), wait ?? DefaultLockWait);
            if (held is null)
            {
                Log.Warning("The disabled-modules list {Path} was not changed: another Revit session held it for over {Seconds} s",
                    path, (wait ?? DefaultLockWait).TotalSeconds);
                return false;
            }

            var set = new HashSet<Guid>();
            if (File.Exists(path))
            {
                foreach (var line in (readLines ?? File.ReadAllLines)(path))
                {
                    if (Guid.TryParse(line.Trim(), out var guid))
                        set.Add(guid);
                }
            }

            change(set);
            WriteAtomically(path, set);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "The disabled-modules list {Path} was not changed: it could not be read or written", path);
            return false;
        }
    }

    // Opened with FileShare.None by one change at a time, in this process or another; deleted when that change closes it.
    // Null when it stays taken for longer than the wait.
    private static FileStream? TakeLock(string lockPath, TimeSpan wait)
    {
        var deadline = DateTimeOffset.UtcNow + wait;
        while (true)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
            // A held lock is a sharing violation; one being deleted as its holder closes it can briefly deny access.
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (DateTimeOffset.UtcNow >= deadline)
                    return null;
                Thread.Sleep(25);
            }
        }
    }

    // A temporary file moved over the list, so an interrupted write never leaves it truncated. Unique, as another session
    // may be writing its own.
    private static void WriteAtomically(string path, HashSet<Guid> guids)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllLines(temporary, guids.Select(g => g.ToString("D")));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
