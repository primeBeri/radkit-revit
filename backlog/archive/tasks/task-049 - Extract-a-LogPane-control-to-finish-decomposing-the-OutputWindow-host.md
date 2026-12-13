---
id: TASK-049
title: Extract a LogPane control to finish decomposing the OutputWindow host
status: Done
assignee: []
created_date: '2026-06-26T14:35:00Z'
updated_date: '2026-12-07T09:13:37Z'
labels:
  - refactor
  - tech-debt
  - ui
milestone: m-7
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/UI/LogPane.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - .claude/rules/wpf.md
priority: medium
ordinal: 51000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** TASK-30 extracted the Output rendering into `OutputPane`, but the Log tab (DataGrid, `ICollectionView` filtering, severity-badge converters, filter-combo refresh, Open-Log-File, auto-scroll coalescing) still lives inline in `OutputWindow`, keeping the window large. Mirroring the OutputPane extraction finishes the Phase 3 god-object decomposition.

**Outcome:** A dedicated `LogPane` type owning the Log DataGrid + filter bar + all Log state/handlers, hosted by `OutputWindow`; the window becomes a thin shell (title bar, tab strip, lifecycle).

**Handoff context:** Follow the `OutputPane` pattern from TASK-30 (`src/RadKit.Revit.Core/UI/OutputPane.cs`) — derive from a panel, build into `this`, subscribe to `OutputState.LogEntries` for the pane lifetime, and unsubscribe via an explicit `Detach()` from `OutputWindow.OnClosed` (NOT `Unloaded`, which fires on tab switches). Move `LevelBadge`/`LevelBrush` + the frozen severity brushes and the `IValueConverter`s with it. Preserve filtering, sort, auto-scroll and dark/light theming; out of scope is any behaviour change.

Deferred from TASK-30 (the Log tab was explicitly out of scope there). Ref: `.Analysis/Review_20260621.md` §2.3 (God object), Phase 3.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Log rendering (DataGrid, filter bar, severity converters, auto-scroll) lives in a dedicated LogPane type, not inline in OutputWindow
- [x] #2 OutputWindow's Log-related code is materially reduced and the window hosts the pane
- [x] #3 Filtering, sorting, auto-scroll and dark/light theming are preserved (manual Revit smoke)
- [x] #4 No regression in the Output tab
- [x] #5 The LogPane unsubscribes via an explicit Detach() called from OutputWindow.OnClosed (not Unloaded)
<!-- AC:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-29 20:08

---

Manual Revit Output/Log smoke passed (2026-06-29): filters, sort, severity badges, auto-scroll, Open-Log-File, dark/light toggle all behave as before, and repeated tab switches do not stop log capture (the Detach-not-Unloaded guarantee). AC #3/#4 confirmed.

---

created: 2026-12-07T09:13:37Z

---

P0b backlog rewrite (2026-12 audit): archived because its milestone, m-7 M-Docs, is retired (02 m-7 verdict and H-11; 06 §2 row 0a and §5). The task is Done; nothing replaces it.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Extracted the Log tab into `LogPane : DockPanel` (`src/RadKit.Revit.Core/UI/LogPane.cs`), mirroring the TASK-30 `OutputPane` extraction and finishing the Phase 3 god-object decomposition. Moved ~700 lines out of `OutputWindow` (now ~360 lines, down from 1167): filter bar (level/text/module/command), plain `DataGrid` + Option-B theming (`ApplyDataGridThemeOptionB`/`BuildColumnHeaderTemplate`/`BuildLevelColumn`), `ICollectionView` filter (`PassesLogFilter`/`PopulateLogPane`), auto-scroll coalescer (`QueueScrollLogToNewest`), `OpenLogFileClicked`, combo reconcile (`RefreshLogFilterChoices`/`RefreshComboFromEntries`), frozen severity brushes + `LevelBadge`/`LevelBrush` + the two `IValueConverter`s, and the `#if DEBUG` demo generator. `OutputWindow` now constructs `new LogPane()` as its Log tab content and is a thin chrome+tab-strip+lifecycle shell.

Key design point: unlike `OutputPane` (whose subscriptions belong to `OutputTabView`, so its `Detach()` is a no-op), `LogPane` owns its `OutputState.LogEntries.CollectionChanged` subscription directly, so `LogPane.Detach()` actually unsubscribes — and it is called from `OutputWindow.OnClosed`, never `Unloaded` (which fires on every tab switch and would silently stop log capture). Documented in `.claude/rules/wpf.md` (new "LogPane" section + updated TASK-30 section). Pruned the now-dead usings from `OutputWindow`.

Verification: Core + full solution build clean (0 warnings/errors under TreatWarningsAsErrors); headless xUnit suite 137/137 pass. AC #1/#2/#5 satisfied structurally. AC #3 (filtering/sort/auto-scroll/dark-light preserved) and #4 (no Output-tab regression) are WPF/Revit-bound and confirmed via the sweep-level manual Revit Output/Log smoke — in particular that repeated tab switches do not stop log capture (the Detach-not-Unloaded guarantee). DoD #2 (no deferred debt) / #3 (no HUML change) are N/A.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
