---
id: TASK-1.7
title: Add sortable column headings to OutputWindow Log pane
status: Done
assignee: []
created_date: '2026-06-16 23:13'
updated_date: '2026-06-18 23:52'
labels:
  - framework
  - ui
milestone: m-0
dependencies:
  - TASK-1.2
  - TASK-10
  - TASK-1.12
modified_files:
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - .claude/rules/wpf.md
parent_task_id: TASK-1
priority: low
ordinal: 7000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add click-to-sort column headings to the Log pane in `OutputWindow` (`src/RadKit.Revit.Core/UI/OutputWindow.cs`).

Currently the Log pane renders rows in chronological append order with no way to sort. The filter bar (level + text) already exists and narrows which rows are shown; sorting is complementary — it changes their order.

**Columns to make sortable:**

- `Time` (default sort, ascending — newest last)
- `Level` (by `RadKitLogLevel` integer value 0–5)
- `Module`
- `Command`
- `Message`

**Behaviour:**

- First click on a column header → sort ascending by that column; show ▲ indicator
- Second click on the same header → sort descending; show ▼ indicator
- Clicking a different header → sort ascending by new column; remove indicator from old header
- Sorting is applied inside `PopulateLogPanel()` alongside the existing level/text filter, so filter + sort compose correctly

**Implementation notes:**

- The column header row is a horizontal `StackPanel` of clickable `Border`+`TextBlock` pairs — same hand-rolled approach as the tab strip (avoids WPF `GridView`/`ListView` system-brush templates). Fixed column widths mirror the data rows (`Time=65`, `Level=36`, `Module=140`, `Command=110`, `Message=*`).
- Store `_logSortColumn` (enum or string) and `_logSortAscending` (bool) as private fields alongside the existing `_logMinLevel` / `_logTextFilter`.
- The sort indicator (▲ / ▼) is a `TextBlock` appended after the column label text; toggling it is just updating `Text`.
- `PopulateLogPanel()` applies `OrderBy`/`OrderByDescending` on the filtered sequence before building child elements — no extra data structure needed.
- All header borders use `SetResourceReference` against `Rad*Brush` keys; the active sort column can be highlighted with `RadAccentBrush` on its label, consistent with the tab strip's active-tab pattern.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 #1 Clicking a column heading sorts the Log pane by that column (ascending first click, descending second)
- [x] #2 #2 Active sort column is visually indicated (▲/▼ and accent colour on the heading)
- [x] #3 #3 Clicking a different heading moves the indicator to the new column and resets to ascending
- [x] #4 #4 Sort composes with the existing level filter and text filter — only matching rows are shown, in sorted order
- [x] #5 #5 Column heading widths align with the data row widths (Time=65, Level=36, Module=140, Command=110)
- [x] #6 #6 All heading colours use SetResourceReference against Rad*Brush keys — no hardcoded system colours
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-17 18:53
---

**Approach update (2026-06-17 — TASK-1.11 GO):** Now that WPF-UI is confirmed viable, the hand-rolled `Border`+`TextBlock` header construct described in the implementation notes is the fallback approach. Prefer `Wpf.Ui.Controls.Button` with `ControlAppearance.Secondary` for each sortable column header — this gives hover/press states and keyboard focus for free. The active sort column can set `ControlAppearance.Info` (or `Caution`) instead of manually setting `RadAccentBrush` on the label. Do TASK-10 (WPF-UI port) first so the window already has ControlsDictionary in its resources when this task adds header buttons
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
All ACs delivered as a side-effect of TASK-1.12 (DataGrid spike). The FlowDocument.Table + hand-rolled header approach described in the original implementation notes was rolled back (2026-06-18) — star columns collapse without a fixed PageWidth and the external header Grid cannot be pixel-aligned with the table. The DataGrid replacement satisfies every AC with zero extra code:

- **AC #1 sort on click** — `CanUserSortColumns=true`; `ICollectionView.SortDescriptions` updated by the DataGrid automatically on header click.
- **AC #2 ▲/▼ + active column indicator** — custom `DataGridColumnHeader` `ControlTemplate` in `BuildColumnHeaderTemplate()` with two `Trigger`s on `SortDirectionProperty` (`Ascending` → "▲", `Descending` → "▼") using `TemplateBinding Foreground` so the glyph contrasts on both dark and light backgrounds.
- **AC #3 clicking a different header resets to ascending** — DataGrid native multi-column sort behaviour; single-column mode is the default.
- **AC #4 sort + filter compose** — `ICollectionView` applies `Filter` and `SortDescriptions` simultaneously; `_logView.Refresh()` re-evaluates both on any filter change.
- **AC #5 column widths** — defined once in `BuildLogDataGrid()`: Time 65 / Lvl 44 / Module 140 / Command 110 / Message ★. Header row is the DataGrid's own column header band — alignment is free by construction (no sync required).
- **AC #6 Rad*Brush throughout** — `ApplyDataGridThemeOptionB()` uses `SetResourceReference` and `DynamicResourceExtension` for all colour properties; no hardcoded system colours.

DoD: non-obvious DataGrid gotchas (StaticResource crash, sort-indicator ControlTemplate, virtualisation preconditions, ICollectionView pattern) captured in `.claude/rules/wpf.md`. No HUML changes. No deferred scope.
<!-- SECTION:FINAL_SUMMARY:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-18 20:31
---

**Rolled back 2026-06-18 — FlowDocument Table approach abandoned.**

A `FlowDocument.Table` + external `Grid` header was implemented and tested in Revit 2026. Two fundamental problems were found:

- `GridLength(1, Star)` in a `FlowDocument.Table` requires a fixed `PageWidth` as a reference width; without it the Message column collapses to near-zero and text wraps character-by-character on the right edge.
- The external `Grid` header and the internal `FlowDocument.Table` live in separate coordinate systems — pixel-precise alignment is not achievable.

Additionally, a `Wpf.Ui.Controls.Button` (Open Log File, TASK-1.9) in the same log tab subtree as plain `ComboBox` controls caused a ComboBox styling regression whose root cause needs investigation in Revit.

The Log pane has been restored to monospace padded paragraphs. **This task is now blocked on TASK-1.12 (DataGrid spike).**
---
<!-- COMMENTS:END -->
