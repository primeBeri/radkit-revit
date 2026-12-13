---
id: TASK-288
title: Updates are offered to a refused duplicate-identity module folder
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T16:29:55Z'
updated_date: '2026-12-12T17:26:08Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33599
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-173 (Pass 1 O-1). A second folder whose id is already owned is refused by ModuleIdentity.FindConflict and set to Error (ModuleLoader.cs ~950-955; SetError keeps its Manifest), but InstalledModuleVersion.From includes it, so UpdateChecker.Compare offers it the id's update: Update Modules then stages and swaps the duplicate's folder (UpdateModulesFlow ApplyUpdates picks the record by GUID). Pinned in passing by UpdatePlannerTests.CheckAndPlan_ARefusedDuplicateFolder_GivesTheIdNoSecondGuid (comment). Fix: exclude records refused for identity from the update snapshot; they have no identity to update.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 InstalledModuleVersion.From leaves out a record refused for identity (a later folder whose GUID or id an earlier folder owns, as ModuleIdentity decides at scan), so no update is offered to it and Update Modules never swaps its folder
- [x] #2 The TASK-173 residual: with folder 1 (x, GUID A), folder 2 (y, GUID A, refused) and folder 3 (y, GUID C), the snapshot holds folders 1 and 3, so CatalogueFilter takes folder 3 as y's owner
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
Self-approved (owner's standing delegation; usage floor ok, 18% left, floor 4.7%).
Task 1 (Standard, TDD; rules: updater-sources.md, loader.md): in InstalledModuleVersion.From, drop a record for which ModuleIdentity.FindOwner(manifest, the records before it in snapshot order) is not null: the same rule, over the same order, as the scan's FindConflict (SnapshotModules keeps scan order). Recomputed rather than a new record flag: no new state to keep in step. Tests in UpdatePlannerTests: id duplicate and GUID duplicate left out; the three-folder residual; update the comment in CheckAndPlan_ARefusedDuplicateFolder_GivesTheIdNoSecondGuid.
Task 2: standard verification; inline review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also fixes (TASK-173 re-check residual): CatalogueFilter.Partition takes the first installed module per id as its owner. That is ModuleIdentity.FindOwner's owner except when that first folder was itself refused as a GUID duplicate (ModuleIdentity.cs ~46-48): e.g. folder 1 id x GUID A, folder 2 id y GUID A (refused, Error, owns nothing), folder 3 id y GUID C (y's real owner) -> owners['y'] is folder 2, so a genuine path entry for y (sidecar C) is dropped with a conflict note and one with sidecar A is kept. Leaving identity-refused records out of InstalledModuleVersion.From fixes both.

Triage (Claude, TASK-173 finish): Bug Fixes, should-v1, low. Rare (needs a duplicate-identity folder, which the user already sees as an Error), but Update Modules swapping a refused folder's content is wrong, and it also closes the TASK-173 residual. Small: filter InstalledModuleVersion.From.

Standard verification: 1813 on each year, 0 warnings, format clean. Inline review against updater-sources.md and loader.md: From takes the full snapshot (any state) as 'earlier', as the scan's RecordsBefore does; SnapshotModules keeps _modules' scan order. O(n^2) over a few dozen records, off the hot path. No doc states the old behaviour. Learning capture: enforced by tests; nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
InstalledModuleVersion.From now leaves out a module folder refused at scan because an earlier folder owns its GUID or id. Such a folder keeps its manifest in Error, so it used to be offered the id's update, and Update Modules would stage and swap the refused folder; it also made CatalogueFilter take a refused folder as an id's owner (the TASK-173 residual). The filter applies ModuleIdentity.FindOwner to the records before each one in the snapshot, the same rule over the same scan order as the loader's FindConflict, so no new record state is kept in step. Two new tests (id and GUID duplicates; the three-folder residual), seen failing first. Standard verification on all three years (1813 each).
<!-- SECTION:FINAL_SUMMARY:END -->
