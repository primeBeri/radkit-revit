---
id: TASK-404
title: >-
  pyRevit Tools: port pyRevit's Wipe Attached Constraints (constraints on the
  selected element)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T16:12:07Z'
updated_date: '2026-12-18T16:49:10Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41790
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.12. pyRevit's Wipe Attached Constraints (Wipe.pulldown/Wipe Attached Constraints.pushbutton/script.py:21-27, 53-67) deletes only the dimension constraints whose references include a selected element, listing each one, and alerts 'No attached_constraints found.' otherwise. Our WipeAllConstraintsCommand (ported before TASK-350) deletes every constraint in the model after a confirmation; gap-analysis.md wrongly listed it as pyRevit's command. Either port the selection-scoped command beside All Constraints, or record All Constraints as this port's own and pyRevit's as not ported (decide when planning).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Either pyRevit's selection-scoped Wipe Attached Constraints is ported beside All Constraints, or the gap analysis records it as not ported; the choice is recorded on the task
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
Self-approved (standing delegation). Decision: port it (fidelity is m-24's aim; small, and reuses ConstraintWipePlan). radkit-module-pyrevit-tools, branch feat/task-404-attached-constraints from feat/task-400-precheck-stored-patterns, local. (1) Headless first: AttachedConstraintsPlan (which constraints reference the selection, each once; pyRevit's listing). (2) WipeAttachedConstraintsCommand: project only, selection required, list, ConstraintWipePlan to skip protected ones, one transaction, no confirmation as pyRevit; share Candidate/WriteSkippedLinks with All Constraints. (3) module.huml in pyRevit's slot (third), All Constraints beside it; icon LinkVariantOff (pyRevit gives none); layout test. (4) Gap analysis. (5) Headless R25-R27, format; Revit 2026 smoke on a scratch Snowdon Towers copy.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Choice: ported, beside All Constraints (recorded as RAD·kit's own in gap-analysis.md). Module commit 3a94789 (branch feat/task-404-attached-constraints, local). Red first: AttachedConstraintsPlanTests did not compile (CS0246), then 4 tests green. All Constraints' candidate reading and skipped-link output became internal static helpers shared by both commands (behaviour unchanged). Verification: headless 352/352 on R25, R26, R27; 0 warnings each; format clean. Revit 2026.5 smoke on a scratch copy of Snowdon Towers Architectural (Viewer mode): stair 746421 selected in {3D} via rvt-mcp; Wipe > Attached Constraints run through UIA; Output listed the three attached constraints as pyRevit does, removed LinearDimension 1612765, skipped 1605315 and 1605317 as 'locked in a sketch' with links; rvt-mcp read back the same; no log warnings or errors; Revit closed, copy deleted. Seen: the Output trims the four-space indent on reference lines (cosmetic, kept). The new icon joins MANUAL-CHECKS item 2 (icons look check). Learning capture: nothing to record (the PowerShell parameter/variable case clash is already in session memory).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
pyRevit's Wipe Attached Constraints is ported. With elements selected in a project, Wipe > Attached Constraints lists every constraint that references them as pyRevit lists it (type, id, reference count, each reference's type, category and id, the selected one marked) and deletes them as one undo step, with no confirmation, as pyRevit. A constraint Revit will not delete (in a group, pinned, locked in a sketch) is skipped up front with a link and the reason, reusing All Constraints' plan. It sits in pyRevit's slot in the Wipe menu, with All Constraints, now recorded as RAD·kit's own, beside it; icon LinkVariantOff. Verified: headless 352/352 on R25-R27, 0 warnings, format clean; Revit 2026 smoke on a scratch Snowdon Towers copy (1 removed, 2 sketch locks skipped, read back). Module commit 3a94789, local only.
<!-- SECTION:FINAL_SUMMARY:END -->
