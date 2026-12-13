---
id: TASK-290
title: Module Management offers no action on a module in Error
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T17:06:10Z'
updated_date: '2026-12-12T18:47:06Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33610
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-178 (Pass 1 review). ModuleRowModel sets CanToggle = ... State != Error and CanReload only for Active, and EnableModule only accepts Disabled records. So a module kept out after a crash (TASK-178), or any module in Error, cannot be disabled for good from Module Management: the only action left is Reload Modules, which retries it. DisableModule itself already handles Error records; the UI does not reach it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module in Error (a failed load, or one kept out after a crash) can be disabled from Module Management, and stays disabled across starts
- [x] #2 A duplicate copy in Error (it does not own its GUID) cannot be disabled from its row: DisableModule finds its module by GUID and would disable the owner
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
Self-approved (owner's standing delegation; usage floor ok, 17% left, floor 4.4%).
Task 1 (Standard, TDD; rules: wpf.md for the dialog line only): ModuleRowModel.CanToggle = known && (State != Error || ownsGuid); the dialog already calls DisableModule, which handles Error records (DisableModule_ErrorModule_HidesPanelsAndPersists). Tests in ModuleRowModelTests: an owned Error row can be disabled ('Disable'); a duplicate Error row cannot; the manifest-less row still cannot. Update the dialog comment.
Task 2: standard verification; inline review; learning capture. No Revit smoke (my call): the dialog wiring is unchanged and the loader path is already tested; the change is the row's decision, tested headless.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-178 finish): Bug Fixes, should-v1, low. A crash-kept-out module stays out at every start without any action (no crash loop), so the gap is only that it cannot be disabled for good from the UI.

Tests: Error_ShowsTheReason_AndCanBeDisabled seen failing first (CanToggle false), then passing; ADuplicateCopyInError_CannotBeDisabledFromItsRow guards the boundary (passes before and after). The disable path itself was already tested (DisableModule on an Error module). Standard verification: 1840 on each year, 0 warnings, format clean. Review: inline (two Standard tasks), against wpf.md: no new control, only the row's decision. No Revit smoke, my call: the dialog's click already called DisableModule for any non-Disabled row; only the button's enabled state changed, and that decision is headless-tested. Docs: installation.md Troubleshooting. Learning capture: nothing to record. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module in Error can now be disabled from Module Management. Its row's Disable button was greyed out although DisableModule already handles a module in Error, so a module kept out after a crash (TASK-178), or one failing at every load, could only be retried. Disabling it hides its panels, releases what it holds and persists, so it stays out across restarts until Enable. A duplicate copy's row stays greyed: DisableModule finds its module by GUID, so that row would disable the owner. installation.md Troubleshooting now says how to keep out a module that fails at every load.
<!-- SECTION:FINAL_SUMMARY:END -->
