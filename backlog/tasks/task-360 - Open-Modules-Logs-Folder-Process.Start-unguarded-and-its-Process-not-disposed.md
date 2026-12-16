---
id: TASK-360
title: 'Open Modules/Logs Folder: Process.Start unguarded and its Process not disposed'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T02:58:18Z'
updated_date: '2026-12-16T04:02:39Z'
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
- [x] #1 A Modules or Logs folder that is not set or does not exist gives a RAD·kit message naming it, not Explorer's default folder (explorer.exe opens a default folder for a missing path and never throws), decided by a Revit-free check with headless tests
- [x] #2 Process.Start failures are caught, logged and returned as Failed with a message; the returned Process is disposed; an opened folder is logged
- [x] #3 Leg 360-1 runs Links › Open Logs Folder on every year: the log says it opened, an Explorer window shows the folder, and the leg closes it
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard, TDD): Revit-free FolderOpenCheck.Problem(label, path, exists) -> message or null; headless tests (unset, missing, present). Task 2 (Standard): abstract OpenFolderCommand : IExternalCommand (Label, Path), [Transaction] on each concrete class, names unchanged; check, Process.Start(explorer) in try/catch Win32Exception/InvalidOperationException, ?.Dispose(), log 'Folders: opened {Path}'. Task 3: validation R25/R26/R27 + format; leg 360-1 on every year. Review: inline self-review (<=3 Standard tasks). Learning capture. Self-approved (standing delegation). Premise corrected: explorer.exe does not throw for a missing path; it silently opens a default folder.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also in this branch (hygiene, from roadmap-status): --type bug on TASK-265/281/285/309/311/313/336/360 (labelled bug but untyped, so the bug-bar query missed them); TASK-265 priority low; TASK-359 placed post-v1, ordinal 90375 (it had no tier label).

Validation: R25/R26/R27 0 warnings, headless 2037/2037 each (floor 2037), format clean, strict docs build clean. Leg 360-1 PASS on 2025.5, 2026.5, 2027.3 (5/5 each). First run FAILed on the window check only: the smoke machine uses a replacement file manager, which takes over explorer.exe and opened its own windows titled 'Logs'; the leg now looks for any new top-level window titled after the folder, and the three windows the failing run left were closed. Inline self-review against commands.md and the load wall: FolderOpenCheck is Revit-free; command names unchanged; [Transaction] on each concrete class; an unset folder now returns Failed with a message instead of a silent Succeeded (intended). Learning capture: nothing to record (the explorer.exe behaviour is in FolderOpenCheck's doc comment, the file-manager allowance in the leg's header). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Links › Open Modules Folder and Open Logs Folder now say why they cannot open a folder, instead of opening a different one.

## What changed
- **The fault.** `explorer.exe <folder>` never fails for a missing path: it opens a default folder. Pass 1 of TASK-349 assumed `Process.Start` would throw, but the user would really have seen the wrong folder and no message.
  - A folder that is not set also returned Succeeded and did nothing.
- **The fix.** A Revit-free `FolderOpenCheck` decides first, with headless tests:
  - not set: "RAD·kit has no Logs folder set. It is set in config.huml.";
  - missing: "The Modules folder does not exist: {path}".
  - The command returns Failed with that message, so Revit shows it, and logs a warning.
- **The launch.** Both commands share `OpenFolderCommand` (raw `IExternalCommand`):
  - `Process.Start` failures are caught and reported;
  - the Process is disposed;
  - an opened folder is logged as `Folders: opened {Folder}`.
  - Each concrete class keeps its name, which the layout and Revit bind to, and its own `[Transaction]`.
- **New leg 360-1** runs Links › Open Logs Folder. It checks the log line and a new window titled after the folder, then closes that window.
  - It allows for whichever file manager handles `explorer.exe`, Explorer or a replacement.
- **Docs.** The smoke README, rc-checklist RC-03 step 8 and its leg index, and the CHANGELOG are updated.
- **Backlog hygiene from `roadmap-status.ps1`:**
  - eight bug-labelled tasks were not typed `bug`, so the bug-bar query missed them; they are typed now;
  - TASK-265 has a priority (low);
  - TASK-359 is placed post-v1.

## Notes
- The task's original ACs assumed an exception. They were restated before the work began (the premise is above).
- Review: inline self-review (two Standard tasks), against `commands.md` and the load wall.
<!-- SECTION:FINAL_SUMMARY:END -->
