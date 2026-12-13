# Report 04 — Core & Module Updates from GitHub / URLs / File Servers

**Series:** Route to V1 · [Executive summary](00-executive-summary.md)
**Goal (maintainer):** updating the core application and modules from GitHub releases, release URLs, or file-server locations is a V1 goal. The Module Store browsing UI is deferred post-V1.

---

## 1. Starting position — what exists, verified

**The hard half of module updating is already built and battle-tested.** The shadow-copy + collectible-ALC design means a loaded module's files in `%APPDATA%\…\Modules` are **not locked** — they can be replaced while Revit runs — and `ModuleLoader.ReloadModule(guid)` already performs the full hide-panels → unregister → unload (with GC wait) → rescan → load → ribbon-resync → `OnRevitStartup` cycle, exercised daily by the Reload button and the dev-mode watcher. A module updater is therefore *integration*: download → extract → swap → call the machinery that exists.

**Everything else is absent (verified by exhaustive search):**
- No `IModuleSource`, no Store/ code, and **no HTTP client of any kind** in the repo — the download layer is 0% built. `CoreConfig.StoreUrl` exists as a single empty string.
- No version primitives: `Manifest.Version` and `MinCoreVersion` are unparsed strings; **Core itself has no version** (`1.0.0.0` — no `<Version>` anywhere). → MV-04/06 in report 03 are hard prerequisites.
- The spec's failed-unload story ("new version staged, loaded next session") is **documentation-only**: on unload timeout the code sets `Error` and stops; there is no staging dir and startup never looks for one.
- Core cannot hot-swap itself: Revit loads `RadKit.Revit.Core.dll` from the Addins folder into the default (non-collectible) context for the session. No loader-stub indirection exists.

## 2. Design decisions to make first (UP-01)

### Source model: GitHub-releases-first, sidecars only where needed

The spec's decentralised model (HUML sidecar + ZIP pairs on a dumb file listing, SharePoint-first) predates the current goal. A GitHub release natively supplies what the sidecar duplicates: version (tag), release notes, immutable per-asset URLs, HTTPS transport, and an API to enumerate it. Recommendation:

- **`GitHubReleasesSource`** — catalogue from the releases API; select assets by the `{id}-{version}-revit{year}.zip` naming convention (keep it — it is the per-year filter); read release notes from the release body. Handles both `radkit-module-*` repos and the core's own repo. Mind rate limits (unauthenticated: 60/hr — cache the check result; optional PAT in config for private repos, post-V1).
- **`FileSystemSource`** — local/UNC paths (the enterprise file-server case). Here the HUML sidecar earns its keep for metadata; keep the spec's pairing for this source only.
- **`HttpDirectorySource`** — defer unless a concrete consumer appears (generic "release URL" is served by pointing at a GitHub release asset or a UNC share).

Config shape: replace the single `store-url` with a `sources::` list (type discriminator: `github-repo` / `path`), plus an optional per-module source override in `module.huml` later. Deciding this now is cheap; retrofitting the config schema after modules ship is not.

### Trust posture

GitHub-first inherits HTTPS + immutable assets, consistent with the spec's deliberate post-V1 deferral of SHA-256 sidecars (PV-03; revisit when `FileSystemSource` gets serious use). But the updater downloads and runs code — ship it alongside **MV-07 (sign Core)**, and keep task-042's opt-in `require-signed-modules` spike on the post-V1 list. The honest V1 statement: sources are trusted-by-configuration, same as the existing trusted-module model.

## 3. Build plan (UP-02…UP-06)

Sequenced so each slice ships value alone:

1. **UP-02 · The seam + sources (L).** `IModuleSource` roughly as spec'd (`ListAvailableAsync` returning catalogue entries `{guid, id, version, revitYear, notes, assetRef}`; `DownloadAsync(entry) → Stream`). Implement `GitHubReleasesSource` + `FileSystemSource`. Catalogue filtering by running Revit year + `min/max-revit-version` (MV-05) + `min-core-version` (MV-06). Pure-logic parts (asset-name parsing, version compare, catalogue filter) are Revit-free and headless-testable — keep them POCO per the house wall pattern.
2. **UP-04 · Notify-only slice first (M, = task-7).** On startup (async, off the UI thread, fail-silent, `check-for-updates: true|false` in config): query sources, compare against installed manifests + Core's version, surface "updates available: Core 1.1, RoomSync 1.2 → 1.3" — a toast/dialog with release notes and a "how to update" pointer (manual at this slice). Ships user value before any download code executes in-process, and validates the source layer in the wild.
3. **UP-03 · Staging + startup reconciliation (M).** `%APPDATA%\RadKit\Revit\{year}\Staging\{guid}\` + a startup pass (before `LoadAllWithoutStartup` scans) that atomically swaps staged content into the modules dir — crash-safe (temp-extract, validate manifest, rename-swap, journal file). This implements the spec's promised failed-unload recovery **and** is the shared mechanism core self-update rides on.
4. **UP-05 · Module in-session update (M).** Download → extract to temp → validate (manifest parses, GUID matches, year compatible) → swap into modules dir → existing `ReloadModule(guid)`. On unload failure: leave the new version staged (UP-03), mark "restart to complete", done. Progress + errors through the existing Output window; single-flight guard against the dev-watcher (reuse `IsOperationInProgress`).
5. **UP-06 · Core self-update, staged only (M–L).** V1 scope deliberately: check (needs MV-04) → download → verify it's a plausible Core package → stage → **apply on next Revit start**. Application options, most robust first: (a) a tiny `RadKit.Revit.Bootstrap.dll` referenced by the `.addin` whose only job is "apply staged core, then load Core" — small, testable, no elevation (per-user install per MV-09); (b) Core copies staged files over the Addins/bundle dir at `OnShutdown` (simpler, but fails if two Revit years run). Recommend (a. The full loader-stub/collectible-Core redesign for in-session core hot-swap is explicitly **post-V1** (HIGH risk, reworks how every shared dependency loads).

Dependencies from other reports: MV-04 (Core version + SemVer) before UP-04; MV-03 (year-scoped paths) before UP-03/05; MV-07 (signing) alongside UP-05/06; MV-09 (bundle = the directory the core updater owns) before UP-06.

## 4. Deferred post-V1

- Module Store browsing/install UI and the `radkit` CLI (PV-01) — they sit **on top of** `IModuleSource`; nothing in V1 blocks them.
- SHA-256 sidecar integrity for file-server sources (PV-03).
- In-session core hot-swap via loader-stub (the UP-06 discussion) — revisit only if "restart to finish core update" proves a real user pain, and after the Revit 2027 isolation model clarifies the loading landscape.
- Per-module source overrides, private-repo auth, proxy configuration — add when a user actually needs them.

## 5. Suggested backlog conversion

| Register ID | Suggested task title | Milestone | Effort |
|---|---|---|---|
| UP-01 | Design note: update sources model (`sources::` config schema, GitHub-first, asset naming) | RV1-F (spike) | S |
| UP-02 | `IModuleSource` + GitHubReleasesSource + FileSystemSource + catalogue filter (headless-tested) | RV1-F | L |
| UP-04 | Startup update check, notify-only (= task-7; needs MV-04) | RV1-F | M |
| UP-03 | Staging dir + crash-safe startup reconciliation (implements spec's failed-unload recovery) | RV1-F | M |
| UP-05 | In-session module update (download → stage → swap → ReloadModule) | RV1-F | M |
| UP-06 | Core self-update: staged download + bootstrap apply-on-restart | RV1-F | M–L |
