---
id: TASK-393
title: >-
  Core dialogs: a WPF exception that escapes ShowDialog leaves the window open,
  so a repeat ends Revit
status: To Do
assignee: []
created_date: '2026-12-18T09:42:01Z'
updated_date: '2026-12-18T09:42:10Z'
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
- [ ] #1 A Core modal dialog whose ShowDialog throws is closed before the exception reaches the command, so its queued work cannot throw again on Revit's dispatcher (headless StaFact)
- [ ] #2 The command still reports the failure in the Output window
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T09:42:10Z

---

Triage (TASK-392 finish): should-v1 in Bug Fixes. TASK-392 removes the known cause; this hardens every Core dialog against the next WPF fault becoming a Revit crash.

---
<!-- COMMENTS:END -->
