---
id: TASK-277
title: Themed ScrollBar for the UI-service dialogs in dark theme
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T07:28:32Z'
updated_date: '2026-12-16T11:19:59Z'
labels:
  - post-v1
  - ui
milestone: m-20
dependencies: []
ordinal: 91700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-087 (Pass 1, O1). ChooseWindow and SelectFromListWindow (SelectFromListWindow.cs:96) use a plain ScrollViewer, so the scrollbar is the OS default (light) in Revit's dark theme. A code-only ScrollBar template in DialogChrome (Rad*Brush references, as wpf-templates.md does for ComboBox/TextBox) would fix both.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ChooseWindow's and SelectFromListWindow's scrollbars paint from RadKit's theme brushes, so they are dark in Revit's dark theme and follow a theme switch (headless test, red first)
- [x] #2 The scrollbar thumb reaches at least 3:1 against the dialog background in both themes (WCAG 1.4.11), pinned by a test
- [x] #3 Seen in Revit in both themes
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
1. (Standard) DialogChrome.ThemeScrollBars(scope): an implicit ScrollBar style (thin track on RadBackgroundBrush, thumb on RadDimmedForegroundBrush, RadForegroundBrush on hover/drag), parsed from a XAML string because a Track's Thumb and RepeatButtons are property values a FrameworkElementFactory cannot express; DynamicResource only, so it follows a theme switch. Applied in ChooseWindow and SelectFromListWindow (Pattern B: no WPF-UI at window scope). Headless StaFacts red first: each window's vertical scrollbar paints from the Rad brushes; the thumb brush reaches 3:1 (WCAG 1.4.11) on the background in both themes (RadBorderBrush is 1.9:1 dark, 1.5:1 light, so not it). Rules: wpf.md, wpf-templates.md.
2. Validation: standard verification; a look in Revit 2026 in both themes (the dialogs opened through rvt-mcp, captured).
3. Inline self-review. 4. Learning capture: wpf-templates.md gains the ScrollBar entry if it lists the code-only templates.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Paused at the owner's request (2026-12-16 ~10:25 UTC), before commit. Done: DialogChrome.ThemeScrollBars + tests (red then green), applied in ChooseWindow and SelectFromListWindow; seen in Revit 2026.5 in both themes; wpf-templates.md entry; summary drafted. Resume from: read the verification log (verify277), rebase onto master d87587a (#68 merged: floor 2119 + 4 = 2123; SelectFromListWindow.cs touched by both, different lines), confirm R26, close the task, commit, PR.

Verification before the rebase: R25/R26/R27 0 warnings, 2122 headless each, format clean.

Resumed 2026-12-16. Rebased onto d87587a (floor 2119 + 4 = 2123); R26 0 warnings, 2123/2123. Inline self-review (wpf.md, wpf-templates.md): moved the ScrollBar block above the TextBox section header it had split; format clean. Learning capture: the wpf-templates.md entry (every scrolling Pattern B window calls ThemeScrollBars); nothing else.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The Choose and SelectFromList dialogs' scrollbars now follow RAD·kit's theme: a thin track on the dialog background and a rounded thumb. Before, Aero2's scrollbar paints from `SystemColors`, so it stayed light in Revit's dark theme.

## Change
- **`DialogChrome.ThemeScrollBars(window)`** puts an implicit `ScrollBar` style in the window's resources:
  - a 10 px track on `RadBackgroundBrush`;
  - a thumb on `RadDimmedForegroundBrush` (`ScrollThumbBrushKey`), turning `RadForegroundBrush` on hover or drag;
  - page RepeatButtons that draw nothing;
  - a horizontal variant.
- **Why it is parsed from XAML.** A Track's Thumb and RepeatButtons are property values, which a `FrameworkElementFactory` can't express. The XAML names only PresentationFramework types and resolves every brush with `DynamicResource`, so it follows a theme switch. Core already loads its theme dictionaries with `XamlReader`.
- **Where it applies:** `ChooseWindow` and `SelectFromListWindow`, the dialogs that scroll. They are Pattern B windows, so WPF-UI's scrollbar can't be merged at window scope (`wpf.md`).
- **Thumb colour (minor call):** `RadBorderBrush`, the obvious choice, is only 1.9:1 on the dark background and 1.5:1 on the light one. `RadDimmedForegroundBrush` is about 5.3:1 in both, above WCAG 1.4.11's 3:1 for controls.
- **Rule:** `wpf-templates.md` gains a ScrollBar entry: every Pattern B window that scrolls calls `ThemeScrollBars`.

## Tests
- **`DialogScrollBarTests`**, headless STA:
  - each dialog's vertical scrollbar paints its track and thumb from the window's Rad brushes. This was red first: Aero2's colours were drawn.
  - the thumb brush reaches 3:1 on the background in both themes.
- **In Revit 2026.5**, through rvt-mcp, with RAD·kit's theme switched in-process by `ThemeManager.SwapThemeDict`, the path Revit's theme event takes:

  | Theme | Track | Thumb | Width | Dialogs |
  |---|---|---|---|---|
  | Dark | `#2D2D2D` | `#A0A0A0` | 10 px | both |
  | Light | `#F5F5F5` | `#666666` | 10 px | both |

  Each colour matches the theme's own brush. Captures were taken; they stay local.
<!-- SECTION:FINAL_SUMMARY:END -->
