---
id: TASK-397
title: >-
  Output pane: Save log uses a bare SaveFileDialog.ShowDialog(), not
  RevitWindowOwner.ShowModal
status: To Do
assignee: []
created_date: '2026-12-18T12:29:52Z'
updated_date: '2026-12-27T17:48:25Z'
labels:
  - bug
  - ui
  - should-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 41997
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-393. OutputPane.cs:531 calls dlg.ShowDialog() on a Microsoft.Win32.SaveFileDialog. ui-service.md says a Win32 file dialog goes through RevitWindowOwner.ShowModal, which disables every window on the thread as WPF does; a bare common dialog disables only its owner. ModuleManagementDialog.cs:400 calls picker.ShowDialog(this) with the WPF dialog as owner: check whether that one needs it too. DialogChromeModalTests.OwnShowDialog lists both files as Win32 exceptions; tighten it once they route through RevitWindowOwner.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The Output pane's Save log opens its SaveFileDialog through RevitWindowOwner.ShowModal
- [ ] #2 ModuleManagementDialog's install-from-file picker checked against the same rule, and DialogChromeModalTests.OwnShowDialog narrowed to match
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
