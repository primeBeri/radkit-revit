---
id: TASK-193
title: SelectFromList at scale
status: To Do
assignee: []
created_date: '2026-12-07T09:11:43Z'
updated_date: '2026-12-07T09:14:34Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 34000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25: `SelectFromList` gives each row its own Locate-button resource dictionary and neither virtualises nor debounces, which is slow on large lists such as 2,000 sheets (03 CQ-31).

- **Tier (after decisions):** should-v1 · V1-25 · Size M · Phase P2-P3 · Owner legs: AC#1's measurement
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-53 (03 CQ-31)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Opening and filtering with 2,000 sheets is measured in Revit before and after; target (06 proposal): the list opens in 1 s or less, and the filter settles within 300 ms of the last keystroke
- [ ] #2 Row Locate buttons share one `Wpf.Ui` dictionary instance
- [ ] #3 The rows use a virtualising ItemsControl
- [ ] #4 The filter is debounced
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
