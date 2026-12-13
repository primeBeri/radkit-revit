---
id: TASK-298
title: Revit crashes when a RAD·kit window needs a scrollbar (WPF-UI icon font size)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T01:20:11Z'
updated_date: '2026-12-11T01:34:40Z'
labels:
  - bug
  - must-v1
milestone: m-19
dependencies: []
priority: high
ordinal: 33150
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-171 (Revit smoke). Opening Module Management with 8 modules (enough rows to need a vertical scrollbar) ends Revit 2026: journal 'Exception was thrown from the ExternalCommand- The invocation of the constructor on type Wpf.Ui.Controls.SymbolIcon ... threw an exception', then Revit's error TaskDialog fails and the process ends (0xc000000d). Root cause, measured in Revit 2026.5 through rvt-mcp: WPF-UI 4.3's FontIcon constructor reads UiApplication.Current.Resources["DefaultIconFontSize"]; in Revit that is Revit's Application.Resources, which lacks the key (the ControlsDictionary holding it is merged at window scope by design), so SetCurrentValue(FontSize, null) throws. Every WPF-UI template with a SymbolIcon is affected: the ScrollBar's arrows (any window using ApplyWpfUiControls whose content overflows), and plain ComboBox/TextBox under the ControlsDictionary. Seeding Application.Current.Resources["DefaultIconFontSize"] = 16.0 (WPF-UI's own value) made a tall ScrollViewer, a ComboBox and a TextBox under ApplyWpfUiControls lay out without error.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Core seeds DefaultIconFontSize at application scope (only when absent, from WPF-UI's own dictionary) before any RAD·kit window is built
- [x] #2 In Revit, a window using ApplyWpfUiControls whose content overflows lays out without an exception (in-Revit test, seen failing first)
- [x] #3 Module Management with enough modules to scroll opens in Revit on every supported year (smoke)
- [x] #4 wpf.md says why, and Pattern A no longer calls a ScrollViewer safe on its own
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
1. WpfUiIconFontSize (Core/Icons, Revit-free): Key, Value 16.0, Ensure(appResources) adds when absent. 2. ThemeManager: Ensure after MergeInitialWpfUiTheme's app-scope merge and at the top of ApplyWpfUiControls. 3. Headless tests (non-parallel WPF Application collection, shared with WpfUiSplitScopeTests): value equals WPF-UI's; Ensure respects an existing value; with the theme at app scope and the key removed a scrolling window throws, seeded it lays out. 4. In-Revit test: ApplyWpfUiControls + overflowing ScrollViewer lays out (red without step 2). 5. wpf.md line + history; draft for Pattern B. 6. Standard verification; smoke: Module Management with 8 modules opens on 2025/2026/2027.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verified: standard verification on 2025/2026/2027 (1434 tests each, 0 warnings, samples built, format clean). In-Revit 2026: 45/45; the new WpfUiIntegrationTests test seen failing with the ThemeManager change stashed. Smoke (scratchpad smoke298: 2 fixtures installed, Module Management opened and shrunk to 300 px through UIA so it must scroll): PASS on 2025 (9 rows), 2026 (8), 2027 (6); one scrollbar each, Revit alive and closed normally. Before the fix the same open ended Revit on 2025 and 2027 too. Learning: wpf.md line + history entry (passes the admission test: an agent would keep the split scope and never guess the app-scope key). Drafts: DRAFT-002 promoted to TASK-299 (Ideas, post-v1): revisit Pattern B.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Opening Module Management with enough modules to scroll ended Revit (journal: Wpf.Ui.Controls.SymbolIcon constructor threw). WPF-UI 4.3's FontIcon reads DefaultIconFontSize from the application's resources once they hold a WPF-UI dictionary, which Core's start-up theme merge makes true; the key lives in the controls dictionary, kept at window scope by design, so the first scrollbar arrow threw inside layout. Any RAD·kit window using ApplyWpfUiControls that overflowed was affected. Fix: WpfUiIconFontSize.Ensure seeds WPF-UI's own value (16) at app scope when absent, from MergeInitialWpfUiTheme and ApplyWpfUiControls; one plain value, no style, so Revit's controls are untouched. Tests: headless (crash reproduced with the theme at app scope; value pinned to WPF-UI's; existing values respected), in a non-parallel collection shared with WpfUiSplitScopeTests (they share the one WPF Application); in-Revit, red without the fix. Smoke on 2025/2026/2027: Module Management shrunk until it scrolls stays open.
<!-- SECTION:FINAL_SUMMARY:END -->
