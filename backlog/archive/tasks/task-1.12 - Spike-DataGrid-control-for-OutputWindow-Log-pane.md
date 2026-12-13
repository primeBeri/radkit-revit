---
id: TASK-1.12
title: 'Spike: DataGrid control for OutputWindow Log pane'
status: Done
assignee: []
created_date: '2026-06-18 20:31'
updated_date: '2026-06-18 22:36'
labels:
  - framework
  - ui
  - spike
milestone: m-0
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - .claude/rules/wpf.md
parent_task_id: TASK-1
priority: medium
ordinal: 12000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Spike to find a viable columnar, sortable, properly-themed DataGrid control for the Log pane in `OutputWindow` (`src/RadKit.Revit.Core/UI/OutputWindow.cs`).\n\n**Background**\n\nTASK-1.7 attempted a hand-rolled `FlowDocument.Table` + external `Grid` header approach and was rolled back (2026-06-18). The approach failed because:\n- `GridLength(1, Star)` in `FlowDocument.Table` does not expand without a fixed `PageWidth` — Message column collapses.\n- Header `Grid` and `FlowDocument.Table` live in separate coordinate systems; alignment is not achievable without fragile offset guessing.\n- A `Wpf.Ui.Controls.Button` (TASK-1.9) in the same log tab subtree as plain `ComboBox` controls caused a styling regression whose root cause needs investigation.\n\n**Goal**\n\nConfirm the simplest control that gives: real column alignment, built-in sort headers, correct dark/light theming in Revit's WPF host, and virtualised row rendering (log buffer can reach 10 000 entries).\n\n**Candidates (evaluate in order)**\n\n**Option A — `Wpf.Ui.Controls.DataGrid` per-element ControlsDictionary merge**\nMerge `Wpf.Ui.xaml` into `dataGrid.Resources` (not the window). Verify that child row/cell/header templates resolve WPF-UI brush keys by walking up to the DataGrid's own Resources. If confirmed: sorting, virtualisation, and theming all built-in.\n\n**Option B — plain `System.Windows.Controls.DataGrid` + SetResourceReference theming**\n`CanUserSortColumns = true` gives sort for free. Theme `RowBackground`, `AlternatingRowBackground`, `ColumnHeaderStyle`, `CellStyle` via `SetResourceReference` against `Rad*Brush` keys. Row selection highlight and header chrome will partially retain Windows default styling — accepted limitation. `EnableRowVirtualization = true` (default) handles large buffers.\n\n**Also investigate**\nRoot cause of the ComboBox styling regression when a `Wpf.Ui.Controls.Button` with per-element ControlsDictionary exists in the same log tab subtree as plain `ComboBox` controls. Does placing the button in a separate `Grid` column eliminate it? Does visual tree construction order matter?\n\n**Out of scope**\nSorting implementation (TASK-1.7) — follow-on once the control is confirmed. `ListView`+`GridView` — lower capability, not worth spiking.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Option A or B is confirmed working in Revit 2026 dark and light mode — rows render, theme-aware colours, no XamlParseException on tab switch
- [x] #2 Column headers are visible and pixel-aligned with data rows
- [x] #3 Row virtualisation is active — 10 000 entries does not freeze the UI
- [x] #4 ComboBox styling regression root cause is identified and documented
- [x] #5 Decision (chosen option + rationale) is recorded in `.claude/rules/wpf.md`
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Spike code is in OutputWindow.cs. Two static readonly toggle fields control the path:
- `UseDataGridLogPane = true` → DataGrid path (both options); `false` → original RTB path (fallback rollback)
- `UseWpfUiDataGrid = true` → Option A (Wpf.Ui.Controls.DataGrid + per-element ControlsDictionary); `false` → Option B (plain DataGrid + Rad*Brush DynamicResourceExtension theming)

Key new methods: `BuildLogDataGrid()`, `BuildLevelColumn()`, `ApplyDataGridThemeOptionB()`.
Converters: `LevelBadgeConverter`, `LevelBrushConverter` (private nested classes, singleton pattern).
Filter integration: `PopulateLogPane()` now routes to `_logView.Refresh()` on the grid path. `OnLogEntriesChanged()` skips the full rebuild on the grid path (ICollectionView auto-tracks).
`#if DEBUG` only: "Seed 10k (DEBUG)" button in filter bar + `SeedSyntheticLog(int n)` — bypasses MaxLogEntries=500 cap; MUST BE REVERTED BEFORE COMMIT.

Build: 0 errors, 0 warnings (Debug). Starts with Option A active.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-18 21:08
---
Implementation complete (2026-06-18). Code builds cleanly. Currently set to Option A (UseWpfUiDataGrid=true). Must be tested in Revit 2026 to determine go/no-go per the E1-E5 experiments.

Next steps:
1. Load Revit 2026 + switch to Log tab → observe for XamlParseException (AC #1).
2. Toggle dark/light theme → confirm grid repaints (AC #1).
3. Exercise filters → confirm _logView.Refresh() narrows rows (filter handlers unchanged).
4. Hit 'Seed 10k (DEBUG)' → confirm no UI freeze with virtualisation active (AC #3).
5. Run E1–E5 ComboBox regression experiments (AC #4).
6. If Option A fails: set UseWpfUiDataGrid=false, rebuild, re-test Option B.
7. Record decision in .claude/rules/wpf.md; remove spike toggles + dead RTB branch; revert #if DEBUG seed button.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**Option A (Wpf.Ui.Controls.DataGrid): NO-GO.** Crashed on first measure (tab switch) with `ExceptionCode=0xe0434352` — WPF-UI DataGrid templates use `StaticResource` for brush keys; element-scope ControlsDictionary merge does not satisfy those lookups.\n\n**Option B (plain DataGrid + Rad*Brush theming): GO.** Confirmed working in Revit 2026 dark and light mode. Rows render with real column alignment (Time 65 / Lvl 44 / Module 140 / Command 110 / Message ★), sort indicators (▲/▼) via a custom `DataGridColumnHeader` `ControlTemplate`, filter via `ICollectionView`, and `VirtualizationMode.Recycling` with `DockPanel` fill child.\n\n**ComboBox regression root cause:** Revit's WPF host does not update `SystemColors` on theme toggle. The Aero2 ComboBox template uses `SystemColors.WindowBrush` internally — foreground applies (RadForegroundBrush) but background stays at OS light-mode white. Not caused by the DataGrid; documented as accepted partial-theming limitation.\n\n**Changes:** `OutputWindow.cs` — dead RichTextBox log branch removed; `AppendLogEntry` removed; spike toggles removed; `PopulateLogPane` simplified to `_logView.Refresh()`; `OnLogEntriesChanged` simplified (ICollectionView auto-tracks).\n\n**Rules updated:** `.claude/rules/wpf.md` — FlowDocument Table section marked ROLLED BACK; new DataGrid spike section added with full AC results, Option B rationale, sort-indicator pattern, ComboBox root cause, and 7 gotchas.\n\n**TASK-1.7 (sortable column headings) is now unblocked** — the DataGrid control is in place; sorting is free via `CanUserSortColumns=true` / `ICollectionView.SortDescriptions`; only the sort UX (column tracking, toggle state) remains."]
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
- [x] #4 Record the spike outcome (go/no-go per option, root cause of ComboBox regression) in `.claude/rules/wpf.md`
<!-- DOD:END -->
