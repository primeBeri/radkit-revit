---
id: TASK-230
title: >-
  RevitHost.WhenReady: route a deferred start-up failure to the module's Error
  state and update rollback
status: To Do
assignee: []
created_date: '2026-12-09T01:32:18Z'
updated_date: '2026-12-09T01:39:38Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-150 (Pass 1 review I2(i)/(ii)). The deferred start-up call runs after OnRevitStartup returns: a throw is logged (TASK-150) but the module stays Active, and CommitStartupUpdates (TASK-162) has already committed an update whose real start-up work is deferred. TASK-150 documents it (make WhenReady the last statement) and cancels the call when the ALC unloads. A fix needs Core to observe the deferred call (SDK->Core plumbing: IVT or a Core-registered sink); WhenReady's signature (void, required logger) stays as frozen. Candidate for TASK-186 (contract semantics) or post-1.0.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T01:39:38Z

---

Triage (TASK-150): Ideas, post-v1. Internal plumbing only: WhenReady's frozen shape (void, required logger) does not block it, and TASK-150 documents the limit (make WhenReady the last call) and closes the real defect (stale handler after rollback). Revisit with TASK-186 if the owner wants it before 1.0.

---
<!-- COMMENTS:END -->
