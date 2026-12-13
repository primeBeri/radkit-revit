---
paths:
  - "**/*Bootstrap*/**"
  - "**/*Bootstrap*.cs"
  - "**/Updates/Core*.cs"
  - "**/CoreUpdateTests.cs"
  - "src/Shared/**"
---

# Core self-update rules — RadKit

Split from `updater.md` (module staging, in-session update; sources: `updater-sources.md`), which also applies to the
`Updates/` layer. The bundle artefact this consumes: `build-release.md`. History: `.claude/history/rules/updater.md`.

## Core self-update — staged by Core, applied by the bootstrap

`RadKit.Revit.Bootstrap` is the `.addin` entry assembly: it checks the .NET floor (`RuntimeFloor`), runs
`CoreStagedUpdate.Apply`, then hands over through `CoreHandOff` and delegates the `IExternalApplication`
lifecycle. The Bootstrap is never updated, so its contract with Core is frozen for 1.x
(`docs/conventions/compatibility.md` › Bootstrap to Core; `BootstrapContractTests`).

- Give the bootstrap **no compile-time reference to Core and no dependencies** beyond the Revit
  reference assemblies — anything updatable loaded before the apply locks the file being replaced. It
  cannot update itself (the applier skips it). Keep it tiny.
- The runtime dependency is inverted: Core `ProjectReference`s Bootstrap (deployment only); `CoreHandOff`
  loads Core into the context holding the Bootstrap, not via `Assembly.LoadFrom` (always Default), so Core
  follows the Bootstrap into an add-in context under native isolation (TASK-218).
- **Never call a Bootstrap type from Core**: an updated Core on an older Bootstrap fails with
  `MissingMethodException`. Put code both need in `src/Shared` (linked source); `BootstrapContractTests`
  fails on any Core AssemblyRef to the Bootstrap.
- **One year per update (decision-026):** stage and apply only the running year's Core from the bundle; never
  write into another year's install or staging root. Each year's Bootstrap guards its own.
- Raise Core's `RadKit.MinBootstrapVersion` (Core csproj) only when Core needs something an older Bootstrap
  lacks: older Bootstraps then quarantine the update, and users must install the release.
- Bootstrap logs to plain-text `Staging\bootstrap.log` (no Serilog) and works in the
  `Staging\core.apply\` subdirectory — never a `*.journal` in the staging root, which the module
  reconciler sweeps.
- Apply protocol: validate (Core dll present, `RevitApiReferenceMatchesYear` so a wrong-year payload
  never lands, the minimum Bootstrap, newer than the installed Core) → journal `begin` → **copy** the overwrite set
  to `backup\` (never move) → overlay-copy → `copy-done`, **backup kept** until `ConfirmStart` (Core's `OnStartup`
  returned Succeeded; `confirmed` is journalled before any delete). Recovery: `confirmed` → keep new; `copy-done`
  (unconfirmed) or `start-failed` → restore the backup; `backup-done` → restore previous; either restore is skipped when
  `ReinstalledSince` proves a hand install (another Bootstrap than the journal's `bootstrap=`, or a Core version the
  apply could not have left; TASK-262); `begin` → discard partial backup and retry. A new apply first clears any
  `core.apply\` a settled apply left, and applies nothing at that start if it can't: a reused backup restores files from
  two versions back (TASK-263).
- Delete only what the owned-file manifest (`RadKit.deployed-files.txt`) proves RAD·kit's: listed by the installed
  copy, absent from the staged copy and the payload, never the Bootstrap, any `.addin` or the manifest; nothing without
  both copies. `Addins\{year}` is shared with other add-ins. Match listed names to the directory's real entries, never
  `File.Exists`: Windows resolves `RadKit.addin.` and 8.3 names to other files. Journal (`delete=`) and back up each
  deletion before `backup-done`; rewrite the installed list as staged names the payload placed, plus failed deletes.
- What the user sees of the Bootstrap's work goes to `Staging\bootstrap.status` (`BootstrapStatus`, frozen format),
  never only to `bootstrap.log`: Core claims it once at start-up (`ReportBootstrapOutcomes`).
- Core owns `core.staged-version`, `core.failed-versions` and `core.unsupported-versions` in the staging root
  (`CoreUpdateHistory`, TASK-255, TASK-245): the stager records, Core's start settles after the Bootstrap's work, and
  the check drops a version after two failures, or at once when its bundle had no payload for the year.
  No sweep or prune may remove them, and the Bootstrap never reads them.
- Read versions from metadata (`AssemblyMetadataText`), never by loading: a Core the Bootstrap loads, even a failed
  load, stays open for the life of the process.
- While another same-year Revit runs (the staging lock is held, a `Revit.exe` with this path runs, or a
  `FileShare.None` pre-flight finds the installed Core open), the Bootstrap neither recovers, applies nor
  quarantines: it logs why and starts on the existing Core (TASK-172). Check only when something is staged
  or a `core.apply\` journal exists, so an ordinary start pays nothing.
- `CoreUpdateStager.StageFromBundleZip` extracts only `Contents/{year}/` (zip-slip contained) and accepts
  both a single leading root folder (`RADkit.bundle/Contents/{year}/…`, what `pack-bundle.ps1` produces)
  and a bare `Contents/{year}/`. A null running year disables core update entirely.
- Any configured source serves core bundles via `ListCoreBundlesAsync` / `CoreBundleAssetName`, disjoint
  from the module asset rule; GitHub reuses the cached releases JSON. Never add a core-repo config field.
- **Authenticode-sign Bootstrap as well as Core**; an unsigned Bootstrap brings back Revit's trust prompt
  even with a signed Core.
