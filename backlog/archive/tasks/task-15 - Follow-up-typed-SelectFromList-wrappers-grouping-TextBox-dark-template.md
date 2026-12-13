---
id: TASK-15
title: 'Follow-up: typed SelectFromList wrappers + grouping + TextBox dark template'
status: Done
assignee:
  - Claude
created_date: '2026-06-20 23:21'
updated_date: '2026-06-26 13:41'
labels:
  - tech-debt
milestone: m-12
dependencies: []
modified_files:
  - src/RadKit.Revit.SDK/Ui/IRadKitUiService.cs
  - src/RadKit.Revit.SDK/Ui/SelectFromListOptions.cs
  - src/RadKit.Revit.Core/UI/RadKitUiService.cs
  - src/RadKit.Revit.Core/UI/SelectionListModel.cs
  - src/RadKit.Revit.Core/UI/SelectFromListWindow.cs
  - src/RadKit.Revit.Core/UI/DialogChrome.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - src/RadKit.Revit.SDK.Tests/SelectionListModelTests.cs
  - .claude/rules/wpf.md
  - .claude/rules/testing.md
priority: low
ordinal: 17000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deferred from M2.5 (TASK-12). Non-blocking polish on IRadKitUiService:

1. Typed convenience wrappers on IRadKitUiService — SelectViews / SelectViewTemplates / SelectSheets / SelectLevels (PyRevit select_views/select_sheets/etc.). Currently wipe commands construct SelectFromListOptions<View> inline, which works; the wrappers would just remove boilerplate. Add to SDK interface + Core impl.
2. Optional grouping for SelectFromList (PyRevit group_selector_title/default_group) — SelectFromListOptions has no GroupSelector yet. Add a group drop-down to SelectFromListWindow when supplied.
3. TextBox custom ControlTemplate — AskValueWindow/SelectFromList filter box TextBox still shows Windows-default Background in dark mode (same SystemColors root cause as the ComboBox fix in OutputWindow). Write a code-only TextBox template bound to Rad*Brush. See .claude/rules/wpf.md "What is NOT fixed".
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
All three deferred polish items delivered; full solution builds clean, headless suite green (79/79).

**1. Typed wrappers** — `SelectViews` / `SelectViewTemplates` / `SelectSheets` / `SelectLevels` added to `IRadKitUiService` as **default interface methods** (not abstract — an abstract Revit-typed member would force the "Fully Revit-free" `FakeRadKitUiService` to name Revit types and break headless construction). Core's `RadKitUiService` overrides them to enrich sub-labels (sheet number; level elevation via `UnitFormatUtils` against the active doc's units, raw-feet fallback). Fake inherits the DIMs unchanged.

**2. Grouping** — `SelectFromListOptions` gained `GroupSelector` / `GroupSelectorTitle` / `DefaultGroup`. `SelectionListModel.Row.Group` + group-aware `ApplyFilter(pattern, regex, group)` (text AND group) + `Groups()`. `SelectFromListWindow` shows a group drop-down above the filter bar when rows carry groups; selection is by index (0 = "All" → null filter) to avoid colliding with a real "All" group. Logic headless-tested in `SelectionListModelTests` (4 new cases).

**3. Dark-mode TextBox template** — `DialogChrome.BuildTextBoxTemplate()` (root Border with TemplateBinding Background/BorderBrush + mandatory `PART_ContentHost` ScrollViewer; triggers: disabled-dim, focus accent) applied in `DialogChrome.TextBox()`. Fixes the filter box and `AskForString`. ComboBox theming relocated from `OutputWindow` to `DialogChrome` (`ApplyComboBoxTheme`/`BuildComboBoxTemplate`/`BuildComboBoxItemStyle` + `ThemedComboBox()` factory) so the group drop-down reuses it; OutputWindow call sites updated.

**Verification:** `pwsh tools/run-tests.ps1` → 79/79 pass; `dotnet build RadKit.Revit.sln` → 0 warnings, 0 errors. Wrappers (Revit types) and WPF templates (Revit host) are manual-in-Revit only — automated in-Revit coverage deferred to TASK-048.

**DoD:** #1 gotchas captured in `.claude/rules/wpf.md` (TextBox template, ComboBox relocation, ThemedComboBox naming gotcha, typed-wrapper/grouping notes) and `.claude/rules/testing.md` (DIM-not-abstract rule for Revit-typed members on whitelisted SDK interfaces). #2 TASK-048 filed on M-Docs. #3 N/A — no HUML schema or Huml.Net changes.
<!-- SECTION:FINAL_SUMMARY:END -->
