---
id: TASK-367
title: 'Core panel: About as the panel''s visual anchor'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T11:21:28Z'
updated_date: '2026-12-16T14:53:37Z'
labels:
  - ribbon
  - must-v1
milestone: m-20
dependencies: []
priority: low
type: enhancement
ordinal: 41650
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner's answer to MANUAL-CHECKS (TASK-349, 2026-12-16): 'I like it. I feel maybe the about button should either be the first or last button as a visual anchor.' Claude's call: last, so the panel reads Output Log, Modules, Links, About; About closes a panel, as in most applications' Help menus. The owner can say first instead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 About is the last button of the RAD·kit Core panel on every year
- [x] #2 The ribbon capture in both themes shows the new order
- [ ] #3 About is the last item of Core's panel, after Links, pinned by a test seen red first
- [ ] #4 Every statement of the panel's order (comments, RC checklist, smoke README and leg 349, CHANGELOG) says the new order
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
Task 1 (Trivial, TDD): CorePanelLayout puts About after Links. CorePanelLayoutTests pins the new order, red first. The order is swept through App's and CorePanelPlacement's comments, the RC checklist (RC-03 step 7, the Add-Ins fallback step), the smoke README and leg 349's check, and the CHANGELOG. Task 2: validation, R25/R26/R27, format, docs; smoke leg 349 on 2026 (it checks the live order). Review: inline against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red first: the order test failed against the old layout. Verified: R25/R26/R27 0 warnings, 2142/2142; format 0; docs no issues. Smoke leg 349 on 2026, run twice on the branch: the live panel-order check passed both times. The Modules menu step failed, and failed the same way on master 9460a3b, so it predates this change: TASK-373. Inline review against ribbon.md: a pure reorder; Revit's ribbon has no per-item positional limits here. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
About moves to the end of Core's panel: **Output Log, Modules, Links, About**. It is the panel's one coloured button, so it now closes the panel as its visual anchor (the owner's call).

## Change
- `CorePanelLayout.Items`: About now comes after the Links pulldown.
- The order is swept through `App`'s and `CorePanelPlacement`'s comments, the RC checklist (RC-03 step 7 and the Add-Ins fallback step), the smoke README row, smoke leg 349's order check, and the CHANGELOG.

## Tests
- `CorePanelLayoutTests.ThePanel_IsOutputLog_Modules_Links_About_InThatOrder`: red before the move, green after.
- R25, R26 and R27: 0 warnings, 2142/2142. Format and docs strict build pass.
- Smoke leg 349 on Revit 2026: the live panel-order check passed (Output Log, Modules, Links, About).
  - The leg's later step, opening the Modules split button's menu, fails. It fails on master 9460a3b in exactly the same way, so it predates this change. It is filed as TASK-373.

## Drafts / tasks
- TASK-373 (Bug Fixes, must-v1, medium): leg 349's Modules menu no longer opens under UI Automation on Revit 2026.
<!-- SECTION:FINAL_SUMMARY:END -->
