---
id: TASK-360
title: 'Open Modules/Logs Folder: Process.Start unguarded and its Process not disposed'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-16T02:58:18Z'
updated_date: '2026-12-16T03:47:46Z'
labels:
  - bug
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90380
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-349 (Pass 1, out of scope). OpenModulesFolderCommand and OpenLogsFolderCommand call Process.Start(explorer…) with no try/catch: an unreachable folder (a UNC modules-directory offline) throws into Revit's generic External Command Failure dialog instead of a RAD·kit message. The returned Process is never disposed. Fix: match CoreLinkCommand (catch Win32Exception/InvalidOperationException, log, Result.Failed with a message; ?.Dispose()).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A Modules or Logs folder that is not set or does not exist gives a RAD·kit message naming it, not Explorer's default folder (explorer.exe opens a default folder for a missing path and never throws), decided by a Revit-free check with headless tests
- [ ] #2 Process.Start failures are caught, logged and returned as Failed with a message; the returned Process is disposed; an opened folder is logged
- [ ] #3 Leg 360-1 runs Links › Open Logs Folder on every year: the log says it opened, an Explorer window shows the folder, and the leg closes it
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard, TDD): Revit-free FolderOpenCheck.Problem(label, path, exists) -> message or null; headless tests (unset, missing, present). Task 2 (Standard): abstract OpenFolderCommand : IExternalCommand (Label, Path), [Transaction] on each concrete class, names unchanged; check, Process.Start(explorer) in try/catch Win32Exception/InvalidOperationException, ?.Dispose(), log 'Folders: opened {Path}'. Task 3: validation R25/R26/R27 + format; leg 360-1 on every year. Review: inline self-review (<=3 Standard tasks). Learning capture. Self-approved (standing delegation). Premise corrected: explorer.exe does not throw for a missing path; it silently opens a default folder.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also in this branch (hygiene, from roadmap-status): --type bug on TASK-265/281/285/309/311/313/336/360 (labelled bug but untyped, so the bug-bar query missed them); TASK-265 priority low; TASK-359 placed post-v1, ordinal 90375 (it had no tier label).
<!-- SECTION:NOTES:END -->
