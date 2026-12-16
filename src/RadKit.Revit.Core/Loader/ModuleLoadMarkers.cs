using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Serilog;

namespace RadKit.Revit.Core.Loader;

/// <summary>The module call a load marker covers (TASK-178).</summary>
internal enum ModuleLoadPhase
{
    OnLoad,
    OnRevitStartup,
}

/// <summary>
/// A load marker left by a process that has ended: Revit stopped while the module's <see cref="Phase"/> was running.
/// <see cref="Phase"/>, <see cref="ModuleId"/> and <see cref="Version"/> are null when the marker could not be read.
/// </summary>
internal sealed record ModuleLoadMarker(Guid Guid, ModuleLoadPhase? Phase, string? ModuleId, string? Version, string Path);

/// <summary>
/// Injection seam for the crash-on-load markers (TASK-178), like <see cref="IDisabledModulesStore"/>: a test supplies
/// a folder and a liveness check. Never throws: a marker is diagnostics and must never fail a module's load.
/// </summary>
internal interface IModuleLoadMarkers
{
    /// <summary>Records that this process is about to run <paramref name="phase"/> of the module.</summary>
    void Enter(Guid guid, ModuleLoadPhase phase, string moduleId, string version);

    /// <summary>The call ended: removes this process's marker for the module. When it <paramref name="returned"/>, also
    /// removes those an ended process left for this <paramref name="version"/> (or for no readable version), which the
    /// return proves are no longer evidence. A call that threw, or another version's return, proves nothing about the
    /// rest: a start-up rollback may restore the version that crashed.</summary>
    void Leave(Guid guid, string version, bool returned);

    /// <summary>The markers whose process has ended: each names a module that was running when Revit stopped.</summary>
    IReadOnlyList<ModuleLoadMarker> ReadCrashed();
}

/// <summary>
/// The year's crash-on-load markers, <c>%LOCALAPPDATA%\RadKit\Revit\{year}\Loading\{guid:N}-{pid}</c> (TASK-178): local,
/// never roaming, because a process id means nothing on another machine. One file per process, because two Revits of
/// the same year load the same modules at once and must not remove each other's marker; one whose process is still
/// running (the same liveness rule as the shadow copies, TASK-172) is that other Revit's, not a crash. A plain-text state file, not configuration: <c>phase</c>, <c>id</c>, <c>version</c>,
/// <c>written</c> lines, written to a temporary name and renamed, so a reader never sees half a marker.
/// </summary>
internal sealed class ModuleLoadMarkers : IModuleLoadMarkers
{
    private readonly string _directory;
    private readonly Func<int, DateTime, bool> _processIsRunning;
    private readonly int _processId;

    public ModuleLoadMarkers(string directory, Func<int, DateTime, bool>? processIsRunning = null, int? processId = null)
    {
        _directory = directory;
        _processIsRunning = processIsRunning ?? ShadowCopyHelper.ProcessIsRunning;
        _processId = processId ?? Environment.ProcessId;
    }

    public void Enter(Guid guid, ModuleLoadPhase phase, string moduleId, string version)
    {
        var path = PathFor(guid, _processId);
        var tmp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(tmp,
                $"phase: {phase}\nid: {moduleId}\nversion: {version}\n" +
                $"written: {DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)}\n");
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not write the load marker for {ModuleId}: a crash in its {Phase} would go unnoticed",
                moduleId, phase);
            TryDelete(tmp);
        }
    }

    public void Leave(Guid guid, string version, bool returned)
    {
        TryDelete(PathFor(guid, _processId));
        if (!returned)
            return;
        foreach (var found in Enumerate().Where(m => m.Guid == guid && m.ProcessId != _processId))
        {
            if (!_processIsRunning(found.ProcessId, found.WrittenUtc)
                && Read(found) is { } marker && (marker.Version is null || marker.Version == version))
                TryDelete(marker.Path);
        }
    }

    public IReadOnlyList<ModuleLoadMarker> ReadCrashed() => Enumerate()
        .Where(m => !_processIsRunning(m.ProcessId, m.WrittenUtc))
        .Select(Read)
        .OfType<ModuleLoadMarker>()
        .ToList();

    private string PathFor(Guid guid, int processId) =>
        Path.Combine(_directory, $"{guid:N}-{processId.ToString(CultureInfo.InvariantCulture)}");

    private sealed record Found(Guid Guid, int ProcessId, string Path, DateTime WrittenUtc);

    /// <summary>Every file named <c>{guid:N}-{pid}</c>, with when it was written (its last write time).</summary>
    private IEnumerable<Found> Enumerate()
    {
        string[] files;
        try
        {
            if (!Directory.Exists(_directory))
                return [];
            files = Directory.GetFiles(_directory);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not read the load markers in {Directory}", _directory);
            return [];
        }

        var found = new List<Found>();
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var dash = name.IndexOf('-', StringComparison.Ordinal);
            if (dash != 32
                || !Guid.TryParseExact(name[..dash], "N", out var guid)
                || !int.TryParse(name[(dash + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var pid))
                continue; // a stray file, or a .tmp a crash left mid-write
            try
            {
                var written = File.GetLastWriteTimeUtc(file);
                if (written.Year > 1601) // 1601-01-01 is the time of a file that is gone since the listing
                    found.Add(new Found(guid, pid, file, written));
            }
            catch (Exception)
            {
                // unreadable times: treat as gone
            }
        }
        return found;
    }

    /// <summary>The marker, with null fields when it cannot be read; null when it is gone (another same-year Revit's
    /// call has returned since the listing), which is no crash.</summary>
    private static ModuleLoadMarker? Read(Found found)
    {
        ModuleLoadPhase? phase = null;
        string? id = null, version = null;
        try
        {
            foreach (var line in File.ReadAllLines(found.Path))
            {
                var colon = line.IndexOf(':', StringComparison.Ordinal);
                if (colon <= 0)
                    continue;
                var value = line[(colon + 1)..].Trim();
                switch (line[..colon].Trim())
                {
                    case "phase" when Enum.TryParse<ModuleLoadPhase>(value, out var p): phase = p; break;
                    case "id" when value.Length > 0: id = value; break;
                    case "version" when value.Length > 0: version = value; break;
                }
            }
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not read the load marker {Path}", found.Path);
        }
        return new ModuleLoadMarker(found.Guid, phase, id, version, found.Path);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Could not remove the load marker {Path}", path);
        }
    }
}

/// <summary>The markers of a loader with no Revit year (a test's bare loader): none written, none read.</summary>
internal sealed class NoModuleLoadMarkers : IModuleLoadMarkers
{
    public static readonly NoModuleLoadMarkers Instance = new();

    private NoModuleLoadMarkers() { }

    public void Enter(Guid guid, ModuleLoadPhase phase, string moduleId, string version) { }

    public void Leave(Guid guid, string version, bool returned) { }

    public IReadOnlyList<ModuleLoadMarker> ReadCrashed() => [];
}

/// <summary>The start-up notice for the modules kept out after a crash (TASK-178). Revit-free, headless-tested.</summary>
internal static class CrashMarkerReport
{
    public const string Title = "Modules kept out after Revit stopped";

    public static IReadOnlyList<string> Lines(IReadOnlyList<ModuleLoadMarker> keptOut)
    {
        var lines = keptOut.Select(m =>
            $"{Name(m)}: Revit stopped while {(m.Phase is { } phase ? $"its {phase} was running" : "it was loading")}, " +
            $"so it was not loaded (crash marker: {m.Path}).").ToList();
        if (lines.Count > 0)
            lines.Add("Use Modules › Reload all (RAD·kit tab, Core panel) to try again; until then it stays unloaded at every start.");
        return lines;
    }

    /// <summary>The Error text of a module kept out: its phase and the marker.</summary>
    public static string ErrorMessage(ModuleLoadMarker marker) =>
        $"Revit stopped while {(marker.Phase is { } phase ? $"its {phase} was running" : "it was loading")} " +
        $"(crash marker: {marker.Path}), so it was not loaded. Use Modules › Reload all (RAD·kit tab, Core panel) to try it " +
        "again.";

    private static string Name(ModuleLoadMarker marker) =>
        marker.ModuleId is { } id ? (marker.Version is { } v ? $"{id} {v}" : id) : $"Module {marker.Guid:D}";
}
