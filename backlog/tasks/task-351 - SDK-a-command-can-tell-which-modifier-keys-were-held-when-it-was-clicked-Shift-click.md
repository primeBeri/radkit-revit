---
id: TASK-351
title: >-
  SDK: a command can tell which modifier keys were held when it was clicked
  (Shift-click)
status: To Do
assignee: []
created_date: '2026-12-15T12:07:57Z'
updated_date: '2026-12-15T12:20:34Z'
labels:
  - sdk
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
priority: medium
type: feature
ordinal: 41705
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while planning the pyRevit Pick port (2026-12-15). pyRevit gives a command an alternative behaviour when it is Shift-clicked; its Pick tools, for example, add to the selection. A RAD·kit command cannot tell which modifier keys were held when its button was clicked. The Pick port needs this, so the owner chose that it forces the question.

This is new SDK surface: it falls under compatibility.md's freeze, and it has to be designed before 1.0's baseline (TASK-131).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A RadKitCommandBase command can read whether Shift, Ctrl and Alt were held when its ribbon button was clicked, including for an item in a pulldown or split button
- [ ] #2 The fakes let a headless test run a command as if Shift-clicked
- [ ] #3 The new members are in PublicAPI.Unshipped and documented in command-authoring.md, with a note on how Revit's own Shift-click behaviour interacts
- [ ] #4 In-Revit or smoke evidence on every year: a Shift-click and a plain click reach the command differently
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-15: the owner made every v1 action must-v1 and asked for Shift-click in v1.
<!-- SECTION:NOTES:END -->
