---
id: TASK-031
title: Add the master/detail command-history list to the Output tab
status: Done
assignee: []
created_date: '2026-06-21 21:07'
updated_date: '2026-06-27 09:54'
labels: []
milestone: m-12
dependencies:
  - TASK-029
  - TASK-030
modified_files:
  - src/RadKit.Revit.Core/Output/OutputHistory.cs
  - src/RadKit.Revit.Core/Output/OutputViewMode.cs
  - src/RadKit.Revit.Core/Output/OutputViewSelection.cs
  - src/RadKit.Revit.Core/Output/OutputState.cs
  - src/RadKit.Revit.Core/Output/CoreOutputChannel.cs
  - src/RadKit.Revit.Core/Output/OutputEntryKind.cs
  - src/RadKit.Revit.Core/UI/OutputTabView.cs
  - src/RadKit.Revit.Core/UI/OutputCommandList.cs
  - src/RadKit.Revit.Core/UI/OutputPane.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - src/RadKit.Revit.SDK.Tests/OutputHistoryTests.cs
  - src/RadKit.Revit.SDK.Tests/OutputViewSelectionTests.cs
  - .claude/rules/wpf.md
priority: high
ordinal: 33000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The current flat newest-on-top stream reads more like a log than output focused on the current command. A narrow left command list (Last command / All / individual recent commands) with the output pane on the right keeps output focused by default while preserving history to inspect — and avoids PyRevit-style multiple-window propagation.

**Outcome:** A left column with pinned "Last command" and "All commands" view-modes above a rule, then the individual recent commands; selection drives what the right pane renders; the default view is the last command.

**Handoff context:** Auto-advance rule is the key UX decision: a newly started command follows into view only when "Last command" is selected; if the user has pinned an individual command or "All", do not hijack their view. The running command's block must update live while it is the selected view. Depends on the OutputHistory model and the OutputPane extraction.

**Estimate:** ~2 ideal-dev-days.

Ref: brainstorm — output v2 master/detail.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Left column shows 'Last command' and 'All commands' view-modes separated by a rule, above the list of individual recent commands newest-first
- [x] #2 Default view is the last command; 'All commands' shows every retained block newest-first; selecting an individual command shows only that block
- [x] #3 A newly started command auto-advances the view only when 'Last command' is selected; a pinned individual or 'All' selection is not hijacked
- [x] #4 The currently running command's block updates live while it is the selected view
- [x] #5 Element links work in historical blocks, resolving ids lazily with no Revit object retained
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Wired `OutputHistory` in as the single backing store (replacing the flat `OutputState.OutputEntries`) and built the master/detail Output tab.

**Model (Revit-free, headless-tested):** added change events to `OutputHistory` (`BlockStarted`/`EntryAppended`/`BlockEnded`/`BlockEvicted`/`Cleared`); new `OutputViewMode` value type and the pure `OutputViewSelection` reducer encoding the auto-advance rule (AC#3) and view-action table (AC#2/#4).

**Wiring:** `OutputState` now hosts `OutputHistory History` and forwards `AppendOutput`/`BeginCommand`/`EndCommand`/`ClearOutput` to it (UI-thread-marshalled); `OutputEntries` deleted; `HasOutput` added. `CoreOutputChannel` reduced to a thin forwarder (lazy-flush + `CommandStart`/`CommandEnd` markers removed; those enum members reserved). Header/footer now derived from block metadata at render time.

**UI (code-only WPF):** new `OutputTabView : Grid` (master `OutputCommandList` + `GridSplitter` + detail `OutputPane`) owns all history subscriptions + the single `Detach()`; new `OutputCommandList` hand-rolled master list (pinned Last/All rows + rule + per-block rows newest-first); `OutputPane` converted to a view renderer (`ShowView`/`RenderBlock`/`AppendLive`) — full re-render on structural events, O(1) live append on `EntryAppended`. `OutputWindow` hosts the tab view. "All commands" view renders a themed rule between consecutive command blocks for stronger separation.

**Tests:** 118 headless xUnit pass — new `OutputViewSelectionTests` (full reducer table incl. pinned-not-hijacked + pinned-evicted fallback) and extended `OutputHistoryTests` (event coverage). All WPF/Revit paths manually verified in Revit 2026 (AC#1–#5, dark/light, Copy/Export, Clear keeps Log tab, subscriptions survive tab switches, element links in historical blocks).

Rules captured in `.claude/rules/wpf.md`. Follow-up TASK-052 logged for the now-dead `duration` param on `CoreOutputChannel.EndCommand`.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
