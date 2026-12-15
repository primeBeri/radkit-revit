---
id: TASK-353
title: >-
  Spike: can a RAD·kit button stay usable while a Revit command such as Wall
  runs?
status: To Do
assignee: []
created_date: '2026-12-15T17:15:06Z'
updated_date: '2026-12-15T17:35:56Z'
labels:
  - ribbon
  - spike
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 91950
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner, 2026-12-15 (RC-83 step 5, by hand on 2026): while Wall runs, the RAD·kit tab is disabled, as are most add-ins' buttons. Some add-ins' buttons and some built-in commands stay clickable. The owner asked whether an API setting keeps a button active during a modelling command.

What the documentation says: "When no other commands or edit modes are active in Revit, registered external commands are enabled" (Revit API guide, External Commands). `IExternalCommandAvailability.IsCommandAvailable` can only narrow availability; nothing documented widens it.

The likely explanation for the add-ins that stay live is that they build their buttons with AdWindows (`Autodesk.Windows.RibbonButton` with their own `CommandHandler`), not as external commands. Revit doesn't grey those out. Their click still runs outside an API context, so any Revit work must go through an `ExternalEvent`, which runs only once Revit is idle. Mid-Wall, Revit may not be idle at all.

Spike questions:
1. Find one such add-in on this machine and confirm how it builds its buttons.
2. Does an ExternalEvent raised mid-Wall run before Wall ends?
3. Does a built-in tool's click end Wall first, and could a RAD·kit button do the same?
4. Is the benefit worth a second button kind in RibbonBuilder?
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The spike answers questions 1-4 from evidence on at least one Revit year and recommends build or drop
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
Owner, 2026-12-15: not wanted. A Shift-click mid-command is very unlikely to be needed, and pyRevit doesn't offer it either. Archived without a spike.
<!-- SECTION:NOTES:END -->
