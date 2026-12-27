---
id: TASK-135
title: 'Log pane: make DataGrid columns resizable'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:01:00Z'
updated_date: '2026-12-06T13:12:38Z'
labels: []
milestone: m-20
dependencies: []
references:
  - src/RadKit.Revit.Core/UI/LogPane.cs
  - .claude/rules/wpf-templates.md
priority: low
ordinal: 129000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why (user smoke, 2026-12-05):** Log columns (Time / Lvl / Module / Command / Message) cannot be resized, and the fixed default widths sometimes wrap Module or Command values. Root cause found in code: `CanUserResizeColumns` is left at its default (true), but `LogPane.BuildColumnHeaderTemplate` replaces the `DataGridColumnHeader` template with a Border + DockPanel that has no `PART_LeftHeaderGripper` / `PART_RightHeaderGripper` `Thumb` parts, so the header offers nothing to drag. The template exists for theming (StaticResource/Aero2 issues in Revit host, see `.claude/rules/wpf-templates.md`), so the fix belongs in that code-built template, not in reverting to the default style. Nice to have: keep user widths for the session, as the window already does for its bounds.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each Log column can be resized by dragging its header edge, with a visible resize cursor, in both dark and light themes
- [x] #2 Header theming and sort arrows still behave as before (no Aero2 or StaticResource regressions in Revit host)
- [x] #3 Message stays the fill column; a minimum width prevents dragging a column to zero
- [x] #4 Manual Revit smoke: resize columns, switch tabs and toggle theme; widths and header appearance hold
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. (TDD, StaFact) BuildColumnHeaderTemplate (made internal) gains PART_LeftHeaderGripper / PART_RightHeaderGripper Thumbs (transparent, SizeWE cursor, 8 px, left/right edges) over the existing Border+DockPanel; test applies the template to a DataGridColumnHeader and finds both parts.
2. Columns get MinWidth (Message stays the star fill column with its own MinWidth).
3. Session width persistence (nice to have) skipped — YAGNI; note it.
4. Standard verification both years; manual Revit smoke (AC1, AC2, AC4) listed for the user. Same PR as TASK-134.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Header template (LogPane.BuildColumnHeaderTemplate, now internal) wraps the themed Border in a Grid with two transparent 8 px Thumbs PART_LeftHeaderGripper/PART_RightHeaderGripper (cursor SizeWE, own Border template so no Aero2 chrome). StaFact test applies the template and finds both parts. Columns MinWidth 32; Message stays star with MinWidth 120 (AC3). Session width persistence (nice to have) not done — YAGNI; widths already persist for the window's lifetime. wpf-templates.md: one line naming the gripper requirement and the test. Standard verification both years 490/490.
BLOCKED ON USER for AC1, AC2, AC4 — Manual Revit smoke (user), Revit 2026 with a DEBUG build deployed: 1) Open the Output window > Log tab, click "Generate 1000 (debug)" to fill the 500-entry buffer. 2) Type quickly in Filter: no per-keystroke stall; the list filters ~0.35 s after you stop; Enter applies it at once; clearing the box restores the full list; Level/Module/Command combos filter immediately (TASK-134 AC1-3). 3) Hover each Log column header edge: resize cursor; drag to resize Time/Lvl/Module/Command; columns stop at a minimum width; Message keeps filling the rest; sort by clicking a header still shows the arrow (TASK-135 AC1-3). 4) Toggle Revit theme dark<->light and switch Output/Log tabs a few times: header colours, arrows and widths hold; log capture continues after tab switches (TASK-135 AC4, output-window.md regression). 5) Close the window while typing in Filter: no error (TASK-134 AC4). Then check them, drop Blocker, mark Done.

AC1, AC2, AC4 verified by the user on 2026-12-06: manual smoke in a Debug build of Revit 2026 (resize, minimum widths, both themes, tab switches) behaved as expected.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Log columns are resizable again: the themed column-header template now carries the PART_LeftHeaderGripper/PART_RightHeaderGripper Thumbs DataGridColumnHeader needs (transparent, resize cursor); every column has a minimum width and Message remains the fill column. Headless test pins the parts. Outstanding: manual Revit smoke in both themes (AC1, AC2, AC4).
<!-- SECTION:FINAL_SUMMARY:END -->
