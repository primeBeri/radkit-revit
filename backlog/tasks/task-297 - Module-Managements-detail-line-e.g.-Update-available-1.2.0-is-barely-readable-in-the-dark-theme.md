---
id: TASK-297
title: >-
  Module Management's detail line (e.g. 'Update available 1.2.0') is barely
  readable in the dark theme
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T00:25:41Z'
updated_date: '2026-12-12T22:43:26Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-296. Screenshot on Revit 2026, dark theme, 2026-12-11: the detail TextBlock under a module's name uses RadBorderBrush (ModuleManagementDialog, detailText), a border colour, so it is near-invisible on RadBackgroundBrush. Use a dimmed foreground with real contrast (both themes).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The detail line reads clearly in both themes (a dimmed foreground, not a border colour)
- [x] #2 Every dimmed text (DialogChrome.Text(dimmed: true), the Module Management detail line, the progress window's status line) reads clearly in both themes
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
Self-approved (owner's standing delegation; usage floor ok, 18% left, floor 4.6%).
Task 1 (Standard, TDD; rules: wpf.md, wpf-templates.md): a new theme key RadDimmedForegroundBrush in both RadKitTheme dictionaries (dark #A0A0A0, light #666666, about 5.3:1 on RadBackgroundBrush), used by every text drawn in RadBorderBrush today: DialogChrome.Text(dimmed: true) (the progress window's status, ChooseWindow details, UpdatesWindow headers and unload text, the slider value), Module Management's detail line and Disabled badge, OutputCommandList's sub-line, OutputPane's truncation run, SelectFromListWindow's placeholder and sub-line. Tests: ThemeTextContrastTests reads both embedded dictionaries and asserts 4.5:1 for RadForegroundBrush and RadDimmedForegroundBrush on RadBackgroundBrush; a convention test that no foreground is set to RadBorderBrush. RadBorderBrush itself is unchanged (still the border colour). Additive theme key: modules may use it.
Task 2: standard verification; Revit check of the screenshots' two places on one year, both themes (my call: one year suffices, the dictionaries are year-independent); inline review; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Widened (Claude, 2026-12-11): the progress window's status line ('RAD·kit Core 1.0.0-test.1: 1.1 of 12.4 MB (9%)', TASK-116 leg screenshot) is just as faint. Both use the 'dimmed' text style, RadBorderBrush (DialogChrome.Text(dimmed: true) and ModuleManagementDialog's detailText), so the fix belongs in the shared style: a dimmed foreground brush with real contrast in both themes, used by every dimmed text.

Red first: the theme test (no RadDimmedForegroundBrush, both themes) and the convention test (7 sites: DialogChrome.Text dimmed, Module Management detail line and Disabled badge, OutputCommandList sub-line, OutputPane truncation run, SelectFromListWindow placeholder and sub-line). Measured: dark #A0A0A0 on #2D2D2D and light #666666 on #F5F5F5, both about 5.3:1 (the test prints and asserts 4.5:1). Standard verification: 1821 on each year, 0 warnings, format clean. Revit run dropped (my call): the test measures the very dictionaries ThemeManager merges, and the new key resolves as RadForegroundBrush does; readability is a human judgement, so a one-minute look is in MANUAL-CHECKS. Inline review against wpf.md: SetResourceReference kept (theme toggle still swaps it); RadBorderBrush unchanged for borders and separators. Docs: the new key is additive (modules may use it); no doc lists the theme keys individually. Learning capture: enforced by NoTextIsDrawnInTheBorderBrush, whose failure message names the fix; nothing to record.

Owner check 2026-12-12: dimmed text readable in the dark theme; in the light theme all button contrast is good except that a disabled coloured button's text is slightly too faint, which is WPF-UI's own disabled look (TASK-324 keeps it on purpose): TASK-334.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Dimmed text now reads clearly in both themes. It was drawn in RadBorderBrush, a border colour at about 2:1 on the dialog background, which the owner found near-invisible in the dark theme. A new theme key, RadDimmedForegroundBrush (dark #A0A0A0, light #666666, about 5.3:1 on RadBackgroundBrush), is used by every such text: DialogChrome.Text(dimmed: true) (the progress window's status line, choice details, the Updates window's headers and unload text, the slider value), Module Management's detail line and Disabled badge, the Output command list's sub-line, the Output pane's truncation note, and the list picker's placeholder and sub-line. ThemeTextContrastTests reads both embedded theme dictionaries and asserts 4.5:1 for the normal and dimmed text brushes; NoTextIsDrawnInTheBorderBrush keeps text out of the border colour. Standard verification on all three years (1821 each); a one-minute look in Revit is with the owner.
<!-- SECTION:FINAL_SUMMARY:END -->
