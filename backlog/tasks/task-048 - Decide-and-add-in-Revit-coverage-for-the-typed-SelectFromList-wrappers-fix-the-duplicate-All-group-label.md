---
id: TASK-048
title: >-
  Decide and add in-Revit coverage for the typed SelectFromList wrappers; fix
  the duplicate "All" group label
status: Done
assignee:
  - '@claude'
created_date: '2026-06-26T13:41:00Z'
updated_date: '2026-12-16T10:03:44Z'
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
- [x] #1 Decision recorded: which wrapper behaviours are automated in-Revit and which stay manual, with the reason.
- [x] #2 If automated: an in-Revit test against the shared sample model (SDK.Testing's SampleModels.Basic, since TASK-184) asserts the rows each wrapper builds (labels, groups, default group) without showing the modal window.
- [x] #3 A group literally named "All" is distinguishable from the no-filter entry (e.g. label "(All groups)"), or the limitation is documented in the IRadKitUiService XML doc.
- [x] #4 The typed wrappers, the group drop-down and the dark TextBox/ComboBox templates are listed steps in the revit-manual-test-checklist skill and in the release-candidate checklist (V1-30), so they get one recorded smoke on every supported Revit year before 1.0.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. (Standard) The group drop-down's no-filter entry reads '(All groups)', so a real group named 'All' is distinct (AC#3): headless StaFact on SelectFromListWindow, red first; SelectFromListOptions.DefaultGroup doc. Rules: wpf.md, ui-service.md.
2. (Standard) Seam: RadKitUiService gains an internal constructor taking the 'show the list' step, so a test drives the real SelectViews/SelectViewTemplates/SelectSheets/SelectLevels overrides and captures the rows and window settings without the modal window. In-Revit NUnit tests on a copy of SampleModels.Basic assert each wrapper's rows (label, sub-label, element id, no group, default title, multi-select). Blocking fix found in research: FormatElevation formats with the ACTIVE document's units, not the level's own document; use level.Document (red first in-Revit). Rules: ui-service.md, integration-testing.md, testing.md.
3. (Trivial) AC#4: the wrappers, the group drop-down and the dark TextBox/ComboBox templates as steps in revit-manual-test-checklist and the RC checklist, with a leg-index row.
4. Validation: standard verification (R25/R26/R27), in-Revit tier on R26.
5. Inline self-review (three Standard/Trivial tasks).
6. Learning capture.
AC#1 decision: automate the rows each wrapper builds (in-Revit, through the seam); keep manual the modal window's look and interaction (group drop-down, dark templates), once per year in the RC checklist, because a modal window cannot be driven inside the NUnit tier.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, 2119 headless each (floor 2119); format clean; docs build. In-Revit R26 74/74; the levels test red first (13.12 vs 4000). Review: inline self-review (three Standard/Trivial tasks), no finding. Learning capture: nothing passes the admission test (the seam and the test explain themselves). Drafts: none. Minor calls: '(All groups)' wording; RC-80 opens the dialogs through rvt-mcp since no sample command calls the wrappers; FormatElevation fixed in-branch because AC#2 depends on it.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:44Z

---

P0b backlog rewrite (2026-12 audit): update (ACs added; H-03), m-7 -> m-20. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Core's typed SelectFromList wrappers (`SelectViews`, `SelectViewTemplates`, `SelectSheets`, `SelectLevels`) are now covered in-Revit against the sample model. The group drop-down's no-filter entry reads `(All groups)`, so a real group named "All" no longer appears twice. And a level's elevation is formatted in its own model's units: before, the active document's units were used, and the raw internal feet when no document was active.

## Decision (AC#1)
- **Automated, in the in-Revit tier:** the rows each wrapper builds — label, sub-label, element id, no group, nothing pre-checked — plus its default title, multi-select and prompt, and how a chosen row maps back to its element.
- **Manual, in RC-80 on each year:** the modal window itself (the group drop-down, the dark TextBox and ComboBox templates). A modal window can't be driven inside the NUnit tier.

## Change
- **The seam.** `RadKitUiService` has an internal constructor that takes the "show the list" step. The public constructor uses the real modal window, unchanged. The tests drive the real public wrappers, record the rows and the window's settings, and answer as a user would. No window opens.
- **`FormatElevation`** uses `level.Document`'s units.
  - *Found in research:* the in-Revit test failed against the old code. A 4,000 mm level showed as "13.12", because no document was active.
  - It is fixed in this branch because AC#2's assertion depends on it.
- **`(All groups)`** replaces "All" in `SelectFromListWindow`, and in the `DefaultGroup` doc in `SelectFromListOptions`.
- **RC-80** now says what is automated and how Claude opens each dialog for the owner's look.
  - *Minor call:* no sample command calls the wrappers, so Claude opens them with an rvt-mcp script.
- **The `revit-manual-test-checklist` skill** gains step 5a, which points to RC-80.

## Tests
- **Headless:** `SelectFromListWindowTests.TheNoFilterEntry_IsDistinctFromAGroupNamedAll`. It was red first (the items were "All", "All", "Doors").
- **In-Revit:** `SelectFromListWrapperIntegrationTests`, four tests on a copy of `SampleModels.Basic`, closed without saving. The levels test was red against the old `FormatElevation` and green with the fix.
<!-- SECTION:FINAL_SUMMARY:END -->
