using System;
using Material.Icons;
using RadKit.Revit.Core.Loader;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// One Module Management row, without WPF (TASK-168 AC#7): what the row says and which actions it offers. The dialog
/// draws it; row actions added later (Install from file, Update, Remove) decide here, so headless tests cover them.
/// Names no <c>System.Windows</c> type: it must stay loadable in the headless test process.
/// </summary>
internal sealed record ModuleRowModel
{
    /// <summary>The module's GUID; <see cref="Guid.Empty"/> when its manifest never parsed (no action then).</summary>
    public required Guid Guid { get; init; }

    /// <summary>"Name version", or "(parse error)" when no manifest was ever read.</summary>
    public required string Title { get; init; }

    public required ModuleState State { get; init; }

    public string StateText => State.ToString();

    /// <summary>Why the module is in Error; null otherwise.</summary>
    public string? FailureReason { get; init; }

    /// <summary>How to repair a module whose module.huml no longer parses; null otherwise.</summary>
    public string? RepairHint { get; init; }

    public required string DirectoryPath { get; init; }

    /// <summary>The record's notes, one per line: a refused tab or panel (TASK-214), a copy that did not unload (TASK-105);
    /// null when it has none.</summary>
    public string? Notes { get; init; }

    /// <summary>Reload for an Active module; Retry for one in Error that a reload would retry (TASK-105).</summary>
    public bool CanReload { get; init; }

    /// <summary>"Retry" for a module in Error, "Reload" otherwise.</summary>
    public string ReloadLabel => State == ModuleState.Error ? "Retry" : "Reload";

    /// <summary>The button's tooltip and accessible description: its action first, as the button shows only an icon (TASK-347).</summary>
    public string ReloadTooltip => State == ModuleState.Error
        ? "Retry: load this module again, after fixing what its error names"
        : "Reload: unload this module and load it again";

    /// <summary>Retry's icon differs from Reload's, so the state reads without the tooltip (TASK-347).</summary>
    public MaterialIconKind ReloadIcon => State == ModuleState.Error ? MaterialIconKind.Restart : MaterialIconKind.Refresh;

    /// <summary>Disable or Enable, per <see cref="ToggleLabel"/>.</summary>
    public bool CanToggle { get; init; }

    public required string ToggleLabel { get; init; }

    public string ToggleTooltip => ToggleLabel == "Enable"
        ? "Enable: load this module again, now and at each start"
        : "Disable: keep this module unloaded, across restarts, until you enable it";

    /// <summary>Play: Enable plays the module, and Disable shows the same glyph struck through (<see cref="ToggleIconStruck"/>),
    /// the owner's choice (TASK-366).</summary>
    public MaterialIconKind ToggleIcon => MaterialIconKind.Play;

    /// <summary>Whether <see cref="ToggleIcon"/> is drawn struck through: Disable's. Material.Icons has no struck play glyph,
    /// so the dialog draws the slash (<c>DialogChrome.SetIcon</c>).</summary>
    public bool ToggleIconStruck => ToggleLabel != "Enable";

    public bool CanOpen => true;

    /// <summary>"Update available x.y.z" when the latest check offered a version above the installed one; null otherwise.</summary>
    public string? UpdateText { get; init; }

    public bool CanUpdate => UpdateText is not null;

    /// <summary>The version an update would install, when <see cref="CanUpdate"/>; null otherwise.</summary>
    public string? OfferedVersion { get; init; }

    /// <summary>Update's tooltip, naming the version: "Update to 1.3.0: …" (TASK-347); null when there is no update.</summary>
    public string? UpdateTooltip => CanUpdate ? $"Update to {OfferedVersion}: open Updates with only this module checked" : null;

    /// <summary>Remove (TASK-171): every row, whatever its state; the row's own folder is removed.</summary>
    public bool CanRemove { get; init; }

    /// <summary>The row for <paramref name="record"/>, with the version the latest update check offered for it.
    /// <paramref name="ownsGuid"/>: no other record has its GUID (a duplicate copy is never retried, TASK-179).</summary>
    public static ModuleRowModel From(ModuleRecordState record, string? offeredVersion, bool ownsGuid)
    {
        var manifest = record.Manifest;
        var known = manifest is not null && manifest.Guid != Guid.Empty;
        // A copy in Error that shares its GUID (TASK-179) acts on nothing by GUID: that would reach the owner (TASK-300).
        var updatable = known && IsAbove(offeredVersion, manifest!.Version) && (record.State != ModuleState.Error || ownsGuid);
        // A retry acts by the record's GUID when it owns it, and by its folder when it has none (TASK-304); a duplicate copy
        // is never retried (TASK-179).
        var canReload = record.State == ModuleState.Active
            ? known
            : (ownsGuid || !known) && Loader.ErrorRecovery.CanRetry(record);
        return new ModuleRowModel
        {
            Guid = manifest?.Guid ?? Guid.Empty,
            // No manifest and no parse failure: a retry refused as a duplicate (TASK-304), named by its folder.
            Title = $"{manifest?.Name ?? (record.ManifestParseFailed ? "(parse error)" : record.IdOrFolder)} {manifest?.Version ?? string.Empty}".Trim(),
            State = record.State,
            // A record that waits for a restart says why beside its error, which alone would read "fix and retry".
            FailureReason = record.State != ModuleState.Error ? null
                : record.RestartRequiredReason is { } restart ? $"{record.ErrorMessage} {restart}".Trim()
                : record.ErrorMessage,
            Notes = record.Notes.Count > 0 ? string.Join("\n", record.Notes) : null,
            RepairHint = !record.ManifestParseFailed ? null
                : canReload ? "Its module.huml no longer parses. Fix it, then press Retry."
                : "Its module.huml no longer parses. Fix it, or reinstall the module with Add › Add from zip file…",
            DirectoryPath = record.DirectoryPath,
            CanReload = canReload,
            // An Error module can be disabled for good (TASK-290), but only from the row that owns its GUID: DisableModule
            // finds its module by GUID, so a duplicate copy's row would disable the owner.
            CanToggle = known && (record.State != ModuleState.Error || ownsGuid),
            ToggleLabel = record.State == ModuleState.Disabled ? "Enable" : "Disable",
            CanRemove = true, // by its folder: a module whose manifest never parsed is removable too (TASK-171 AC#1)
            UpdateText = updatable ? $"Update available {offeredVersion}" : null,
            OfferedVersion = updatable ? offeredVersion : null,
        };
    }

    /// <summary>
    /// The indices of the rows that show the module <paramref name="guid"/>, each drawn from its own record
    /// (<paramref name="rowRecords"/>, in row order). Two with a duplicate folder (TASK-179), so a change to the GUID
    /// redraws both, each from its own folder's record (TASK-300). None for <see cref="Guid.Empty"/>.
    /// </summary>
    public static IEnumerable<int> RowsShowing(IReadOnlyList<ModuleRecordState> rowRecords, Guid guid) =>
        guid == Guid.Empty ? [] : Enumerable.Range(0, rowRecords.Count).Where(i => rowRecords[i].Manifest?.Guid == guid);

    /// <summary>Whether <paramref name="offered"/> is a version above <paramref name="installed"/>: an offer kept from an
    /// earlier check is stale once that version (or a later one) is installed.</summary>
    private static bool IsAbove(string? offered, string? installed)
    {
        if (!Versioning.SemVersion.TryParse(offered, out var offeredVersion) || offeredVersion is null)
            return false;
        return !Versioning.SemVersion.TryParse(installed, out var installedVersion) || installedVersion is null
            || offeredVersion > installedVersion;
    }
}
