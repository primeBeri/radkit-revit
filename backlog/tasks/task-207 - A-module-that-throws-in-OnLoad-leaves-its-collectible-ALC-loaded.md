---
id: TASK-207
title: A module that throws in OnLoad leaves its collectible ALC loaded
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T21:49:12Z'
updated_date: '2026-12-11T00:24:18Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-163
ordinal: 32850
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-161. `ModuleLoader.LoadModule` sets `record.LoadContext` and `record.Module` from the activator, then calls `OnLoad`; when `OnLoad` throws, `SetError` leaves both on the record and never unloads the ALC. A later `LoadModule` on the same record (the RolledBack path in `UpdateModule`, `EnableModule`, TASK-105's reload from Error) overwrites `record.LoadContext` without unloading it, so the failed attempt's ALC and its assemblies stay loaded for the session. Evidence: `ModuleLoader.cs` LoadModule step 5 catch (`SetError(record, $"Module threw during OnLoad(): ...")`), and `UpdateModule`'s rollback branch, which calls `LoadModule` again after `apply.Rollback()`. Reproducible headless: `ModuleLifecycleTests.UpdateModule_StagedVersionFailsToLoad_RollsBackToThePreviousVersion` with a WeakReference to the first ALC. Possible fix: unload (OnUnload is not owed: OnLoad failed) and null the record fields in the OnLoad catch. Not a release threat: one leaked ALC per failed load, in a shadow copy that is not the module directory.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan (with TASK-271, one branch; scratch plan207): invariant after any failed load step: record.Module set only while OnLoad has returned (OnUnload owed), record.LoadContext set only while its ALC is unreleased. Task 1 (this task): release the ALC where the load fails (OnLoad catch without OnUnload; LoadModuleIsolated catch with OnUnload; ReflectionModuleActivator unloads its own ALC on failure; ReleaseFailedLoad keeps the weak ref on a missed wait so no live copy is deleted). Task 2: TASK-271. Then standard verification, the in-Revit integration tier, Pass 1 review, learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor call: done together with TASK-271 (adjacent ordinals, one shared release helper).

Measured (headless, real activator, HappyFixtureModule.dll with a missing entry type): the ALC the activator creates and abandons on a throw is collected with no Unload() call once nothing references it (it left AssemblyLoadContext.All within the polling loop, before any fix). So the activator needs no change; the leak is the record keeping LoadContext/Module after the failure. Dropped that part of the plan (and the ALC name that made it observable).

Pass 1 review (2026-12-10): M-1 fixed: a release, hit or miss, never drops an older ALC still alive from LoadContextWeakRef (test: ReloadModule_OldAlcOutlivesItsUnload_ThenTheNewLoadFails_TheOldOneStaysTracked). M-3 (start-up cost of the 3-pass wait per failed OnLoad): measured in the smoke leg before deciding; see the smoke note. Pre-existing findings to drafts: DRAFT-002, DRAFT-003, DRAFT-004.

Revit checks, 2026-12-11 (Claude, after the owner's Autodesk sign-in): in-Revit tier 44/44 on 2025, 2026 and 2027 (the first 2026 run failed Load_ThrowingModule_LandsInError_WithoutTakingDownHostOrPeers, a stale expectation of the kept OnLoad exception, fixed in 4a06b20); smoke 162-2 and 207-1 PASS on every year (207-1: kept (pinned), release 208-261 ms of start-up); standard verification on the merged branch: 1408 tests on each year, 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T23:29:38Z

---

From TASK-145 Pass 2 review (residual, Minor): the new per-module catch in ModuleLoader.LoadAllWithoutStartup can still be reached after State = Active if CommandRegistry.RegisterModuleAlc / RegisterModuleServices throws; the module would then sit in Error with its ALC loaded and OnLoad already run. Very unlikely; same family as this task, so handle it here rather than in TASK-145.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A failed load now releases its collectible ALC, and an instance in Error is given OnUnload. TASK-207: after LoadModule returns, a record left in Error that still holds its ALC is released (no OnUnload when OnLoad threw; OnUnload when a throw came after it returned), and its shadow copy deleted once collected. Pre-existing bug fixed: ReleaseFailedLoad read record.LoadContext in the frame that waited, pinning the ALC, so it never collected (measured headless); the read is now the NoInlining HoldsLoadContext, and a missed wait keeps LoadContextWeakRef (never dropping an older live one) so HoldsLoadedCode stays true and the copy is kept. TASK-271: Disable, Reload Modules and an inactive update (after CheckStaged, inside the staging lock) hide, unregister and release an instance whose OnRevitStartup threw, OnUnload included; IRadKitModule's remarks say so. The activator needed no change (an unreferenced collectible ALC is collected). Verification: standard on R25/R26/R27, 1396 tests each, 0 warnings, format clean. Review: Pass 1 (1 Important, 6 Minor; fixed, M-2 accepted), re-check PASS, Pass 2 suggestions 1-5 applied. Follow-ups: TASK-292, TASK-293; TASK-267 noted. Owed: the in-Revit tier and smoke legs 162-2 and 207-1 (with M-3's start-up timing), blocked tonight by Revit's Autodesk sign-in on every year.
<!-- SECTION:FINAL_SUMMARY:END -->
