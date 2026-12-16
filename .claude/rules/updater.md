---
paths:
  - "**/Updates/**"
  - "**/Commands/UpdateModules*.cs"
---

# Updater rules — RadKit

Path containment and the headless wall: `loader-gate.md`, `loader.md`. Sources, the update check and the startup
notice: `updater-sources.md`. Core self-update and the bootstrap: `updater-core.md`. Background, task IDs and smoke
findings: `.claude/history/rules/updater.md`.

**Keep the whole `Updates/` layer Revit-free** (no `Autodesk.Revit.*`/`System.Windows.*`) — it is
headless-tested end to end.

## Staging and crash-safe reconciliation (`UpdateStaging`)

Layout: `%APPDATA%\RadKit\Revit\{year}\Staging\` — `{guid}\` staged, `{guid}.journal` in-flight, `{guid}.target` its folder,
`.tmp-*` extractions and consumed sources, `quarantine\` rejects. Both the module updater and core self-update ride on it.

- Run `Reconcile(modulesDirectory)` **before** the module scan, as its own `StartupStep`
  (`CoreStartup` isolates it); reconciliation must never fail startup.
- `StageFromZip` extracts to `.tmp-*`, resolves every entry through `PathContainment.ResolveContained`
  (zip-slip), requires a `module.huml` that parses and passes `Validate()`, a matching GUID and the
  declared assembly, then renames atomically into `{guid}\`. A module package may carry one leading
  root folder (a zipped module folder): `ResolveContentRoot` descends only when unambiguous — pinned in
  `UpdateStagingTests`.
- Extract zips only through `BoundedZipExtraction` (TASK-264's limits), never `ExtractToFile`.
- **Reject every predictable load failure at stage time, never after an unload.** All three paths
  (stage, `BeginApplyStagedNow`, `Reconcile`) run `CheckInstallable`: `ModuleCompatibilityGate` (same
  rules as `LoadModule`: the manifest gate, then the RevitAPI and SDK reference checks) + the `entry-type`
  found via assembly metadata (no load). `UpdateStaging`
  therefore takes the running year and Core version in its ctor — pass the real values, never a
  placeholder. Rollback is only for failures nobody can predict (TASK-124).
- Reconcile re-validates (disk content can rot or be tampered with) and **quarantines** failures to
  `Staging\quarantine\{guid:N}-{ts}`; never apply garbage. Its last step keeps the 3 newest entries per key (an
  entry it made always stays) and sweeps `{guid:N}.backup-{ms}` folders with no journal, a day old or more (TASK-212).
  Match those names with `[0-9]`, never `\d` (Unicode digits); a tidy-up failure never fails Reconcile.
- **Every apply is one `UpdateStaging.ApplyTransaction`** (journal → backup → swap, then `Commit` or
  `Rollback(reason)`); never write a second apply sequence. Journal intent steps (`committed`,
  `rolling-back`) **before** their action, completion steps (`backup-done`, `swap-done`,
  `new-quarantined`) after it; recovery infers a lost completion from the disk. Writes flush; a torn
  step line is ignored.
- Recovery (`RecoverJournal`, sharing `RollBackApply` with `Rollback`): `committed` → cleanup;
  `swap-done`, `rolling-back`, `new-quarantined` → **roll back** (the unconfirmed version may be what
  stopped Revit), then re-apply any staged content; `backup-done`, or `begin` once the disk shows the
  backup or the swap happened → undo, then re-apply; else `begin` → discard a partial backup, re-apply.
  A journal without `had-previous` (pre-TASK-162) keeps its old meaning. Never apply a GUID whose
  journal is still open, at start-up or in session. Pinned in `UpdateStagingTests`. Load a module whose journal
  is pending only from its own apply: the start-up scan owns just this start's reconciled GUIDs (`StartupApplies`).
- **One same-year Revit at a time** writes a staging root (TASK-172): hold `UpdateStaging.TryLock` from
  Reconcile until start-up updates settle (at once if none; shutdown if one stays unsettled), around each stage
  and in-session apply (pre-unload). Release it on the thread that took it. A batch stops at the first
  `StagingBusyException`.
- Fall back to copy + delete only across volumes (`AcrossVolumes`); a locked file must fail the move,
  not half-delete its source. That failure is `ModuleFolderInUseException` with no journal (one whose delete
  fails is recovered at the next start): in session, reload the installed version and report StagedForRestart.
- Delete any folder copied across volumes only through `DeleteConsumed`: rename to `.tmp-consumed-*` (staging) or
  `.radkit-consumed-*` (modules folder), then delete best-effort, so a crash mid-delete never leaves content under a
  staged or module name (TASK-211, TASK-284). Its rename failure deletes nothing: copying in, it throws after
  `backup-done` for the caller's undo; in `Begin`, it drops the journal, then the backup (only once the journal is
  gone), and throws `ModuleFolderInUseException`; quarantining, it removes its copy and rethrows.
- **`Commit()` runs only once the module is Active and its `OnRevitStartup` has returned** (the one rule,
  in session and at start-up); every failure before that rolls back through `ModuleLoader.RollBackUpdate`.
  In session that is straight after `FinishReload`. At start-up the apply stays pending:
  `ResolveStartupUpdates` (after the scan, before the ribbon) and `CommitStartupUpdates` (requires
  `DispatchModuleStartup`) commit or roll back in the same start; anything left pending rolls back next
  start. `ReportStartupUpdates` (requires nothing) writes the one Output block, pending ones included.
  A Disabled module's update is committed (it does not run). A rollback cannot undo what the failed
  version registered with Revit itself (dockable panes, updaters, external events).
- Keep backups in the staging root, **never in the modules directory**. Its only transient folders are
  `.radkit-incoming-*` and `.radkit-consumed-*`, swept at the start of every reconcile; one can outlive it, so the
  scan and `FindInstalledDirectoryByGuid` skip every `.radkit-*` folder (`IsTransientModulesFolder`).
- Match installed modules by GUID (`FindInstalledDirectoryByGuid`), never by directory name; no match → the folder
  an in-session update recorded (`{guid}.target`, TASK-265) if it is still a broken module directly in Modules, else a
  fresh install under the manifest `id`, still contained. Record the folder as soon as the update finds its record,
  before any exit that leaves it staged; keep it while the staged copy is (a skipped apply retries).
- Parse `module.huml` only with `ManifestHuml.Options`; add manifest converters there, not at a call
  site.
- Never add a second staging path: in session, stage first, then attempt the live swap.

## In-session module update (`UpdateModulesFlow` → `ModuleLoader.UpdateModule`)

- `StageFromZip` verifies the GUID against the **installed** module, and the version against the offered one
  and newer than the installed (TASK-166), before any swap. Install from file passes no versions: it may
  reinstall or downgrade, once the user confirms (`InstallFromFileStage`, TASK-278); a reinstall is the repair path.
- `UpdateModule` calls `staging.CheckStaged` **before** hide/unload — keep it first: unload → swap →
  rollback is reserved for failures that cannot be predicted (`OnLoad`/`OnRevitStartup` throwing,
  dependency load errors).
- Never swap under a live ALC: hide → unregister → unload. An unload timeout leaves the update staged
  ("Update staged — restart Revit to complete the update"), never a dead-end Error.
- A swap I/O failure is undone at once (`RecoverInterruptedApply`); report what it found: staged content
  kept → StagedForRestart, consumed → RolledBack, unfinished or not rolled back → Failed, never reloaded
  (the disk may hold the new version). Say "untouched" only where no file moved.
- Disabled and Error rows go through `UpdateInactiveModule`: swapped without loading, or staged for
  restart while `HoldsLoadedCode`. Its swap I/O failure is recovered and reported the same way (TASK-244).
- Share `FinishReload` (shadow-copy cleanup + `SyncModuleButtons` + `OnRevitStartup`) between
  `ReloadModule` and `UpdateModule`; never fork it.
- Every update entry point must check **and** set `App.IsOperationInProgress` (single-flight with the dev
  watcher).
- The check and the downloads run off the UI thread behind `ModalProgress`; staging, the swap and the apply run on
  it, after every download has ended. Beneath both, keep `ConfigureAwait(false)` on every await, never wait for the UI
  thread, and post to it, never `Dispatcher.Invoke` (TASK-158). Bound a download per read (`DefaultStallBound`, a
  race the read cannot ignore), never in total: a large Core bundle on a slow link must complete (TASK-116).
- The explicit command ignores the 6 h throttle.
