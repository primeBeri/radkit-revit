---
id: DRAFT-002
title: >-
  The core-apply journal does not record the install folder, so recovery can
  restore one layout's backup into another
status: Draft
assignee: []
created_date: '2026-12-11T14:49:29Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-262 (Production Readiness, pre-existing, out of scope). A journal from an apply in one layout (the dev deploy to Addins\{year}) is recovered by whichever Bootstrap starts next, which may be the ApplicationPlugins bundle's; RestoreBackup then copies the first layout's backup into the other folder. TASK-262's bootstrap= line keeps the install whenever the two Bootstraps differ, which covers every release case; what remains is a developer switching between a dev deploy and a bundle built from the same commit (identical deterministic Bootstrap) while a start-failed journal is pending. Fix if wanted: an install= line, frozen with the journal at 1.0.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
