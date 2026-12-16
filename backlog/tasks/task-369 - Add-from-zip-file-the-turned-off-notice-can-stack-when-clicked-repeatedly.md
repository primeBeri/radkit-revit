---
id: TASK-369
title: 'Add from zip file: the turned-off notice can stack when clicked repeatedly'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T11:54:38Z'
updated_date: '2026-12-16T16:16:23Z'
labels:
  - bug
  - ui
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: bug
ordinal: 94440
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-366 (Pass 1, out of scope, pre-existing). ModuleManagementDialog.InstallFromFile shows the machine-policy 'turned off' TaskDialog before _operationInProgress is set, so repeated clicks can stack copies of that dialog.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Whether a user can stack the dialog is settled in Revit
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Probe on Revit 2026 (UI Automation, one-off leg; Remove's confirmation, which has the same ordering as the turned-off notice; answered No): the confirmation's owner is the Module Management window, which Windows disables while it is up (IsWindowEnabled false). A mouse click or key press cannot reach it. A second confirmation did open, but only through UIA's Invoke, which bypasses the Win32 disabled state (WPF's UIA peer still reports IsEnabled true). Not reachable by a user's input, so no change.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Not a bug for a user: no change. Revit's TaskDialog takes Module Management as its owner, and Windows disables an owner while its modal child is open, so repeated clicks cannot reach the Add menu. Probe on Revit 2026: Module Management was disabled under Remove's confirmation. A second confirmation opened only through UI Automation's Invoke, which goes around the disabled state.
<!-- SECTION:FINAL_SUMMARY:END -->
