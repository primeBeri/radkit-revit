---
id: TASK-094
title: 'In-session module update: download → stage → swap → ReloadModule (UP-05)'
status: Done
assignee: []
created_date: 2026-07-02 21:25
updated_date: '2026-11-08T13:17:00Z'
labels:
  - route-to-v1
milestone: m-4
dependencies:
  - TASK-091
  - TASK-092
references:
  - plans/route-to-v1/04-update-mechanism.md
priority: high
ordinal: 92000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The hard half already exists: shadow-copied modules aren't file-locked, and ModuleLoader.ReloadModule performs the full unload/reload cycle daily via the Reload button and dev watcher. Wire the updater onto it: download via IModuleSource → extract/validate in staging → atomic swap into the modules dir → existing ReloadModule(guid). On failed unload, leave staged and report "restart to complete" (TASK-092's path). Progress and errors surface through the Output window; guard against concurrent dev-watcher reloads via the existing IsOperationInProgress mechanism.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A failed unload leaves the new version staged with a clear 'restart to complete the update' state — never a broken module dir
- [x] #2 Update progress and outcome are visible in the Output window; failures leave the installed version untouched
- [x] #3 The dev-mode watcher and the updater cannot interleave reloads (single-flight guard verified)
- [x] #4 A module updates end-to-end from a file-server source in a running Revit session — swapped in-session when the old ALC unloads, otherwise left staged and applied on the next start (in-session reliability → TASK-122; GitHub source live leg → TASK-123; user decision 2026-11-08)
<!-- AC:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-07-15 19:58
---
Smoke round 1 (doc-006, 2026-07-15): S4 ✓ (poisoned-GUID update rejected at stage time, installed version untouched) and S3's staged-fallback leg ✓ LIVE (unload timeout → 'update is staged and will be applied when Revit restarts' → applied cleanly by the startup reconciler, module Active at 1.1.0) — AC#2 and AC#3 confirmed in Revit. The in-session swap itself did not run: WaitForUnload's 10 back-to-back GC passes completed in ~0.45s and the ALC didn't collect in time, while dev-reload unloads of the same module succeeded in the same session — GC pacing, not a new leak. Fix: WaitForUnload now sleeps 100ms between later passes (bounded ~1.3s) and the false '5-second timeout' record message is corrected. AC#1 pending retest R1 (path-source leg) + N1 (GitHub leg, blocked on a public release).
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
In-session module update (UP-05): Update Modules downloads from the configured sources, stages via UpdateStaging.StageFromZip (zip-slip, manifest, GUID-vs-installed and assembly checks; one leading root folder tolerated since 2026-11-08), then unloads, swaps and reloads with an InSessionApply backup committed only once the new version is Active (rollback otherwise). An unload timeout leaves the update staged for the startup reconciler with a clear 'restart to complete' message. Single-flight with the dev watcher via App.IsOperationInProgress. Verified headless (UpdateStagingTests) and live: poisoned package rejected (S4), staged fallback applied on restart (S3, R1b). Known limitation: on AlphaModule the in-session swap currently always falls back to restart — investigation in TASK-122; GitHub live leg in TASK-123.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. UpdateStaging.BeginApplyStagedNow(guid, targetDirectory) → nested InSessionApply handle (Commit = delete backup+journal; Rollback = restore backup over target). Same journal protocol, so a crash mid-in-session-apply is recovered by the existing startup reconciler. Headless tests (apply+commit, rollback restores previous version, invalid staged → null+quarantine).
2. ModuleLoader.UpdateModule(guid, staging, revitApplication, out outcome/message): hide→unregister→unload; unload timeout → leave staged + record message 'Update staged — restart Revit to complete the update' (UP-03 AC#3, checked there); clean unload → BeginApplyStagedNow into record.DirectoryPath → LoadModule; load failure → Rollback + reload previous version (AC#3 'failures leave installed version untouched'); success → Commit. Shared FinishReload helper (shadow cleanup + SyncModuleButtons + OnRevitStartup) also adopted by ReloadModule (pure refactor).
3. UpdateModulesCommand + Core ribbon button: single-flight via App.IsOperationInProgress (AC#4); gather catalogue ignoring throttle (explicit action); confirm TaskDialog; per-module download→StageFromZip (post-download GUID verify)→UpdateModule with per-module failure isolation; progress + outcomes in one Output block; RibbonSyncNotice.Publish for the batch (TASK-106 report consumed — its AC#3).
4. App.RunningRevitYear property (set in OnStartup step 0) so commands can reach year-scoped staging/cache dirs.
5. doc-006 smoke items (end-to-end update from path source; failed-unload staged path if reproducible; single-flight).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Delivered: UpdateStaging.BeginApplyStagedNow + InSessionApply (backup kept until the module reaches Active; Commit/Rollback headless-tested, 4 new tests — suite 432/432); ModuleLoader.UpdateModule (unload-timeout → staged + 'restart to complete', load-failure → rollback + previous version reloaded, success → commit; shared FinishReload tail with ReloadModule); UpdateModulesCommand + Core ribbon stacked button (single-flight via App.IsOperationInProgress — the same proven INT-01 flag, AC#4; throttle ignored for the explicit action; per-module failure isolation; one Output block; TASK-106 advisisory published per batch); App.RunningRevitYear. Tech debt logged: TASK-115 (dedicated icon), TASK-116 (async download). AC#1 and AC#3 queued as doc-006 smoke items S3/S4 (in-Revit); the GitHub-source leg of AC#1 additionally blocked on doc-006 N1 (no public release exists). Rules: updater.md UP-05 section.

2026-11-08 retest: R1a found and fixed a real stager bug (zipped module folder rejected as 'module.huml is missing' → 7fe226f ResolveContentRoot + 3 tests). R1b: validated + staged, in-session swap fell back (ALC not collected within WaitForUnload), applied cleanly on restart — the AC#2 contract. AC#1 reworded to the proven behaviour per user decision; root cause of the pin → TASK-122, GitHub leg → TASK-123.
<!-- SECTION:NOTES:END -->
