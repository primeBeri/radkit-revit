---
id: TASK-18
title: >-
  M2.6-C — SelectFromList refinements: button row, regex-right+icon,
  placeholder, locate button, selectable text
status: Done
assignee: []
created_date: '2026-06-21 09:10'
updated_date: '2026-06-21 21:03'
labels: []
milestone: m-9
dependencies:
  - TASK-16
priority: medium
ordinal: 20000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
SelectFromListWindow + SelectFromListOptions<T> + RadKitUiService. (1) OK/Cancel on their own row below Check/Uncheck/Toggle-All. (2) Move regex toggle to the right of the search box; Material.Icons.WPF icon swapping by mode (Magnify fuzzy ↔ Regex) + active tint. (3) Grey watermark placeholder 'Search'/'Reg-ex Search' tracking mode (overlay TextBlock over DialogChrome.TextBox). (4) Optional Func<T,ElementId?> ElementIdSelector on SelectFromListOptions; per-row Locate button (tooltip 'Cancel command and select element in Revit document') selects+zooms via CommandRegistry.CurrentUiApplication and closes dialog as cancel (returns null). (5) Selectable/copyable row label (read-only transparent borderless TextBox); multi-select toggling stays on the checkbox. Wipe commands pass ElementIdSelector = v => v.Id.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 OK/Cancel on a row below the bulk buttons
- [ ] #2 Regex toggle right of the search box, icon + placeholder text swap with mode
- [ ] #3 Row label text is selectable/copyable
- [ ] #4 When ElementIdSelector supplied, per-row Locate button cancels command and selects+zooms element in Revit
- [x] #5 Wipe commands show the Locate button; build of pyrevit-tools succeeds
- [ ] #6 Shift-clicking a checkbox range-selects: applies the clicked state to all visible rows between the anchor and the clicked row (PyRevit-style)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Implemented in SelectFromListWindow + SelectFromListOptions + RadKitUiService. OK/Cancel on their own row below the bulk buttons; regex toggle moved to the right of the search box with a MaterialIcon that swaps Magnify↔Regex + Info tint; grey overlay-TextBlock placeholder tracking Search/Reg-ex Search; optional SelectFromListOptions.ElementIdSelector → per-row Locate button (tooltip 'Cancel command and select element in Revit document') that selects/zooms via the shared RevitElementSelection.SelectAndShow and closes as cancel; multi-select row labels are selectable read-only TextBoxes. Wipe commands pass ElementIdSelector = v => v.Id (and f => f.Id). Core + module build 0 warnings, module deploys. AC#1–#4 (layout, icon/placeholder swap, selectable text, Locate behaviour in Revit) need manual Revit 2026 verification.

Added Shift-click range selection (TASK-18 AC#6): SelectFromListWindow tracks an anchor row; on a checkbox Click with Shift held, every visible row between the anchor and the clicked row is set to the clicked checkbox's new state (cascades to Row.Checked). Operates on the filtered/visible set. Also: pin caption toggle now two-state (Pin/PinOff) with the accent-on-checked fill dropped; selector bulk buttons are now small MaterialIcon buttons (CheckboxMarked/CheckboxBlankOutline/MinusBox) with tooltips. Core builds 0 warnings.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
