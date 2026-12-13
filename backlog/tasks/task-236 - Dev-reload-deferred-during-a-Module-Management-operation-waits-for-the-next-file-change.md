---
id: TASK-236
title: >-
  Dev reload deferred during a Module Management operation waits for the next
  file change
status: To Do
assignee: []
created_date: '2026-12-09T03:57:05Z'
updated_date: '2026-12-09T03:57:37Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 91700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-191 (production-readiness review, 2026-12-09). PendingReloadQueue defers without draining while IsOperationInProgress (INT-01, by design), but nothing re-raises the ExternalEvent when the operation ends. So a module rebuilt during a Module Management operation is prompted for only on some later FileSystemWatcher event, possibly never. Option: raise the dev-reload event once when the operation completes if the queue is non-empty.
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
created: 2026-12-09T03:57:37Z

---

Promoted from DRAFT-003 at TASK-191's finish (Claude, owner-delegated). post-v1: the behaviour is as designed (INT-01) and affects only the developer loop.

---
<!-- COMMENTS:END -->
