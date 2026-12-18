---
id: TASK-393
title: >-
  Core dialogs: a WPF exception that escapes ShowDialog leaves the window open,
  so a repeat ends Revit
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T09:42:01Z'
updated_date: '2026-12-18T12:30:19Z'
labels:
  - bug
  - ui
  - should-v1
milestone: m-19
dependencies: []
priority: medium
ordinal: 41995
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-392. RadKitUiService shows each dialog with ShowDialog; an exception thrown in the dialog's dispatcher frame (TASK-392's check box animation) escapes ShowDialog to the command proxy, which reports the command failed, but the window stays open. Its next queued work ran under Revit's error dialog, on Revit's dispatcher, with no handler: fatal (CER journal.0987, 2026-12-18). Consider closing the window when ShowDialog throws (a shared ShowModal helper for every Core dialog), so one WPF fault fails the command instead of Revit. Check what a closed window's pending VirtualizingStackPanel cleanup does.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Core modal dialog whose ShowDialog throws is closed before the exception reaches the command, so its queued work cannot throw again on Revit's dispatcher (headless StaFact)
- [x] #2 The command still reports the failure in the Output window
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Red: headless StaFact in a new DialogChromeModalTests. A test-only element throws from MeasureOverride once armed; arming happens on Loaded, so the fault is in ShowDialog's frame, as in TASK-392. Assert: the exception escapes, the window is closed, and pumping the dispatcher afterwards throws nothing. Also a plain dialog still returns its DialogResult. 2. DialogChrome.ShowModal(Window): ShowDialog, and on an exception Close the window, then rethrow so the proxy reports the failure as today (AC#2: the proxy path is unchanged). 3. Route every Core modal through it: RadKitUiService (6 sites), ModuleManagementCommand, UpdateModulesFlow, InstallAvailableFlow. ModalProgress keeps its own handling; OutputPane's SaveFileDialog is Win32. 4. A rule line in wpf.md (show a Core modal through ShowModal) if it passes the admission test. 5. Fast loop, format, R25/R27 builds, CI; a Revit smoke via rvt-mcp on each year: a faulting window shown through ShowModal on Revit's dispatcher is closed, and Revit lives.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red/green: the StaFact failed with the close removed (the window stayed open; the fault was thrown twice), and passed with it. Arming on Loaded threw inside Show's own WM_SIZE, where nothing can catch it, so the test arms after ContentRendered by a dispatcher operation. AC#2: ShowModal rethrows, so the proxy reports the failure as before. Added CoreShowsItsDialogsThroughShowModal, a source scan (seen red naming RadKitUiService.cs:71 with one call site reverted). In Revit 2025.5, 2026.5 and 2027.3 (rvt-mcp, a window that faults from MeasureOverride once armed, shown through Core's ShowModal on Revit's dispatcher): the fault reached the caller, the window was closed, no further throw in 2 s with the fault still armed, no journal exception, Revit responding. A first attempt that faulted from a LayoutUpdated handler ended Revit 2026: WPF raises LayoutUpdated for every subscriber after any layout pass, attached or not, so the closed window's handler threw on the ribbon's next layout. An artefact of that check, not of the fix, and the same fatal path TASK-392 hit. Found: TASK-397 (Output pane's SaveFileDialog is bare, against ui-service.md).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T09:42:10Z

---

Triage (TASK-392 finish): should-v1 in Bug Fixes. TASK-392 removes the known cause; this hardens every Core dialog against the next WPF fault becoming a Revit crash.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Every Core WPF dialog now opens through DialogChrome.ShowModal. When ShowDialog throws, it closes the window and rethrows, so the command still fails and reports in the Output window, but the window can no longer lay out again and throw on Revit's dispatcher, which ended Revit in TASK-392.

Changes:
- DialogChrome.ShowModal (and CloseAfterFault, which tolerates a window already closing).
- Call sites: RadKitUiService (6), ModuleManagementCommand, UpdateModulesFlow, InstallAvailableFlow. ModalProgress keeps its own handling; the Win32 pickers keep RevitWindowOwner.ShowModal.
- DialogChromeModalTests: the fault is closed and reaches the caller; a normal dialog returns its result; a source scan keeps bare ShowDialog out of Core (allow-list with reasons).
- ui-service.md: show a dialog through ShowModal, naming the test.

Verification: fast loop 2,313/2,313; R25/R26/R27 builds clean; format clean; in-Revit check on 2025.5, 2026.5, 2027.3 (fault reaches caller, window closed, no repeat throw, Revit lives).

Triage: TASK-397 (Output pane's SaveFileDialog bypasses RevitWindowOwner.ShowModal) promoted to Bug Fixes, low, should-v1.
<!-- SECTION:FINAL_SUMMARY:END -->
