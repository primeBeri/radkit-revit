---
id: TASK-236
title: >-
  Dev reload deferred during a Module Management operation waits for the next
  file change
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T03:57:05Z'
updated_date: '2026-12-16T16:16:22Z'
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

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Whether a reload raised during a Module Management operation is lost is settled in Revit
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Probe on Revit 2026 (one-off smoke leg, developer mode on, config.huml held aside and restored): Module Management open (a command's modal window), the Happy fixture's DLL rewritten. The watcher debounced and raised, but no prompt appeared in 25 s while the window was open; it appeared as soon as the window closed. Revit runs an ExternalEvent's Execute only outside a command, and every IsOperationInProgress holder (RunOperation, ReloadAll, InstallFromFileFlow, InstallAvailableFlow, UpdateModulesFlow) runs inside one, so Execute never sees the flag set and nothing is deferred and lost. No code change; DevReloadHandler's comment now says so.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T03:57:37Z

---

Promoted from DRAFT-003 at TASK-191's finish (Claude, owner-delegated). post-v1: the behaviour is as designed (INT-01) and affects only the developer loop.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Not a bug: no change needed. A reload raised during a Module Management operation is not deferred and lost. Revit runs the reload's ExternalEvent only after the command ends, by when the operation flag is clear. Probe on Revit 2026: the prompt waited while Module Management was open, then appeared when it closed. DevReloadHandler's comment records this, so the INT-01 deferral reads as a guard.
<!-- SECTION:FINAL_SUMMARY:END -->
