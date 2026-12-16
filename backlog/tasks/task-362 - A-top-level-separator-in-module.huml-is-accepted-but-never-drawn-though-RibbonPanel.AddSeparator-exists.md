---
id: TASK-362
title: >-
  A top-level separator in module.huml is accepted but never drawn, though
  RibbonPanel.AddSeparator exists
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T04:28:41Z'
updated_date: '2026-12-16T05:37:21Z'
labels:
  - bug
  - post-v1
  - ribbon
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90212
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-305. module-manifest.md lists separator as a top-level button type and validation accepts it, but RibbonBuilder.BuildButton skips it ('use separators inside pulldown items only'), at start-up and in session, so an author's separator silently does nothing. Revit's API has RibbonPanel.AddSeparator() ('won't be shown if there are no items already added'). Fix: build it in BuildPanel with AddSeparator; then RibbonSyncPlanner.Added must plan an added separator again (TASK-305 made it plan nothing because nothing was built): in session it appends at the panel end, ApproximatelyPlaced. Until then module-manifest.md says it is not drawn.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A top-level separator is drawn with RibbonPanel.AddSeparator at start-up
- [x] #2 One added in session is planned again (ApproximatelyPlaced, appended at the panel end), undoing TASK-305's skip
- [x] #3 module-manifest.md no longer says it is not drawn
- [x] #4 The in-session report names the separator ('a separator was added …'), since it is reported against its panel
- [x] #5 AdWindowsBridge.ItemKinds lets the in-Revit tier see a separator, which GetItems() never returns
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard, TDD): BuildButton draws a top-level separator with RibbonPanel.AddSeparator (on every year's reference docs); RibbonSyncPlanner.Added plans it as Build (ApproximatelyPlaced), its reason starting 'a separator was'; a diagnostic probe AdWindowsBridge.ItemKinds (beside PanelContainsItem) for the in-Revit test. Headless planner test flipped from TASK-305's PlansNothing; an in-Revit test (a panel built with one, a reload adding one), red against the old builder/planner, then green. Docs: module-manifest.md, ribbon.md (a separator can never be hidden). Task 2: validation R25/R26/R27 + format + docs; in-Revit on 2026. Review: inline self-review against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2052/2052 each (floor unchanged: a test flipped); format clean; strict docs build clean; in-Revit on 2026.5: red (builder and planner reverted) failed only the new test with 'items: RibbonButton, RibbonButton' (68/69), green 69/69. Smoke on 2025, 2026 and 2027: legs 349-1, 349-2 and 039-1 PASS (start-up ribbon unharmed). Minor call: no top-level separator added to AlphaModule (other legs depend on its layout); the start-up path runs the same BuildPanel/BuildButton the in-Revit test drives. Inline self-review against ribbon.md. Learning capture: ribbon.md line (a separator can never be hidden). No drafts; TASK-361 is the follow-up.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A top-level `separator` in `module.huml` is now drawn. Before, the manifest accepted it and the ribbon silently skipped it.

## What changed
- **Build.** `BuildButton` draws a top-level separator with `RibbonPanel.AddSeparator()`.
  - The call is in the reference assemblies of every supported year (2025, 2026, 2027).
  - Revit draws none before a panel's first button.
- **Sync.**
  - `RibbonSyncPlanner.Added` plans an added separator again, undoing TASK-305's skip, which was right only while nothing was drawn.
  - It is built like any new item: appended at the panel end, ApproximatelyPlaced.
  - It has no name, so its report line is written against its panel. The reason now starts "a separator was added …", so the notice doesn't read as if the panel was added.
- **Probe.** `AdWindowsBridge.ItemKinds(panel)` lists the AdWindows item types of a panel, in order. It sits beside the TASK-104 probe `PanelContainsItem`. `GetItems()` never returns a separator, so only the AdWindows model shows one is drawn.
- **Docs and rule.**
  - `module-manifest.md` says what a top-level separator draws, and that one removed in session stays until a restart.
  - `ribbon.md` says a separator can never be hidden, because `AddSeparator` returns nothing.

## Tests
- **Headless:** an added top-level separator is planned Build, ApproximatelyPlaced, with no item names and the separator reason. This replaces TASK-305's `AnAddedTopLevelSeparator_PlansNothing`.
- **In-Revit:** `ATopLevelSeparator_IsDrawn_WithItsPanel_AndWhenAReloadAddsOne`.
  - A panel built with a separator shows Button, Separator, Button.
  - A reload that adds one draws it and reports it.
  - Against the old builder and planner it failed with "items: RibbonButton, RibbonButton" (68/69); with the fix it passes (69/69), on 2026.5.

## Follow-up
TASK-361: markers share the blank name in the planner. A second added separator, or a removed one, is not yet reported.
<!-- SECTION:FINAL_SUMMARY:END -->
