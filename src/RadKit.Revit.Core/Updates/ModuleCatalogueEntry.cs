using System;
using RadKit.Revit.Core.Versioning;

namespace RadKit.Revit.Core.Updates;

/// <summary>
/// One downloadable module version surfaced by an <see cref="IModuleSource"/> (UP-02, TASK-091).
/// Identity note (docs/decisions/2026-07-05-update-sources-model.md): entries match installed
/// modules by <see cref="Id"/> pre-download — GitHub assets cannot carry the GUID —
/// and the GUID is verified post-download before any swap. <see cref="Guid"/> is non-null only
/// when a sidecar supplied it (path sources). Revit-free; headless-tested.
/// </summary>
internal sealed record ModuleCatalogueEntry
{
    /// <summary>Module id from the asset name — the pre-download matching key.</summary>
    public required string Id { get; init; }

    /// <summary>Known up front only when a sidecar supplies it; null for GitHub sources.</summary>
    public Guid? Guid { get; init; }

    /// <summary>Version parsed from the asset name (authoritative over any release tag).</summary>
    public required SemVersion Version { get; init; }

    /// <summary>Revit year from the asset name.</summary>
    public required int RevitYear { get; init; }

    /// <summary>Release notes: GitHub release body / sidecar release-notes. Null when unknown.</summary>
    public string? Notes { get; init; }

    /// <summary>Opaque to consumers — download URL (github-repo) or absolute file path (path).</summary>
    public required string AssetRef { get; init; }

    /// <summary>Attribution label of the source that surfaced this entry: for display only, as two sources may share it.</summary>
    public required string SourceName { get; init; }

    /// <summary>
    /// The source that listed this entry, set by <see cref="UpdateCatalogue.CheckAsync"/>; downloads go through it
    /// (<see cref="UpdateDownloads"/>, TASK-237). Null for an entry no check listed.
    /// </summary>
    public IModuleSource? Source { get; init; }

    /// <summary>Sidecar-only; empty = unknown until the zip's module.huml is read.</summary>
    public string MinCoreVersion { get; init; } = string.Empty;

    /// <summary>Sidecar-only; 0 = unknown/absent (mirrors <c>ModuleManifest.MinRevitVersion</c>).</summary>
    public int MinRevitVersion { get; init; }

    /// <summary>Sidecar-only; null = unknown/absent.</summary>
    public int? MaxRevitVersion { get; init; }
}
