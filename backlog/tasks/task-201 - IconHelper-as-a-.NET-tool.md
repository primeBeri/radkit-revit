---
id: TASK-201
title: IconHelper as a .NET tool
status: To Do
assignee: []
created_date: '2026-12-07T09:11:58Z'
updated_date: '2026-12-07T09:14:39Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: low
type: enhancement
ordinal: 91400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Authors outside a RAD·kit clone cannot run the IconHelper. The template ships pre-generated icons, so no 1.0 criterion needs this (06 appendix A8); it returns as Should only if the owner widens V1-25.

- **Tier (after decisions):** post-v1 · no criterion · Size S · Phase 1.1+ · Owner legs: none
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-44 (05 P-07, A-13; 01 L-11)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 IconHelper packs with `PackAsTool` and is published with the SDK
- [ ] #2 The author docs show it in use without a RAD·kit clone
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
