---
id: TASK-307
title: >-
  A button that fails inside a panel built after start-up is reported built and
  never retried
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T05:32:07Z'
updated_date: '2026-12-16T04:52:38Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90230
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review minor 8; predates it). BuildPanel catches a per-button failure and only logs it; SyncModuleButtons reports the panel 'new panel built' (Applied) and Own records the whole config as built, so later syncs never plan that button again. Fix: BuildPanel returns its failed buttons; report them RestartRequired and leave them out of the materialised config.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A button that fails while a panel is built after start-up is reported RestartRequired on its own, beside 'new panel built' (in-Revit test)
- [x] #2 The failed button is left out of the panel's baseline, at start-up and after it, so the next sync builds it (headless planner test; in-Revit test: the next reload builds and registers it)
- [x] #3 The baseline copy keeps every PanelConfig property (headless test pins the property list)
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
Task 1 (Standard, TDD): RibbonSyncPlanner.Built(config, failed) -> the config without failed buttons (same instance when none); BuildPanel returns failed button names (and calls FaultForTest per button); the start-up and post-start-up builds MarkShown the reduced baseline; PanelBuildOutcome.FailedButtons; BuildNewPanels reports each RestartRequired. Headless tests on Built and the next plan; an in-Revit test (red against the old Core, then green). Task 2: validation R25/R26/R27 + format; in-Revit tier on 2026. Review: inline self-review against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2049/2049 each (floor 2049); format clean; strict docs build clean; in-Revit tier on 2026.5: red run with the three Core files reverted to master failed only the new test (67/68), green run 68/68. Inline self-review against ribbon.md: the keep/build decision stays in the planner (a button absent from the baseline is planned Build, headless-tested); the executor only reports what BuildPanel returns; MarkShown is the documented writer of Materialised. Learning capture: ribbon.md's baseline line extended (failed buttons are left out), since it claimed 'what was built' while recording the declared config. Smoke: not needed (the in-Revit tier drives the real build and sync). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A button that fails while its panel is built is now reported on its own, and the next reload builds it. Before, it was hidden behind "new panel built" and never tried again in the session.

## What changed
- **The fault.** `BuildPanel` caught a failed button and only logged it. The sync reported the panel as "new panel built" (Applied). Because the panel's baseline (`ModuleRibbonState.Materialised`) recorded the whole declared config, later syncs counted the button as built and never planned it again.
- **The fix.**
  - `BuildPanel` returns the names of the buttons that failed.
  - Both build paths, at start-up and after it (`BuildModuleRibbon`), record the panel's baseline without them, through `RibbonSyncPlanner.Built`, which is Revit-free.
  - The next sync sees those buttons as added and builds them. They are appended at the panel end, reported ApproximatelyPlaced.
  - `PanelBuildOutcome` carries the failed names, and `BuildNewPanels` reports each one RestartRequired ("could not be added in-session — restart Revit to apply") beside "new panel built".
- **Start-up too.** The task described panels built after start-up, but the start-up build had the same baseline, so a button that fails at start-up is now also retried by the next reload.
- **Seam and rule.** `RibbonBuilder.FaultForTest` is now also called for each button `BuildPanel` builds. `ribbon.md`'s baseline rule says failed buttons are left out.

## Tests
- Headless:
  - `Built` drops only the failed buttons and leaves the manifest's config unchanged;
  - with nothing failed, it returns the same instance;
  - `PanelConfig`'s property list is pinned, so a new property must be copied;
  - a button left out of the baseline is planned Build by the next sync.
- In-Revit: `ANewPanelsButtonThatFails_IsReported_AndTheNextSyncBuildsIt`. It failed against the old Core (67/68) and passes with the fix (68/68), on 2026.5.
<!-- SECTION:FINAL_SUMMARY:END -->
