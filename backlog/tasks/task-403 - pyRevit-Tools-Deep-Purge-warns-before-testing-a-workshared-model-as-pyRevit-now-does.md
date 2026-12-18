---
id: TASK-403
title: >-
  pyRevit Tools: Deep Purge warns before testing a workshared model, as pyRevit
  now does
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T16:12:07Z'
updated_date: '2026-12-18T16:32:37Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: medium
ordinal: 41757
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.12 (audit against pyRevit develop f0e5556). pyRevit's Deep Purge (Project.panel/Wipe.pulldown/Deep Purge.pushbutton/script.py:53-66, called at :163; purge_probe.py:434-448; merged as pyRevit PR #4492, fix/4489-workshared-rollback) asks before testing when the model has a central: each tested item is deleted and rolled back, but Revit keeps it, and elements using it (title blocks, schedules, beams), checked out to the user, which a cancel does not release. Our DeepPurgeCommand.cs:60-64 goes straight to the check, so in a workshared model a user can silently end up holding many elements and blocking colleagues until they synchronise and relinquish. Port the confirmation (Core's Confirm), with pyRevit's wording adapted, only when the model has a central; headless test on the decision.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 In a model with a central, Deep Purge asks before testing, saying the tested items and the elements that use them stay checked out until a synchronise with relinquish, and does nothing on No; a model without a central is not asked; headless test on the decision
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
Self-approved (standing delegation). In radkit-module-pyrevit-tools, branch feat/task-403-deep-purge-workshared from feat/task-350.12-audit, local only. (1) Test first: DeepPurgePlan.NeedsCheckOutWarning(isWorkshared, isDetached) true only for workshared and not detached (pyRevit purge_probe.has_central), and DeepPurgePlan.CheckOutWarning(count) carries pyRevit's points: the count tested, the items and elements using them stay checked out, a cancel does not release them, every pass does it, how to release (synchronise and relinquish, or Relinquish on close). (2) DeepPurgeCommand asks once, after the kinds are chosen and before the first pass, as pyRevit (script.py:163): ui.Confirm, Continue/Cancel; Cancel returns Cancelled having tested nothing. (3) gap-analysis row: the To do becomes 'as pyRevit'. (4) Module suite R25-R27; Revit: the prompt needs a workshared central, so the in-Revit check is a smoke on a non-workshared model showing no prompt plus the headless decision; the workshared prompt goes to the owner's checks only if I cannot make a local central myself.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Done in radkit-module-pyrevit-tools, branch feat/task-403-deep-purge-workshared (from feat/task-350.12-audit; local only), commit d14125e. DeepPurgePlan.NeedsCheckOutWarning(isWorkshared, isDetached) and CheckOutWarning(count) with pyRevit's points (test first: red on the missing members, then green); DeepPurgeCommand asks once through Core's Confirm (Continue/Cancel) after the kinds are chosen and before the first pass, as pyRevit's script.py:163; gap-analysis row updated. Module suite 347/347 on R25, R26 and R27, 0 warnings, format clean. Revit 2026 by UI Automation only: a scratch sample copy with worksharing enabled (by rvt-mcp; its Save As central is refused as needing the user, so the session's own workshared, not-detached document stood in): Wipe > Deep Purge > Check for Unused shows the warning ('Deep Purge will test 179 items. …'), captured, and Cancel ends the command; the scratch copy was discarded unsaved. A fresh session on the plain sample (no rvt-mcp): no warning, the check runs to 'Deep Purge: 157 unused', cancelled; 0 log issues, Revit closed cleanly. Learning capture: one line in tools/smoke/README.md (a UIA call can fail while Revit's UI thread is busy: retry it as 'not yet'). Self-review inline (one Standard task).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Deep Purge now warns before testing a model attached to a central, as pyRevit does since its #4492: each tested item, and the elements that use it, stay checked out to the user after the rolled-back trial delete, and a cancel does not release them. The warning comes once, after the kinds are chosen, names the count, says how to release them, and Cancel ends the command having tested nothing. A detached or non-workshared model is not asked. Headless tests on the decision and wording; checked in Revit 2026 on a workshared and a plain model.
<!-- SECTION:FINAL_SUMMARY:END -->
