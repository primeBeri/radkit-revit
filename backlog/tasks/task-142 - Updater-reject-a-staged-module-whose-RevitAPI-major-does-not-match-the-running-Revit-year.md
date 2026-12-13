---
id: TASK-142
title: >-
  Updater: reject a staged module whose RevitAPI major does not match the
  running Revit year
status: Done
assignee: []
created_date: '2026-12-05T23:15:14Z'
updated_date: '2026-12-10T03:06:33Z'
labels:
  - updater
  - should-v1
milestone: m-4
dependencies:
  - TASK-127
references:
  - src/RadKit.Revit.Core/Updates/UpdateStaging.cs
  - src/RadKit.Revit.Core/Loader/ModuleCompatibilityGate.cs
priority: low
ordinal: 32900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
TASK-127 made ModuleLoader reject a module whose assembly references a RevitAPI major other than the running year (ModuleCompatibilityGate.CheckRevitApiReference, metadata-only). The update path does not use it: UpdateStaging.CheckInstallable runs only the manifest gate and the entry-type check, so a wrong-year build (e.g. the Revit 2025 asset installed on 2026) can be staged and applied, and only fails at the next load, after the working version has been replaced. Rejecting it at stage time keeps the installed module intact and tells the user why. Depends on TASK-127 (PR #21) being merged.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A staged update whose assembly references a RevitAPI major other than the running year is rejected at stage, apply and reconcile, with the same message the loader gives
- [x] #2 The currently installed module is left untouched when the update is rejected
- [x] #3 A Revit-free assembly and an unknown running year (null) are still accepted
- [x] #4 Headless tests in UpdateStagingTests cover reject and accept, seen failing first
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-168 (PR #97) put CheckRevitApiReference into UpdateStaging.CheckInstallable, which stage, in-session apply and reconcile share, with the loader's message (AC#1, AC#2). TASK-125 adds the remaining tests (apply and reconcile refusals, Revit-free and unknown-year accepts) beside its SDK-gate tests at the same three points, and closes this task in the same PR (minor call).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:55Z

---

P0b backlog rewrite (2026-12 audit): kept unchanged (02). 06 §4 adds an implementation route: extract one ModuleInstallabilityCheck shared by load and stage (03 CQ-38), which makes this task and TASK-125 AC#2 one-line additions. TASK-125 must not depend on this task (06 CR-15).

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Done by TASK-168 (code) and TASK-125 (tests), in PR with TASK-125. UpdateStaging.CheckInstallable, which stage, in-session apply and start-up reconcile share, refuses a module whose assembly references another year's RevitAPI with the loader's message (TASK-168 put the call there; TASK-125 made it ModuleCompatibilityGate.CheckAssemblyReferences, shared with the loader). The installed module is untouched. UpdateStagingTests cover refusal at all three points with the installed folder byte-identical, plus a Revit-free module and an unknown year accepted. AC#4: TASK-168's stage-time test was seen failing first; the apply and reconcile cases passed on first run because the code had already landed, so they pin it rather than drive it.
<!-- SECTION:FINAL_SUMMARY:END -->
