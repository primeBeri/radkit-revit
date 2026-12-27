---
id: TASK-140
title: >-
  pyrevit-tools Wipe All Constraints fails on any model containing an
  undeletable constraint
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:36:22Z'
updated_date: '2026-12-06T13:22:31Z'
labels: []
milestone: m-19
dependencies: []
references:
  - >-
    ../radkit-module-pyrevit-tools/PyRevit.Modules.Tools.Project/Wipe/WipeAllConstraintsCommand.cs
priority: medium
type: bug
ordinal: 134000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Seen 2026-12-05 in Revit 2025.5 on the Snowdon Towers Sample Architectural model: Wipe All Constraints failed with "Failed to delete constraints: One or more of the elementIds cannot be deleted. Parameter name: elementIds" and removed nothing. Cause: `WipeAllConstraintsCommand` passes every OST_Constraints element to a single `doc.Delete(ICollection<ElementId>)`, which throws if ANY id is undeletable, so one bad element blocks the whole wipe. Probe via rvt-mcp (`DocumentValidation.CanDeleteElement`) on that model: 274 constraint elements, 132 undeletable: 72 are pinned members of groups (Dimension and LinearDimension), and 60 are Dimension elements outside groups and not pinned (owner not yet identified: sketch-, family- or system-owned are candidates). The command also prints one element link per constraint before deleting, and its summary reports `targetIds.Count` rather than what was actually removed. TASK-130 (output cap, Low, Mop-up) touches the same command; do them together if convenient. Code lives in the sibling repo ../radkit-module-pyrevit-tools.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Undeletable constraints are skipped, not fatal: the deletable ones are removed in one undoable transaction
- [x] #2 The confirm dialog and the summary report removed and skipped counts, with the skip reasons grouped (in group, pinned, other)
- [x] #3 On the Snowdon Towers sample, the command succeeds and removes the 142 deletable constraints
- [x] #4 The owner of the 60 undeletable non-group constraints is identified and recorded in the task notes
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
In ../radkit-module-pyrevit-tools, branch fix/task-130-140-wipe-constraints (from chore/task-121-radkit-module-plumbing; that repo has no remote, so no PR — local branch for the user).
1. (TDD) Revit-free core Wipe/ConstraintWipePlan: candidates (id, canDelete, inGroup, pinned) -> deletable ids, skipped grouped by reason (in group > pinned > other), confirm text and summary text. New headless test project PyRevit.Modules.Tools.Project.Tests (xunit.v3, VSTest mode — the repo has no global.json), all six configurations mapped in the sln.
2. WipeAllConstraintsCommand: classify with DocumentValidation.CanDeleteElement + GroupId + Pinned; confirm shows removed/skipped counts; delete only deletable ids in one transaction; summary reports constraints actually removed (deleted set ∩ deletable, HashSet) and skips by reason; no per-constraint links for deleted elements (TASK-130): link the skipped ones, capped.
3. Build both years; headless tests. AC3 (Snowdon Towers run) and AC4 (owner of the 60 non-group undeletables) need Revit: steps for the user.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Code in ../radkit-module-pyrevit-tools, local branch fix/task-130-140-wipe-constraints (commit b972ecc, based on chore/task-121-radkit-module-plumbing; that repo has no remote, so no PR — the user merges it locally). New Revit-free core Wipe/ConstraintWipePlan (TDD, 7 headless tests in the new PyRevit.Modules.Tools.Project.Tests project): candidates classified with DocumentValidation.CanDeleteElement + GroupId + Pinned; only deletable ids go to one Document.Delete in one transaction (AC1); confirm dialog and summary report removed/skipped counts with reasons grouped in-group > pinned > other (AC2); summary counts only planned ids among the returned deleted set. Added a global.json to that repo (SDK 10.0.404 + MTP runner, as RAD·kit) because an xunit.v3 project cannot run under VSTest-mode dotnet test on SDK 10. Verified: builds R25/R26 0 warnings; tests 7/7 both years. No Revit instance was available for AC3/AC4.
BLOCKED ON USER (AC3, AC4): 1) In ../radkit-module-pyrevit-tools merge fix/task-130-140-wipe-constraints (after chore/task-121-radkit-module-plumbing) and build 'Debug R25' (deploys to the Revit 2025 Modules folder). 2) Open the Snowdon Towers Sample Architectural model in Revit 2025.5, run Project > Wipe > All Constraints: the confirm should read 'Delete 142 of 274 constraint(s)' with '132 cannot be deleted ... (72 in a group, 60 other)' (AC2/AC3), the command succeeds, and the summary reports 142 removed. Undo afterwards if wanted. 3) AC4: for a few of the 60 'other' skipped constraints (linked in Output), Locate them and inspect the owner (OwnerViewId, whether it belongs to a sketch via the element's dependent/parent, or a family instance); record the owner here. Then check AC3/AC4, drop Blocker, mark Done.

AC3 verified by the user on 2026-12-06: Wipe All Constraints run on the Snowdon Towers sample worked as expected (deletable constraints removed, undeletable ones skipped, no failure). Still open: AC4 — identify the owner of the 60 undeletable non-group constraints and record it here.

AC4 (2026-12-06, read-only rvt-mcp probe of Snowdon Towers in Revit 2025.5; model not workshared, so not a checkout issue): all 60 undeletable non-group constraints are LOCKED Dimension elements with NO owner view whose references include <Sketch> lines — the locks created inside a host element's sketch. By what else they lock: 34 reference planes, 8 curtain wall mullions, 7 roofs, 4 stairs, 4 walls (profile sketches), 3 floors. Owner = the host element's Sketch; Revit only lets them be removed in Edit Sketch mode, so skipping them is correct. Optional refinement (not done, would need approval): a separate 'locked in a sketch' skip reason instead of 'other' (detectable as OwnerViewId invalid + a <Sketch> reference). Note: the model now reports 280 constraints (274 at the original probe), so the counts in AC3 vary with the file state.

Follow-up (2026-12-06, user-approved) on the same pyrevit-tools branch: 8a832a3 adds a 'locked in a sketch' skip reason (a dimension with no owner view referencing OST_SketchLines; precedence in a group > pinned > locked in a sketch > other) and its Output link says to use Edit Sketch on the host; 9/9 headless tests both years. f6ed32f adopts RAD·kit's .editorconfig and reformats whitespace only.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Wipe All Constraints no longer fails on a model with any undeletable constraint: a headless-tested ConstraintWipePlan deletes only constraints Revit allows (one undoable transaction) and reports removed and skipped counts with reasons (in a group / pinned / other) in the confirm dialog and summary. Verified by the user on Snowdon Towers (Revit 2025.5). The 60 'other' undeletables are sketch locks (locked dimensions owned by roof, floor, stair, wall and curtain-wall sketches), removable only in Edit Sketch mode.
<!-- SECTION:FINAL_SUMMARY:END -->
