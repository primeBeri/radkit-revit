---
id: TASK-300
title: >-
  Module Management finds rows by GUID: a duplicate folder's row shares its
  actions with the owner's
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T02:04:50Z'
updated_date: '2026-12-16T05:08:16Z'
labels:
  - post-v1
  - ui
milestone: m-20
dependencies: []
priority: low
ordinal: 90190
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-171 (review Pass 1). RefreshRow, Disable, Enable and UpdateOne in ModuleManagementDialog look records up by GUID. With a duplicate folder (TASK-179, same GUID) the two rows are ambiguous for those actions. Remove is already keyed by the row's folder (TASK-171). Harmless today, since those actions are non-destructive and greyed for the Error duplicate, but keying every action by the row's record would remove the ambiguity.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each Module Management row keeps its own record; a change to a GUID redraws every row showing it, each from its own record (headless test on ModuleRowModel.RowsShowing)
- [x] #2 A duplicate copy in Error offers no Update, since Updates acts on the GUID's owner; an Active module whose GUID a copy shares still offers its update (headless tests)
- [x] #3 Reload and Disable/Enable stay keyed by GUID, already greyed on the duplicate's row (TASK-179/290); Remove stays keyed by folder (TASK-171)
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
Task 1 (Standard, TDD): ModuleRowModel.RowsShowing(rowRecords, guid) and Update gated like Disable (a non-owning Error copy offers none); ModuleManagementDialog's _rowControls carry the row's record instead of its GUID; RefreshRow redraws every row RowsShowing returns, each from its own record. Task 2: standard verification R25/R26/R27 + format. Review: inline self-review against wpf.md and ui-service.md. Self-approved (standing delegation). Premise: the ambiguity that mattered was RefreshRow pairing the first row with the GUID with the first record with it (separately), not the actions, which the row model already greys on the duplicate (except Update, now gated).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-105 Pass 1 found one more by-GUID lookup: ModuleManagementDialog.RefreshRow finds the row and record by GUID, so with duplicate folders it may refresh the wrong row (predates TASK-105).

Validation: R25/R26/R27 0 warnings, headless 2052/2052 each (floor 2052); format clean. Inline self-review against wpf.md (code-only window, no new bindings) and the load wall (selection logic in ModuleRowModel, headless). Smoke: not run; the dialog only redraws, the logic is headless-tested, and dialogs are outside the smoke tier's scope. Learning capture: nothing to record (the row model tests explain it). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
In Module Management, a duplicate module folder's row is no longer redrawn from the other folder's record, and a duplicate in Error no longer offers an Update that would act on the other folder.

## What changed
- **The fault.**
  - `RefreshRow(guid)` took the first row with the GUID and, separately, the first record with it.
  - A duplicate folder (TASK-179) shares its GUID with the owner, and the rows are sorted (by name or state) while `_modules` is not. So after a reload or a developer-mode refresh, a row could be redrawn with the other folder's state and buttons, and the other row was not redrawn at all.
- **Rows keep their own record.**
  - `_rowControls` stores each row's `ModuleRecordState` instead of its GUID.
  - `RefreshRow(guid)` redraws every row `ModuleRowModel.RowsShowing` returns, each from its own record. The records are mutated in place by the loader, so each is current.
- **Update is gated like Disable.**
  - A copy in Error that does not own its GUID offers no Update, because Updates acts on the GUID's owner. This is the reason TASK-290 already greyed Disable there.
  - An Active module whose GUID a copy shares still offers its update.
- **Unchanged.**
  - Reload and Disable/Enable stay keyed by GUID. The row model already greys them on the duplicate's row.
  - Remove stays keyed by the row's folder (TASK-171).

## Premise
The task said keying every action by the row's record would remove the ambiguity. The ambiguity that mattered was the redraw. The GUID-keyed actions go through the loader's GUID API and are already unavailable from the duplicate's row, except Update, which is now gated too.

## Tests
Headless (`ModuleRowModelTests`):
- `RowsShowing` is every row whose own record has the GUID, and none for `Guid.Empty`;
- a duplicate in Error offers no update;
- an Active module sharing its GUID still does.
<!-- SECTION:FINAL_SUMMARY:END -->
