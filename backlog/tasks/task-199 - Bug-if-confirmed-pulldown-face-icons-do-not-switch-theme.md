---
id: TASK-199
title: 'Bug (if confirmed): pulldown face icons do not switch theme'
status: To Do
assignee: []
created_date: '2026-12-07T09:11:54Z'
updated_date: '2026-12-07T09:14:33Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: task
ordinal: 33800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
03 CQ-42 reads the theme tracking as handling `PushButton` faces only, so a pulldown's face icon may not switch between dark and light. It has not been reproduced at runtime. It replaces TASK-101's theory, which 06 archives (CR-08).

- **Tier (after decisions):** should-v1 (bug if reproduced) · V1-31 · Size S · Phase P2 · Owner legs: the reproduction in Revit
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-54 (03 CQ-42; CR-08)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 In Revit, with AlphaModule's MoreTools2, the owner confirms or refutes that the pulldown face icon fails to switch theme
- [ ] #2 If confirmed, theme tracking accepts `RibbonButton` with one tracking store, and the task is typed `bug`
- [ ] #3 If not reproduced, the task is closed with the evidence
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
