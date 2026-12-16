---
id: TASK-373
title: >-
  Smoke leg 349: the Modules split button's menu no longer opens under UIA on
  Revit 2026
status: To Do
assignee: []
created_date: '2026-12-16T14:53:23Z'
labels:
  - bug
  - smoke
  - must-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 41710
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-367 (2026-12-16). Leg 349 fails both of its legs on 2026 at Open-Smoke349Menu: 'The Modules menu did not open (toggle state On; 0 popup(s); 0 element(s))'. It fails on master 9460a3b as well as on TASK-367's branch, so this is not the reorder. The panel-order check before it passes. Toggling the arrow (TogglePattern) sets the state On, but Revit shows no Popup window in the process. Suspects: a Revit 2026 update, or a change to Core's split button since TASK-349 (TASK-366 changed its menu icon). Leg 349 is RC-03 step 7 in the RC checklist, so it must work before rc.1. Next: check whether the Links pulldown still opens; compare the arrow's automation id and patterns with the leg's; try ExpandCollapsePattern or a click at the arrow's bounding rectangle.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
