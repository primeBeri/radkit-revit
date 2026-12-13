---
id: TASK-271
title: >-
  A module whose OnRevitStartup throws is never given OnUnload, so what OnLoad
  subscribed stays live
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T05:23:07Z'
updated_date: '2026-12-11T00:24:18Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: medium
type: bug
ordinal: 32860
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-185 (end-of-plan review). An instance in Error (OnRevitStartup threw after OnLoad subscribed events) never receives OnUnload: DisableModule's Error branch only hides panels (ModuleLoader.cs ~813), ReloadAll unloads only Active modules, and App.OnShutdown calls only Active modules. ReleaseFailedLoad already calls OnUnload for the update-rollback case. Possible fix: call OnUnload on an Error instance whose OnLoad succeeded, on Disable, Reload and from Error. Related: TASK-207 (the OnLoad-throw ALC leak). Documented for authors in IRadKitModule's lifecycle remarks meanwhile.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An instance whose OnLoad succeeded but which is in Error receives OnUnload when it is disabled, reloaded or replaced, and its ALC is unloaded (headless ModuleLifecycleTests)
- [x] #2 IRadKitModule's lifecycle remarks are updated to match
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
Done with TASK-207 on fix/task-207-271-failed-load-release. Task 2: DisableModule's Error branch, ReloadAll (Error records holding code) and UpdateInactiveModule (before its HoldsLoadedCode check) hide panels, unregister and release the instance, OnUnload included; IRadKitModule's lifecycle remarks say when OnUnload runs.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Pass 1 review (2026-12-10): I-1 fixed: UpdateInactiveModule releases an Error instance only after CheckStaged, inside the staging lock (tests: a rejected update / a held lock leave the instance alone). Minor call on M-2: the Updates window still predicts 'applies at the next Revit start' for an Error module whose OnRevitStartup threw, although the release may now let it apply in session. Kept: that is the conservative prediction, it is what happens in Revit whenever the exception logger pins the ALC, and the outcome message reports what really happened.

Revit checks, 2026-12-11 (Claude, after the owner's Autodesk sign-in): in-Revit tier 44/44 on 2025, 2026 and 2027 (the first 2026 run failed Load_ThrowingModule_LandsInError_WithoutTakingDownHostOrPeers, a stale expectation of the kept OnLoad exception, fixed in 4a06b20); smoke 162-2 and 207-1 PASS on every year (207-1: kept (pinned), release 208-261 ms of start-up); standard verification on the merged branch: 1408 tests on each year, 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A failed load now releases its collectible ALC, and an instance in Error is given OnUnload. TASK-207: after LoadModule returns, a record left in Error that still holds its ALC is released (no OnUnload when OnLoad threw; OnUnload when a throw came after it returned), and its shadow copy deleted once collected. Pre-existing bug fixed: ReleaseFailedLoad read record.LoadContext in the frame that waited, pinning the ALC, so it never collected (measured headless); the read is now the NoInlining HoldsLoadContext, and a missed wait keeps LoadContextWeakRef (never dropping an older live one) so HoldsLoadedCode stays true and the copy is kept. TASK-271: Disable, Reload Modules and an inactive update (after CheckStaged, inside the staging lock) hide, unregister and release an instance whose OnRevitStartup threw, OnUnload included; IRadKitModule's remarks say so. The activator needed no change (an unreferenced collectible ALC is collected). Verification: standard on R25/R26/R27, 1396 tests each, 0 warnings, format clean. Review: Pass 1 (1 Important, 6 Minor; fixed, M-2 accepted), re-check PASS, Pass 2 suggestions 1-5 applied. Follow-ups: TASK-292, TASK-293; TASK-267 noted. Owed: the in-Revit tier and smoke legs 162-2 and 207-1 (with M-3's start-up timing), blocked tonight by Revit's Autodesk sign-in on every year.
<!-- SECTION:FINAL_SUMMARY:END -->
