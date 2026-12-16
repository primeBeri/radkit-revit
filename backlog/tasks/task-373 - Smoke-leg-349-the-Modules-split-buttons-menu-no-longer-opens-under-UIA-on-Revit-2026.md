---
id: TASK-373
title: >-
  Smoke leg 349: the Modules split button's menu no longer opens under UIA on
  Revit 2026
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T14:53:23Z'
updated_date: '2026-12-16T15:18:47Z'
labels:
  - bug
  - smoke
  - must-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41710
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-367 (2026-12-16). Leg 349 fails both of its legs on 2026 at Open-Smoke349Menu: 'The Modules menu did not open (toggle state On; 0 popup(s); 0 element(s))'. It fails on master 9460a3b as well as on TASK-367's branch, so this is not the reorder. The panel-order check before it passes. Toggling the arrow (TogglePattern) sets the state On, but Revit shows no Popup window in the process. Suspects: a Revit 2026 update, or a change to Core's split button since TASK-349 (TASK-366 changed its menu icon). Leg 349 is RC-03 step 7 in the RC checklist, so it must work before rc.1. Next: check whether the Links pulldown still opens; compare the arrow's automation id and patterns with the leg's; try ExpandCollapsePattern or a click at the arrow's bounding rectangle.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Leg 349 passes on every installed year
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
Task 1 (Trivial): Open-Smoke349Menu also looks for Revit's Popup under the main window, where Revit 2026.5 puts it (found by two probe runs). Task 2: validation, leg 349 on 2025, 2026 and 2027. Review: inline. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Probe 1: Revit was in front, and no Popup was at the top level. Probe 2: both menus open under the main window, Modules 3 items, Links 7. Verified: leg 349 PASS 3/3 rows on 2025, 2026 and 2027. A smoke-tool change only, so the headless suite and build are untouched (CI runs them). Learning capture: the wpf.md Pattern A line from TASK-366 already says a WPF menu sits under its window in the UIA tree; nothing new to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Smoke leg 349 passes again. It found Revit's ribbon menus only among the desktop's top-level windows, but on Revit 2026.5 an open menu's Popup sits under Revit's main window in the UIA tree. The leg now searches both places.

## Cause
Two probe runs on Revit 2026.5 showed the cause.
- Revit was the window in front, so focus was not the cause.
- After the arrow's toggle, the Modules menu (3 items) and the Links pulldown (7 items) were both open, under `ListBox < Popup < Revit's main window`.
- The desktop's top-level windows for the process were only the main window and a hidden WinForms helper.

TASK-366 found the same placement for a WPF menu in the Module Management window.

## Change
- `tools/smoke/legs/task-349.ps1`, `Open-Smoke349Menu`: Popups are taken from the desktop's children for the process and from the main window's children.
- The leg's header comment says where a menu's items are.
- No product code changes.

## Tests
- Leg 349 on Revit 2025, 2026 and 2027: 349-1, 349-2 and the year check PASS on each.
- Before the fix, it failed on 2026 on both TASK-367's branch and master 9460a3b.
<!-- SECTION:FINAL_SUMMARY:END -->
