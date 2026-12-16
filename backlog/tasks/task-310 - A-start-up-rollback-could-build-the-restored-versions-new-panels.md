---
id: TASK-310
title: A start-up rollback could build the restored version's new panels
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T05:32:08Z'
updated_date: '2026-12-16T17:30:30Z'
labels:
  - ribbon
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 92110
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review out-of-scope c). In the after-start-up rollback the sync gets a UIControlledApplication, so SyncModuleButtons reports every panel the failed version lacked as 'new panel cannot be created in this context' (RestartRequired). During OnStartup panels can be created. BuildModuleRibbon could take the create-tab and create-panel delegates, as TryEnsureTabExists already does, so that path builds them.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A start-up rollback (after start-up) builds the restored version's panels that the failed version lacked, during OnStartup, instead of reporting them as needing a restart
- [x] #2 A sync that has neither a UIApplication nor a UIControlledApplication still reports the new panels as needing a restart
- [x] #3 Smoke leg 162-5 checks the restored panel is present at the first start, on every installed year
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
Task 1 (Standard): BuildModuleRibbon takes a RibbonHost (createTab/getPanels/createPanel delegates) built from either application; the UIApplication overload stays for its callers; BuildNewPanels builds from either. Tier: Revit-bound (RibbonPanel, UIControlledApplication cannot be made in tests), so the test is smoke leg 162-5, changed first and seen failing on master. Task 2: verification on three years plus leg 162 on each installed year. Review: inline against ribbon.md and updater.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: leg 162 (all five legs) PASS on Revit 2025, 2026 and 2027 with the fix; 162-5 seen failing on master's code on 2026 first. Headless R25/R26/R27 2163/2163 before the rebase onto #86 (no headless change; floor stays 2175), zero warnings; format and docs clean. In-Revit tier on 2026: 76/76. Inline review against ribbon.md: its RestartRequired line reworded; updater rules name nothing changed. Learning capture: nothing beyond the rule wording.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A start-up rollback now builds the panels the restored version has and the failed one lacked, instead of telling the user to restart Revit.

## Why
The after-start-up rollback syncs the restored version's ribbon with the start-up `UIControlledApplication`. `BuildNewPanels` built only from a `UIApplication`, so every panel the failed version lacked was reported as "new panel cannot be created in this context", needing a restart. But the rollback runs during `OnStartup` (the `CommitStartupUpdates` step), when panels can still be created.

## Change
- `RibbonBuilder` has a private `RibbonHost`: the three ribbon calls a build makes (create a tab, list a tab's panels, create a panel), built from either application.
  - `BuildModuleRibbon(record, UIApplication, only)` keeps its signature for its callers and hands over a host.
  - `BuildNewPanels` builds from either application. With neither, it still reports the panels as needing a restart.
- Only the after-start-up rollback syncs with the start-up application. Every other sync is in-session, with a `UIApplication`, so nothing else changes.
- Doc comments in `RibbonBuilder` and `ModuleLoader.RestartNote`, the `ribbon.md` restart-tier line and the smoke README row are updated.

## Tests
The path is Revit-bound: `RibbonPanel`, and a `UIControlledApplication` can't be made in a test. So the test is smoke leg 162-5, changed first.
- It now checks that start 1 asks for no restart and shows the restored panel.
- It failed on master's code on Revit 2026: the log asked for a restart, and the panel was absent.
<!-- SECTION:FINAL_SUMMARY:END -->
