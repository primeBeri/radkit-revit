---
id: TASK-13
title: 'Phase B — Output window: element links, auto-show, keep-on-top'
status: Done
assignee: []
created_date: '2026-06-20 23:02'
updated_date: '2026-06-21 21:02'
labels: []
milestone: m-8
dependencies:
  - TASK-12
priority: high
ordinal: 15000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
PyRevit output.linkify + auto-pop parity, WPF-native (no WebView2).

Linkify: add IOutputChannel.WriteElementLink(ElementId id, string? label = null) (+ NullOutputChannel no-op). Core: new OutputEntryKind.ElementLink; OutputEntry gains long? ElementIdValue (store id.Value, not the ElementId/Element); CoreOutputChannel.WriteElementLink; OutputWindow.AppendOutputEntry renders a RadAccentBrush Hyperlink whose Click calls SelectElementInRevit(long?) — resolve active UIDocument lazily, null-check GetElement, Selection.SetElementIds + ShowElements.

Active doc access: store the current UIApplication in CommandRegistry (AppDomain-backed, cross-ALC safe) set at the top of RadKitCommandProxy.Execute; resolve ActiveUIDocument lazily at click time (never cache UIDocument).

Auto-show: OutputWindow.EnsureVisibleForOutput() — create+show on Output tab when not loaded; no-op (no focus theft) when already visible. Called from CoreOutputChannel write paths for Line/Header/ElementLink.

Keep-on-top: toolbar toggle flipping Window.Topmost, themed per existing toolbar button pattern.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Output.WriteElementLink renders a clickable themed link; clicking selects+shows the element in Revit; deleted ids are ignored safely
- [ ] #2 Output window auto-opens on the Output tab when a command writes output and is not already visible; does not steal focus if already open
- [ ] #3 Keep-on-top toggle keeps the window above Revit and reflects state
- [x] #4 Current UIApplication is shared cross-ALC via CommandRegistry and stays fresh per command dispatch
- [x] #5 Core solution builds clean
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Implemented. SDK: `IOutputChannel.WriteElementLink(ElementId, label?)` (+ NullOutputChannel no-op). Core: `OutputEntryKind.ElementLink`, `OutputEntry.ElementIdValue` (raw long), `CoreOutputChannel.WriteElementLink`, `OutputWindow.AppendOutputEntry` ElementLink case (RadAccentBrush Hyperlink) + `SelectElementInRevit` (lazy ActiveUIDocument, null-checked). Cross-ALC current UIApplication via `CommandRegistry.CurrentUiApplication` (AppDomain-backed), set each `RadKitCommandProxy.Execute`. Auto-show: `OutputWindow.EnsureVisibleForOutput()` called from CoreOutputChannel Line/Header/Link writes (no-op when visible). Keep-on-top toggle added to output toolbar (Topmost). Builds 0 warnings. AC#1/#2/#3 (clickable selection, auto-open, keep-on-top behaviour) require manual verification in Revit 2026 — pending.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
