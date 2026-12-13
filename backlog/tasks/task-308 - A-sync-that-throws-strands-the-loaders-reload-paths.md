---
id: TASK-308
title: A sync that throws strands the loader's reload paths
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T05:32:07Z'
updated_date: '2026-12-11T09:46:50Z'
labels:
  - bug
  - loader
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 33375
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review out-of-scope b, plus Enable). ReloadAll's sync loop (ModuleLoader ~299) has no try per module: one throw skips every later module and DispatchRevitStartup. ReloadModule's FinishReload and Enable/retry's LoadAndRestore call SyncRibbon unguarded too (only UpdateModule catches and rolls back), so a throw leaves the module Active without OnRevitStartup and no notice. TASK-192 made SyncModuleButtons guard each action, so throws are now rare (only outside the action loops). Fix: catch per module like UpdateModule (SetError with 'Its ribbon could not be synced'), and per module in ReloadAll; loader tests via FakeModuleRibbonSync.ThrowOnSync.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ReloadModule and LoadAndRestore (Enable, Retry) load through LoadModuleIsolated, so an exception escaping LoadModule (e.g. Validate() throwing on a dev-loop reload of a module.huml with a literal 'panels: null') ends in Error with a retry offered, never a record stuck in Loading; headless test
- [x] #2 A ribbon sync that throws in Reload, Enable, Retry or Reload Modules puts only that module in Error ('Its ribbon could not be synced: …', Retry offered) and skips its OnRevitStartup; Reload Modules still syncs and starts every other module; headless tests
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
- One guarded sync, TrySyncRibbon: a throw ends only that module in Error ('Its ribbon could not be synced: …'); it keeps its instance, so Retry classifies it ReleaseThenLoad (TASK-271). SyncAndStart = TrySyncRibbon, then OnRevitStartup only on a ribbon that synced.
- FinishReload (Reload, the update's loads) and LoadAndRestore (Enable, Retry) end through SyncAndStart; ReloadAll's sync loop uses TrySyncRibbon and keeps its two phases (sync all, then DispatchRevitStartup for those still Active), so the start order is unchanged.
- AC#1: ReloadModule and LoadAndRestore load through LoadModuleIsolated (it catches and releases).
- UpdateModule's catches around FinishReload stay as defensive backstops.
- Review: the nothing-swapped update message tells a load failure from a sync failure; ReloadModule's leak warning reads the final state.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Absorbed DRAFT-003 (found by TASK-302's Pass 1 review): the same two call sites also call LoadModule outside LoadModuleIsolated, so a LoadModule throw leaves the record in Loading (FindReloadable wants Active/Error, Enable wants IsDisabled; the row offers neither Reload nor Retry). Same fix shape as the sync throw, so one task.

Plan self-approved under the owner's standing delegation (2026-12-11). AC#2 added from the description (the task's original fix); AC#1 came from DRAFT-003.

Review Pass 1 (ProductionReadiness): Important 1 and Minor 2-5 fixed; HidePanels drafted, promoted to TASK-315. Learning capture: nothing to record (the smoke's row lookup is a script detail; wpf.md already says why UIA addresses controls by name). Docs: none needed.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A load or a ribbon sync that throws on a reload path now puts only that module in Error, with Retry offered. It no longer strands the record in Loading, skips the modules after it, or escapes to the caller.

## Changes
- **AC#1:** `ReloadModule` and `LoadAndRestore` (Enable, Retry) load through `LoadModuleIsolated`. An exception outside `LoadModule`'s guarded steps ends that module in Error ("Unexpected failure loading module: …"), and the failed load is released, as the start-up scan already did.
- **AC#2:** one guarded sync, `TrySyncRibbon`. When it throws:
  - only that module goes to Error ("Its ribbon could not be synced: …");
  - it keeps its instance, so Retry releases it first (TASK-271);
  - its `OnRevitStartup` does not run (`SyncAndStart`).
- **Where it is used:**
  - `FinishReload` (Reload, the update's loads);
  - `LoadAndRestore` (Enable, Retry);
  - each module in `ReloadAll`, which keeps its two phases (sync every module, then `OnRevitStartup` for those still Active), so the start order is unchanged.
- **UpdateModule:** the nothing-swapped reload had no catch, so a sync throw escaped; it now says "loaded again, but it then failed (…)". Its two other catches stay, as defensive backstops.
- **ReloadModule's leak warning** is composed from the final state, so it can no longer say "beside the new one" over a reload that failed.

## Verification
- **Standard on 2025, 2026 and 2027:** 1635/1635 headless on each year, 0 warnings, format clean (on the final commit).
- **In-Revit:** 55/55 on each year (on 8b151c3; the later commits change messages and logs only, and are covered headless).
- **Revit smoke on 2025, 2026 and 2027** (scripted: the RAD·kit ribbon and Module Management driven by UI Automation; branch build deployed):
  - Reload Modules, then Alpha's Reload, Disable and Enable;
  - no failure dialog, no sync or load failure in the log, Alpha's ribbon button back after Enable.
- **Tests:** 8 headless tests, each seen failing first. The two review-fix tests also fail with the Core change reverted.
- **AC#2 in Revit:** a sync throw cannot be triggered there; the headless tests are the evidence.

## Review (Pass 1)
- **Fixed:**
  - the nothing-swapped update's message, with a test (Important);
  - the leak warning's contradiction;
  - a duplicate log line;
  - the backstops are now named as defensive;
  - the plan now matches the code.
- **Drafted:** unguarded `HidePanels` throws in Reload Modules and Reload, the same class as this task (triaged below).
- **Noted, not changed:** in Debug, `LoadModuleIsolated`'s caught exception can keep a failed load in memory until a restart. The start-up scan has always behaved this way.

## Draft triage
- **The null-manifest overwrite → TASK-314** (Bug Fixes, low, post-v1). A `module.huml` that is just `null` drops the record's GUID. It is now caught as "Unexpected failure", but Retry cannot find the record.
- **Unguarded `HidePanels` → TASK-315** (Bug Fixes, medium, should-v1). One throw stops Reload Modules partway through unloading. It is the same class as TASK-308, so it ships with v1.
<!-- SECTION:FINAL_SUMMARY:END -->
