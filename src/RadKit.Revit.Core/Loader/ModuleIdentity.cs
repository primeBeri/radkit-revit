using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadKit.Revit.SDK;

namespace RadKit.Revit.Core.Loader;

/// <summary>What Install from file does with a module (TASK-168).</summary>
internal enum InstallKind
{
    /// <summary>Neither its GUID nor its id is installed: staged, and installed at the next start.</summary>
    New,

    /// <summary>The same module (GUID and id) is installed: the update path.</summary>
    Update,

    /// <summary>Its identity clashes with an installed module, or its folder is taken.</summary>
    Refused,

    /// <summary>Its folder holds a module whose module.huml did not read (<see cref="InstallVerdict.Installed"/>, with no
    /// manifest): installed like <see cref="New"/>, replacing it, once the user confirms (TASK-105 AC#7).</summary>
    Repair,
}

/// <summary>The verdict of <see cref="ModuleIdentity.ClassifyInstall"/>.</summary>
internal sealed record InstallVerdict(InstallKind Kind, ModuleRecordState? Installed = null, string? Refusal = null);

/// <summary>
/// The module identity rule (TASK-179, N-23; shared with "Install from file", TASK-168 / N-13). A GUID belongs to
/// one id and one folder, and an id belongs to one GUID. Scan and install decide through <see cref="FindOwner"/>, so
/// they cannot disagree; each words its own message. Revit-free, so the rule is tested headlessly.
/// </summary>
internal static class ModuleIdentity
{
    /// <summary>
    /// The earlier module that already owns <paramref name="candidate"/>'s GUID (<c>ByGuid</c>) or, failing that, its
    /// id; null when neither is owned. <paramref name="earlier"/> is in scan order: the first folder to claim a GUID or
    /// id owns it, and a folder that was itself a duplicate owns nothing. Empty GUIDs and ids are left to manifest
    /// validation.
    /// </summary>
    public static (ModuleRecordState Owner, bool ByGuid)? FindOwner(ModuleManifest candidate, IEnumerable<ModuleRecordState> earlier)
    {
        var byGuid = new Dictionary<Guid, ModuleRecordState>();
        var byId = new Dictionary<string, ModuleRecordState>(StringComparer.OrdinalIgnoreCase);
        foreach (var record in earlier)
        {
            var manifest = record.Manifest;
            if (manifest is null || manifest.Guid == Guid.Empty || string.IsNullOrEmpty(manifest.Id))
                continue;
            if (byGuid.ContainsKey(manifest.Guid) || byId.ContainsKey(manifest.Id))
                continue; // a duplicate itself: it owns nothing
            byGuid[manifest.Guid] = record;
            byId[manifest.Id] = record;
        }

        if (candidate.Guid != Guid.Empty && byGuid.TryGetValue(candidate.Guid, out var guidOwner))
            return (guidOwner, true);
        if (!string.IsNullOrEmpty(candidate.Id) && byId.TryGetValue(candidate.Id, out var idOwner))
            return (idOwner, false);
        return null;
    }

    /// <summary>Why <paramref name="candidate"/> may not load beside <paramref name="earlier"/> at scan, or null when it may.</summary>
    public static string? FindConflict(ModuleManifest candidate, IEnumerable<ModuleRecordState> earlier)
    {
        if (FindOwner(candidate, earlier) is not var (owner, byGuid))
            return null;
        return byGuid
            ? $"Duplicate module: GUID {candidate.Guid} already belongs to '{owner.Manifest!.Id}' in '{owner.DirectoryPath}'. " +
              "Remove one of the two folders."
            : $"Duplicate module: id '{candidate.Id}' already belongs to the module in '{owner.DirectoryPath}' " +
              $"(GUID {owner.Manifest!.Guid}), but this folder declares GUID {candidate.Guid}. Remove one of the two folders.";
    }

    /// <summary>
    /// What Install from file does with <paramref name="candidate"/> (TASK-168 AC#3, AC#4): an update when the module
    /// that owns its GUID has its id too; refused, naming both, when its GUID or its id belongs to another module, or
    /// when a new module's folder (<c>Modules\{id}</c>) holds another installed module; otherwise new (which also
    /// reinstalls a module whose module.huml no longer reads). <paramref name="candidate"/> has
    /// passed <c>Validate</c>, so its id is path-safe.
    /// </summary>
    public static InstallVerdict ClassifyInstall(
        ModuleManifest candidate, IReadOnlyList<ModuleRecordState> installed, string modulesDirectory)
    {
        if (FindOwner(candidate, installed) is var (owner, byGuid))
        {
            var ownerManifest = owner.Manifest!;
            if (byGuid && string.Equals(ownerManifest.Id, candidate.Id, StringComparison.OrdinalIgnoreCase))
                return new InstallVerdict(InstallKind.Update, owner);
            return new InstallVerdict(InstallKind.Refused, Refusal: byGuid
                ? $"'{candidate.Id}' cannot be installed: its GUID {candidate.Guid} belongs to the installed module " +
                  $"'{ownerManifest.Id}' in '{owner.DirectoryPath}'. A module keeps its GUID and id; if this is a version of " +
                  $"'{ownerManifest.Id}', its id must be '{ownerManifest.Id}'."
                : $"'{candidate.Id}' (GUID {candidate.Guid}) cannot be installed: the id '{candidate.Id}' belongs to the " +
                  $"installed module with GUID {ownerManifest.Guid} in '{owner.DirectoryPath}'. Two modules cannot share an id.");
        }

        string folder;
        try
        {
            folder = PathContainment.ResolveContained(modulesDirectory, candidate.Id, "module install directory");
        }
        catch (Exception ex)
        {
            return new InstallVerdict(InstallKind.Refused, Refusal: $"'{candidate.Id}' cannot be installed: {ex.Message}");
        }
        // The folder may hold another module, under another id: never replace it. A folder whose module did not read
        // (a record with no manifest: its module.huml broken since start-up) is what this zip repairs; the start-up apply
        // keeps it as the backup. A folder no record holds appeared since the scan, or is not a module: left alone.
        if (!Directory.Exists(folder))
            return new InstallVerdict(InstallKind.New);
        var holder = installed.FirstOrDefault(r =>
            string.Equals(Path.GetFullPath(r.DirectoryPath).TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
        if (holder is not null && holder.Manifest is null)
            return new InstallVerdict(InstallKind.Repair, holder);
        var holds = holder?.Manifest is { } held ? $" holds '{held.Id}'" : " already exists";
        return new InstallVerdict(InstallKind.Refused, Refusal:
            $"'{candidate.Id}' cannot be installed: its folder '{folder}'{holds}. Remove or rename that folder first.");
    }
}
