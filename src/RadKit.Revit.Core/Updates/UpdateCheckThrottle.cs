using System;
using System.Globalization;
using System.IO;
using Serilog;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// Keeps the automatic startup check to at most one real check per interval (default 6 h —
/// a V1 constant, not a config knob; docs/decisions/2026-07-05-update-sources-model.md §3),
/// via a timestamp stamp file in the update-cache directory. Any unreadable state fails OPEN
/// (check again) — a broken stamp must never suppress update checks. Time is injected for
/// headless testability.
/// </summary>
internal sealed class UpdateCheckThrottle
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromHours(6);

    private readonly string _stampFilePath;
    private readonly TimeSpan _interval;

    /// <summary>The throttle the startup check and Update Modules share, in the year's update cache.</summary>
    public static UpdateCheckThrottle InCacheDirectory(string cacheDirectory)
        => new(Path.Combine(cacheDirectory, "last-check.stamp"));

    public UpdateCheckThrottle(string stampFilePath, TimeSpan? interval = null)
    {
        _stampFilePath = stampFilePath;
        _interval = interval ?? DefaultInterval;
    }

    private string RecheckMarkerPath => _stampFilePath + ".recheck";

    /// <summary>
    /// True when no successful check has been recorded within the interval, or the last check asked for one at
    /// the next start (<see cref="RequestCheckAtNextStart"/>).
    /// </summary>
    public bool ShouldCheck(DateTimeOffset now)
    {
        try
        {
            if (File.Exists(RecheckMarkerPath) || !File.Exists(_stampFilePath))
                return true;
            if (!DateTimeOffset.TryParse(
                    File.ReadAllText(_stampFilePath).Trim(), CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var lastChecked))
                return true;
            return now - lastChecked >= _interval;
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Update-check stamp unreadable — checking anyway");
            return true;
        }
    }

    /// <summary>Records a successful check. Best-effort — a write failure only means an extra check later.</summary>
    public void MarkChecked(DateTimeOffset now)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_stampFilePath)!);
            File.WriteAllText(_stampFilePath, now.ToString("O", CultureInfo.InvariantCulture));
            File.Delete(RecheckMarkerPath);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Could not write update-check stamp");
        }
    }

    /// <summary>
    /// Makes the next start check whatever the interval says, until a check is marked (TASK-159 AC#3: a module
    /// waits for the staged Core). Best-effort: a write failure only means the throttle applies as usual.
    /// </summary>
    public void RequestCheckAtNextStart()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_stampFilePath)!);
            File.WriteAllText(RecheckMarkerPath, string.Empty);
        }
        catch (Exception ex)
        {
            Log.Debug(ex, "Could not write the update-check recheck marker");
        }
    }
}
