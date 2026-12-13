# Decision — Update sources model (UP-01 / TASK-083)

**Date:** 2026-07-05 · **Status:** accepted · **Milestone:** RV1-F (Updater v1)
**Supersedes:** the design spec's SharePoint-first decentralised registry (`docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md` §Module Store & Updater) as the *primary* source model. The spec's HUML-sidecar scheme survives for file-server sources only.
**Consumed by:** TASK-091 (UP-02 `IModuleSource`), TASK-7 (UP-04 notify-only check), TASK-094 (UP-05 in-session update), TASK-095 (UP-06 core self-update).

## 1. Config schema — `sources::` replaces `store-url`

`config.huml` gains a list of update sources and an on/off switch for the startup check:

```huml
# Check configured sources for module/core updates at startup (async, never blocks Revit).
check-for-updates: true
# Update sources. Two types: "github-repo" (GitHub releases) and "path" (local/UNC directory).
sources::
  - ::
    type: "github-repo"
    repo: "primeBeri/radkit-module-pyrevit-tools"
  - ::
    type: "path"
    location: "\\\\fileserver\\bim\\RadKit Modules"
    name: "Office module share"
```

| Field | Applies to | Required | Notes |
|---|---|---|---|
| `type` | all | yes | `github-repo` \| `path`. Unknown type → entry skipped with a warning. |
| `repo` | `github-repo` | yes | `owner/name`. |
| `location` | `path` | yes | Absolute local or UNC directory. Env vars expanded like other path fields; `{year}` token NOT supported (one source serves all years — the per-year filter is the asset name). |
| `name` | all | no | Display/log label. Defaults to `repo` / `location`. |

- **POCO shape:** one flat `UpdateSourceConfig` class (all fields optional strings) + per-entry validation — no polymorphic HUML deserialisation. An invalid entry is **soft-skipped with a warning**; it never fails config load (TASK-040 posture).
- **Defaults:** `check-for-updates: true`; `sources` empty (check is then a no-op). The flag governs only the automatic startup check — explicit user-invoked update actions ignore it.
- **`store-url` is removed (TASK-117, 2026-12-10), revising "remove post-V1":** it was deprecated with a warning from TASK-083, and is gone from `CoreConfig` before the 1.0 freeze so the frozen `config.huml` schema carries no dead key. A file that still has it loads with every other value intact and no warning: Huml.Net skips unknown keys, and `ConfigLoader` keeps that default. Decided under the v1.0 roadmap (r1, freeze-gate list) and the owner's standing delegation; the freeze-gate review can reverse it. No auto-migration (its semantics were never implemented; nothing to migrate).
- The generated first-run `config.huml` gains the `check-for-updates` line and a commented-out `sources::` example, and drops `store-url`.

## 2. Catalogue entry model and per-year asset selection

```csharp
// Revit-free POCO (headless-tested) — RadKit.Revit.Core/Updates/
sealed record ModuleCatalogueEntry
{
    string Id;                 // from the asset name — the pre-download matching key
    Guid? Guid;                // known up front only when a sidecar supplies it; null for GitHub
    SemVersion Version;        // parsed from the ASSET NAME (authoritative over the release tag)
    int RevitYear;             // from the asset name
    string? Notes;             // GitHub release body / sidecar release-notes
    string AssetRef;           // opaque to consumers: download URL (github-repo) or file path (path)
    string SourceName;         // attribution for logs/UI
    string? MinCoreVersion;    // sidecar-only; null = unknown until the zip's module.huml is read
    string? MinRevitVersion;
    string? MaxRevitVersion;
}
```

**Asset naming rule (committed):** `{id}-{version}-revit{year}.zip`, e.g.
`rad.architecture.roomsync-1.2.0-revit2026.zip`. Case-insensitive. Parsing anchors from the right:
strip `.zip`, strip `-revit{yyyy}`, then the version starts at the **last** hyphen whose following
text parses with `SemVersion.TryParse` (prerelease tags may themselves contain hyphens —
`foo-1.2.0-beta.1-revit2026.zip` splits as id `foo`, version `1.2.0-beta.1`). Names that don't
parse are skipped with a warning, never an error. Headless tests pin malformed names, missing
years, and prerelease tags (TASK-091 AC#3).

> **Correction (2026-12-11, TASK-248):** a prerelease tag is safe with dots, not with a hyphen before a digit.
> `foo-1.0.0-rc-1-revit2026.zip` splits as id `foo-1.0.0-rc`, version `1`, because `SemVersion` accepts a short
> version. The rule is unchanged (frozen for 1.x); RadKitPack's RADKIT009 refuses such a version at pack time.

**Selection/filter pipeline** (all Revit-free): parse asset names → keep entries whose
`RevitYear` == the running year → apply `min/max-revit-version` and `min-core-version` when known
(sidecar sources) → collapse to the highest `Version` per `Id` (SemVer precedence — prerelease
ranks below its release). Compatibility fields unknown pre-download (GitHub) are re-validated
post-download from the zip's `module.huml`, and the load-time `ModuleCompatibilityGate` remains
the final enforcement regardless.

> **Amended 2026-11-08 (TASK-124):** "re-validated post-download" was implemented only as far as
> manifest shape — `ModuleCompatibilityGate` ran solely in `ModuleLoader.LoadModule`, i.e. *after*
> the installed module had been unloaded and swapped (in-session: needless unload → rollback;
> at startup: an incompatible package replaced a working module with no rollback). The gate and an
> entry-type metadata check now run in `UpdateStaging` on every path (stage, in-session apply,
> startup reconcile) and in `ModuleLoader.UpdateModule` before any unload. Rule: predictable
> rejections never cost an unload; rollback is for unpredictable failures only.

**Identity matching decision:** catalogue entries match installed modules by **`id`**
(ordinal, case-insensitive) pre-download — GitHub assets cannot carry the GUID. The **GUID is
verified post-download** (zip's `module.huml` vs the installed manifest) before any swap; a
mismatch aborts the update. `path` sources with a sidecar `guid` additionally pre-check it and
drop mismatching entries at catalogue time. GUID stays the primary key everywhere else — this is
purely the remote-matching compromise.

**Core self-update asset rule (for UP-06):** the Core release artefact is the existing bundle zip
`RADkit.bundle-{version}.zip` (contains `Contents/{year}` for every supported year — see
`.claude/rules/build-release.md` §bundle). The core check runs against the core repo's releases and
selects assets matching `RADkit.bundle-{version}.zip`; the bootstrap applies only the running
year's payload. Core version compare uses `CoreVersionInfo.Current` (RV1-C).

## 3. Metadata: GitHub-native vs HUML sidecar — decided per source type

| Source | Version | Notes | GUID / compat fields | Sidecar? |
|---|---|---|---|---|
| `github-repo` | asset filename (NOT the tag — one release may carry several modules/years) | release body | post-download from `module.huml` | **No sidecar.** The release supplies everything the sidecar would duplicate. |
| `path` | asset filename | sidecar `release-notes` | sidecar when present; else post-download | **Optional** HUML sidecar `{same-basename}.huml` per the design-spec schema. Absent sidecar → entry still valid, asset-name-derived only. |

GitHub specifics:
- Endpoint: `GET https://api.github.com/repos/{owner}/{repo}/releases` (drafts invisible
  unauthenticated; entries flagged `prerelease` are **excluded** — surfacing prerelease channels is
  post-V1).
- **Rate limits:** unauthenticated = 60 req/h/IP. Mitigations: one check per source per startup,
  async off the UI thread, fail-silent to a logged warning; the last successful catalogue +
  check timestamp is cached per source under `%APPDATA%\RadKit\Revit\{year}\UpdateCache\` and
  re-checked at most every 6 hours (V1 constant, not a config knob); use `If-None-Match`/ETag to
  save the download (corrected by TASK-167: GitHub exempts a 304 from the limit only for authenticated
  requests, so for this source it still counts; one check sends one releases request, and the cached
  listing is the fallback when GitHub refuses or does not answer). The 6-hour stamp is written only after a check in which at
  least one source answered and the module scan finished, and a source that fails is named in the log
  and the notice, never reported as "up to date" (TASK-156). A GitHub source that served its cached
  listing (refused, unreachable or too slow) counts as answered for the stamp, since checking sooner cannot
  beat its rate limit, but is named in the notice and never reported as "up to date" either (TASK-167).
- **Auth (private repos / higher limits): deferred post-V1**, as is `HttpDirectorySource`
  (a generic URL is served by a GitHub release asset or a UNC path) and per-module source
  overrides in `module.huml`.

## 4. Trust posture (unchanged from the route-to-v1 report)

Sources are **trusted by configuration** — same model as the existing trusted-modules stance.
GitHub inherits HTTPS + immutable release assets. SHA-256 sidecar integrity for file-server
sources stays deferred (PV-03). The public-release signing story is TASK-046 (plumbing, done) +
TASK-114 (public certificate, user decision pending).

## 5. Implementation placement (for TASK-091+)

New namespace `RadKit.Revit.Core.Updates`: `IModuleSource` (`ListAvailableAsync` →
`ModuleCatalogueEntry` list; `DownloadAsync(entry)` → `Stream`), `GitHubReleasesSource`,
`FileSystemSource`, `UpdateAssetName` (parser), `CatalogueFilter`, `UpdateSourceConfig`, and
`UpdatePlanner` (TASK-156), the one place the offered updates are worked out for both the startup
notice and Update Modules.
Everything except the HTTP/file I/O edges is POCO and Revit-free (the headless wall —
`.claude/rules/testing.md`); network/IO failures degrade to logged warnings, never a startup
failure.
