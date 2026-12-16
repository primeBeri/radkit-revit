---
id: TASK-360
title: 'Open Modules/Logs Folder: Process.Start unguarded and its Process not disposed'
status: To Do
assignee: []
created_date: '2026-12-16T02:58:18Z'
updated_date: '2026-12-16T03:32:18Z'
labels:
  - bug
  - post-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 90380
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-349 (Pass 1, out of scope). OpenModulesFolderCommand and OpenLogsFolderCommand call Process.Start(explorer…) with no try/catch: an unreachable folder (a UNC modules-directory offline) throws into Revit's generic External Command Failure dialog instead of a RAD·kit message. The returned Process is never disposed. Fix: match CoreLinkCommand (catch Win32Exception/InvalidOperationException, log, Result.Failed with a message; ?.Dispose()).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 An unreachable folder gives a RAD·kit message and a log line, not Revit's External Command Failure dialog (Win32Exception/InvalidOperationException caught, Result.Failed with a message)
- [ ] #2 The Process from Process.Start is disposed in both commands
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
