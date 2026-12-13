---
id: DRAFT-003
title: >-
  An entry-type constructor that throws leaves record.Error holding module
  frames, pinning the abandoned ALC
status: Draft
assignee: []
created_date: '2026-12-10T18:57:19Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-207 (Pass 1 review). When the activator's CreateInstance throws, record.Error holds a TargetInvocationException whose inner stack trace has module frames, so the ALC the activator abandoned cannot collect until the record's next load. TASK-207 measured collection only for a missing entry type (no module frames). Fix: null record.Error on that path too (ErrorMessage keeps the reason), and a headless test with a real fixture whose constructor throws.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
