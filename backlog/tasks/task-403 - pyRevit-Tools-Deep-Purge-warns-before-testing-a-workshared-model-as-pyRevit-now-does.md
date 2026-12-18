---
id: TASK-403
title: >-
  pyRevit Tools: Deep Purge warns before testing a workshared model, as pyRevit
  now does
status: To Do
assignee: []
created_date: '2026-12-18T16:12:07Z'
updated_date: '2026-12-18T16:15:31Z'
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
- [ ] #1 In a model with a central, Deep Purge asks before testing, saying the tested items and the elements that use them stay checked out until a synchronise with relinquish, and does nothing on No; a model without a central is not asked; headless test on the decision
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
