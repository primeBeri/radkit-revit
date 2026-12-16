---
id: TASK-301
title: >-
  The disabled-modules list is read-modified-written without a cross-process
  lock
status: To Do
assignee: []
created_date: '2026-12-11T02:04:51Z'
updated_date: '2026-12-16T00:08:22Z'
labels:
  - bug
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-171 (review Pass 1). Disable, Enable, Remove and FinishPendingRemovals load the year's disabled-modules.txt, change it and save it. Two same-year Revits doing so at once can lose one's change, and a failed Load is saved back as an empty set. The pattern predates TASK-171. Consider the staging lock or an atomic write with retry.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
