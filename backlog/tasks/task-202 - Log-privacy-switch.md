---
id: TASK-202
title: Log privacy switch
status: To Do
assignee: []
created_date: '2026-12-07T09:12:00Z'
updated_date: '2026-12-07T09:14:39Z'
labels:
  - post-v1
milestone: m-21
dependencies:
  - TASK-042
references:
  - docs/audit/2026-12/06-roadmap.md
priority: low
type: feature
ordinal: 91300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Log lines written during command dispatch carry the Revit user name and the document title (`RadKitCommandProxy.cs:68-73`). Some practices will want those left out before logs are shared.

- **Tier (after decisions):** post-v1 · no criterion · Size S · Phase 1.1+ · Owner legs: none
- **Depends on:** TASK-042 (its trust section documents the switch)
- **Decisions applied:** none
- **Source:** 06 §3 N-59 (02 G-29)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 With a config switch on, log lines written during command dispatch omit or hash the Revit user name and the document title (headless over the enricher, `RadKitCommandProxy.cs:68-73`)
- [ ] #2 The trust section documents the switch
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
