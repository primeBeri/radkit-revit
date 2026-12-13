---
id: TASK-324
title: >-
  Coloured buttons (Success, Danger, Caution) use white text: black on
  mid-green, red and orange contrasts poorly
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T11:25:36Z'
updated_date: '2026-12-12T22:43:26Z'
labels:
  - ui
  - should-v1
milestone: m-19
dependencies: []
ordinal: 33310
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner feedback 2026-12-12, from the TASK-296 check on Revit 2026. The text on Module Management's green Update (ControlAppearance.Success), red Remove (Danger) and, to a lesser extent, orange Disable (Caution) buttons is readable in both themes, but black text on those mid-tone backgrounds contrasts poorly. White text would read better. Same family: ProgressWindow's Cancel (Caution, via DialogChrome.Button). Sites: src/RadKit.Revit.Core/UI/ModuleManagementDialog.cs (Caution ~334, Success ~373, Danger ~390), src/RadKit.Revit.Core/UI/ProgressWindow.cs:61. Rules: wpf.md (never Primary: Revit never sets up its accent colours). Check the WCAG contrast ratio of each pair in both themes, and keep the TASK-296 test that bans Primary.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Success, Danger and Caution buttons show white (or theme-correct light) text in both light and dark themes, with a contrast ratio of at least 4.5:1 against each background, stated in the notes
- [x] #2 A headless test pins the foreground for those appearances, or the shared helper that sets it
- [x] #3 Checked on Revit 2026 in both themes: Module Management (Update, Remove, Disable) and the progress window's Cancel
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Measured first (headless, WPF-UI 4.3 dictionaries as Core loads them): the coloured appearances paint fixed Material-palette backgrounds in both themes (Success #4CAF50, Danger #F44336, Caution #FF9800, Info #03A9F4); text is the theme's primary text, black in Light (passes), white in Dark (2.2-3.7:1, fails). Info fails in both themes (white on #03A9F4, 2.6:1). White text on those backgrounds would fail WCAG, so the owner's white text needs deeper shades of the same colours.
1. Tests (red first): ButtonContrastTests renders DialogChrome buttons per appearance and theme and asserts the drawn text/background contrast >= 4.5:1, plus the hover and pressed brushes; switching a button back to Secondary clears the override. WpfAppearanceConventionTests: no Appearance assignment outside DialogChrome.
2. DialogChrome.SetAppearance(button, appearance): white text on Success #2E7D32, Danger #C62828, Caution #C2410C, Info #0277BD (hover/pressed #1B5E20, #B71C1C, #A84300, #01579B); clears the overrides for any other appearance. DialogChrome.Button, ModuleManagementDialog (Reload, Disable/Enable, Open, Update, Remove) and SelectFromListWindow's regex toggle go through it.
3. Standard verification; Revit 2026 screenshot of Module Management.
4. Inline self-review (wpf.md, wpf-templates.md); learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Measured contrast, white text, rest / hovered-pressed: Success #2E7D32 5.13:1 / #1B5E20 7.87:1; Danger #C62828 5.62:1 / #B71C1C 6.57:1; Caution #C2410C 5.18:1 / #A84300 6.06:1; Info #0277BD 4.80:1 / #01579B 7.40:1, the same in both themes (WPF-UI's fills do not change with the theme). Before: WPF-UI's #4CAF50/#F44336/#FF9800/#03A9F4 with the theme's text, black in Light (passes), white in Dark (2.2-3.7:1); Info 2.6:1 in both. Info (the blue OK and Reload buttons) is in scope: it failed in both themes.
Self-review catch, fixed with a test first: a local white Foreground outranks WPF-UI's disabled trigger, so a disabled coloured button drew white text on its disabled fill, invisible in the light theme (#FFFFFFFF on #4DF9F9F9). The white now applies only while the button is enabled (IsEnabledChanged); the test compares with WPF-UI's own disabled rendering.
AC#3: Revit 2026 (light theme) screenshot of Module Management after the Release R26 deploy: white text on deep green Update, blue Reload, orange Disable, red Remove; Revit closed cleanly. Dark theme: measured headless with the WPF-UI dictionaries Core merges (ButtonContrastTests), not looked at in Revit. The progress window's Cancel is DialogChrome.Button(Caution), covered by the same tests.
Rule: wpf.md's appearance paragraph now says to set appearances through DialogChrome.SetAppearance; WpfAppearanceConventionTests enforces it.

Owner check 2026-12-12: pass (white text on the Modules buttons in the dark theme).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Coloured buttons now have white text that meets WCAG's 4.5:1 contrast in both themes.

- Measured first: WPF-UI paints Success, Danger, Caution and Info in bright fixed colours in both themes with the theme's text colour. White text on them failed in the dark theme (2.2-3.7:1), and Info failed in both (2.6:1). White text on those fills would fail, so the fills are deeper shades of the same colours: 4.8-5.6:1 at rest, 6.1-7.9:1 hovered and pressed.
- DialogChrome.SetAppearance pairs each coloured appearance with white text, keeps WPF-UI's disabled look (white only while enabled), and clears the override when a button goes back to Secondary (the regex toggle). Every button's appearance goes through it: DialogChrome.Button, Module Management's five row buttons, the regex toggle.
- Tests: ButtonContrastTests renders the buttons with the WPF-UI dictionaries Core merges and measures the drawn contrast per appearance and theme, hovered and pressed, disabled against WPF-UI's own disabled look, and the reset to Secondary. WpfAppearanceConventionTests fails on any other Appearance assignment. Both seen failing first; the convention test was also mutation-checked against the old dialog.
- Checks: standard verification on 2025, 2026 and 2027 (1771 tests each, 0 warnings, format clean); Revit 2026 screenshot of Module Management (light theme).
<!-- SECTION:FINAL_SUMMARY:END -->
