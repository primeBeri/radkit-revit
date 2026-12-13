---
id: TASK-048
title: >-
  Decide and add in-Revit coverage for the typed SelectFromList wrappers; fix
  the duplicate "All" group label
status: To Do
assignee: []
created_date: '2026-06-26T13:41:00Z'
updated_date: '2026-12-09T09:39:20Z'
labels:
  - testing
  - ui
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: task
ordinal: 90500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deferred from TASK-15, whose final summary records the wrappers as manual-in-Revit only and defers automated coverage here; no manual run is recorded. The typed wrappers SelectViews, SelectViewTemplates, SelectSheets and SelectLevels (src/RadKit.Revit.SDK/Ui/IRadKitUiService.cs:98,117,135,154) name Revit types, so they cannot be tested headless. Only the WPF-free SelectionListModel grouping is tested (SelectionListModelTests). 00 lists this task as related to V1-29 (00:103), and the wrappers are SDK default interface members frozen at 1.0 (V1-27), so at least one recorded smoke before 1.0 is worth having; a behaviour fix can still ship in 1.0.x. The dialogs are modal, so test at the row-building layer or keep the check manual. Known limitation: the group drop-down reserves "All" at index 0 (src/RadKit.Revit.Core/UI/SelectFromListWindow.cs:38,135-140), so a real group named "All" appears twice (selection is by index, so it is safe).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Decision recorded: which wrapper behaviours are automated in-Revit and which stay manual, with the reason.
- [ ] #2 If automated: an in-Revit test against the shared sample model (SDK.Testing's SampleModels.Basic, since TASK-184) asserts the rows each wrapper builds (labels, groups, default group) without showing the modal window.
- [ ] #3 A group literally named "All" is distinguishable from the no-filter entry (e.g. label "(All groups)"), or the limitation is documented in the IRadKitUiService XML doc.
- [ ] #4 The typed wrappers, the group drop-down and the dark TextBox/ComboBox templates are listed steps in the revit-manual-test-checklist skill and in the release-candidate checklist (V1-30), so they get one recorded smoke on every supported Revit year before 1.0.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:44Z

---

P0b backlog rewrite (2026-12 audit): update (ACs added; H-03), m-7 -> m-20. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->
