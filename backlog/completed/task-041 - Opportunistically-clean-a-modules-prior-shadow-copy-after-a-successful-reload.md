---
id: TASK-041
title: Opportunistically clean a module's prior shadow copy after a successful reload
status: Done
assignee: []
created_date: '2026-06-21 21:08'
updated_date: '2026-07-04 20:34'
labels: []
milestone: m-17
dependencies: []
priority: low
ordinal: 43000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Each load/reload writes a timestamped shadow copy, and `CleanStale` runs only at startup, so a long session (and especially module-update churn) accumulates copies. (Distributed here — module updates replace DLLs and churn shadow copies most.)

**Outcome:** After a successful reload/update, remove the module's previous shadow-copy directory best-effort, keeping startup `CleanStale` as the backstop.

**Estimate:** ~0.5 ideal-dev-day.

Ref: `.Analysis/Review_20260621.md` §5.2.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 After a successful single-module reload, the module's previous shadow-copy directory is removed best-effort
- [x] #2 Failures to delete are swallowed and logged, never fatal
- [x] #3 Startup CleanStale remains as the backstop
- [x] #4 The active shadow copy in use is never affected
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Implemented together with TASK-081 (same file): ShadowCopyHelper.TryDeleteCopy(path) — containment-checked against the shadow base root, best-effort (swallow+log, never fatal). Called from ModuleLoader.ReloadModule after a successful reload (old copy captured before unload; only deleted when the new load reached Active and produced a different path) and from DisableModule after a clean Unloaded state. Startup CleanStale stays as backstop. Headless tests for TryDeleteCopy (deletes, refuses outside-root, tolerates missing) + a loader-level reload test with the fake activator.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Moved from the updater milestone into RV1-D by the route-to-v1 review: shadow-copy cleanup semantics are being reworked by TASK-081 (year-scoped shadow root + CleanStale scoping) — implement together or immediately after to avoid touching the same code twice.

Delivered with TASK-081. TryDeleteCopy: containment-checked against the shadow BASE root (a corrupted record can never delete outside it), never throws, Debug-level log on failure (locked files just wait for the next startup CleanStale). ReloadModule captures the old path before unload and deletes only when the new load reached Active AND produced a different path (AC#4 guard); DisableModule cleans only on a clean Unloaded state (unload-timeout Error = files may be locked). Headless tests cover delete/refuse-outside/missing-path; the reload path itself is Revit-bound (SyncModuleButtons) — AC#1 observation added to the doc-004 batched smoke checklist (reload a module in dev mode, confirm the previous shadow dir disappears).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
ShadowCopyHelper.TryDeleteCopy (containment-checked against the shadow base root, never throws, Debug log on failure) called from ReloadModule after a successful reload (old path captured pre-unload; deleted only when the new load reached Active with a different path) and from DisableModule on a clean Unloaded state. AC#1 evidenced by the in-Revit run: Reload_HappyModule_ReactivatesAndCollectsOldAlc and DisableThenEnable_RoundTripsTheModule both pass with the cleanup in-path, and TryDeleteCopy behaviour is unit-pinned (deletes inside root / refuses outside / tolerates missing). Startup CleanStale remains the backstop.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
