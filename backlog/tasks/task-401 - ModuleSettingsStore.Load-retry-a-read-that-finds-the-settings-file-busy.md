---
id: TASK-401
title: 'ModuleSettingsStore.Load: retry a read that finds the settings file busy'
status: To Do
assignee: []
created_date: '2026-12-18T15:46:06Z'
updated_date: '2026-12-27T17:48:26Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 41780
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.10 (Production Readiness Pass 1, M2). ModuleSettingsStore.Save waits out a busy file (WhileTheFileIsBusy for KeepOtherKeys, MoveIntoPlace), but Load reads once and falls back to the defaults on any IOException/UnauthorizedAccessException. Low risk: Load opens with FileShare.ReadWrite|Delete and writers replace the file by an atomic move, so another Revit session saving cannot fail the read; only an outside program holding the file exclusively (antivirus scan, a sync client) can. Then the module runs on defaults, and the next Save of that settings class writes those defaults over the owner's values. Fix: wrap Load's ReadText in WhileTheFileIsBusy too (same sharing-violation filter). Headless-testable with a FileStream held FileShare.None for ~300 ms.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 ModuleSettingsStore.Load waits out a file held exclusively by another process (the same busy filter and delay as Save) before falling back to the defaults; a headless test holds the file FileShare.None briefly and Load returns the saved values
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
