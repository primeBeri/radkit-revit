---
id: TASK-204
title: 'Spike: opt-in signed-module verification'
status: To Do
assignee: []
created_date: '2026-12-07T09:12:04Z'
updated_date: '2026-12-07T09:14:37Z'
labels:
  - post-v1
milestone: m-6
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: low
type: spike
ordinal: 90300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Modules are activated without any signature check; TASK-042's trust model documents this for 1.0. Split from TASK-042.

- **Tier (after decisions):** post-v1 · no criterion · Size S · Phase 1.1+ · Owner legs: none
- **Depends on:** none
- **Decisions applied:** none (decision-003 keeps all signing work after 1.0)
- **Source:** 06 §3 N-57 (02 TASK-042 split)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A spike evaluates checking an Authenticode or strong-name signature before activation, under an opt-in flag that sends an unverified module to Error
- [ ] #2 A go/no-go recommendation and a rough effort are recorded, including the stage-time check
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
