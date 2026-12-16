---
paths:
  - "**/Updates/*Source*.cs"
  - "**/Updates/UpdateCatalogue.cs"
  - "**/Updates/CatalogueFilter.cs"
  - "**/Updates/UpdateChecker.cs"
  - "**/Updates/UpdatePlanner.cs"
  - "**/Updates/StartupUpdateCheck.cs"
  - "**/Updates/UpdateCheckThrottle.cs"
  - "**/Updates/UpdateDownloads.cs"
  - "**/Commands/UpdateModules*.cs"
  - "**/App.cs"
---

# Update sources and the update check — RadKit

Split from `updater.md` (staging, apply, in-session update), whose Revit-free rule covers these files too. Source-model
design record: `docs/decisions/2026-07-05-update-sources-model.md`. History: `.claude/history/rules/updater.md`.

## Sources (`IModuleSource`, `UpdateCatalogue`, `CatalogueFilter`)

- Sources **throw** on network/IO failure and may block; only `UpdateCatalogue.CheckAsync` isolates them: all at
  once on the thread pool, one overall bound (abandons a blocked listing), one warning and one named failure each.
  A `path` source joins its folder's listing still in flight from an earlier check (static, keyed by folder) rather
  than starting another, so a dead share holds one worker (TASK-252); its catch only hands the failure to the joiners.
  Never add try/catch inside a source (the exceptions: the GitHub source's cached fallback, never on a cancellation
  or a 404; and a `path` source's per-file reads, the sidecar and a bundle's years, which downgrade that entry and never
  fail the listing), nor list one except through `CheckAsync` (downloads call the source directly).
- **Download only through `UpdateDownloads` (`Item`, `DownloadAllAsync`)**, which uses the source `CheckAsync` stamped on the entry; never
  find a source by `Name` or `SourceName`: configured names may repeat (TASK-237). Names are for display. A source
  returns the body as it arrives and never buffers it: `UpdateDownloads` buffers, reports progress and bounds a stall.
- Sources return entries unfiltered; `CatalogueFilter.Partition` is the single reduction and stays pure.
  A null running year skips year checks; a malformed `min-core-version` drops the entry with a warning;
  one needing the staged or offered Core is kept "after the Core restart" (never selected), not dropped.
- For GitHub the **asset filename**, not the release tag, carries the version (`UpdateAssetName.TryParse`,
  pinned in `UpdateAssetNameTests`). Exclude GitHub `prerelease` releases. `RADkit.bundle-{version}.zip`
  must never parse as a module asset.
- GitHub allows 60 unauthenticated requests/hour, and an unauthenticated 304 still counts: send one releases
  request per check (`ListAsync`), and keep the per-repo listing cache and the `HttpMessageHandler` ctor param
  (the test seam). The cache is the fallback on a 403/429, a 5xx, no answer within the listing deadline (inside
  the check's bound) or a non-JSON 200; validate before caching, and report it (`SourceListing.FromCache`) so
  the check never says "up to date". A private repo reads as 404, which never falls back.
- Sidecars are optional, `path` sources only; a broken one downgrades the entry to asset-name-derived,
  never drops it. A bundle's sidecar gives only its `release-notes`, and is not opened for a bundle at or below the
  running Core (TASK-170). A sidecar GUID that is not the installed module of its id drops the entry **before** the
  per-id reduction (`CatalogueFilter.Partition`, given the installed snapshot), or it shadows another source's
  entry (TASK-173). GitHub entries have a null GUID: identity is verified after download
  (`ModuleIdentityMismatchException`), and the result names the source.
- **Available modules** (TASK-174) judges identity on `SourceCheck.AllModules` (every entry, before the reduction),
  not `Modules`: the GUID clash between sources is visible only there. Two GitHub sources offering different modules
  under one id are not caught before the download (no GUIDs); the post-download `refuse` hook and `ClassifyInstall` are
  the backstop.

## Notify-only startup check (`App.StartUpdateCheck`)

- Start it after all other startup work; `check-for-updates: false` or zero sources → never start.
  Never apply an update automatically from this path.
- Snapshot installed modules (`InstalledModuleVersion.From`) on the UI thread **before** `Task.Run`;
  never touch the loader from the background task.
- Work out offered updates only in `UpdatePlanner` and word outcomes only with `UpdateCheckText`, for
  the notice and Update Modules alike: they must list the same set and never say "up to date" past a
  failed source. `UpdateChecker.Compare` underneath stays pure (`UpdateCheckerTests`).
- Write the notification as one real `BeginCommand`…`EndCommand` block in **one** `Dispatcher.InvokeAsync`:
  `AppendEntry` is a no-op outside a block, and interleaving with a user command's block corrupts it.
- Throttle with `UpdateCheckThrottle` (6 h, stamp `UpdateCache\last-check.stamp`; fails **open**);
  stamp only per `StartupUpdateCheck.ShouldStamp`, pinned in `UpdatePlannerTests`. A row waiting for a
  **staged** Core writes `.recheck`, so the next start checks whatever the interval says.
