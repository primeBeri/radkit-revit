---
id: TASK-334
title: A disabled coloured button's text is slightly too faint in the light theme
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T22:43:27Z'
updated_date: '2026-12-13T01:39:33Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33637
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-297's owner check (2026-12-12). In the light theme, a disabled Success/Danger/Caution/Info button (e.g. Module Management's Update or Remove when nothing applies) draws WPF-UI's own disabled look, which the owner found slightly too faint; every other button's contrast is good, and dark is fine. TASK-324 keeps WPF-UI's disabled look on purpose (DialogChrome.ApplyText clears the white Foreground while disabled; ButtonContrastTests.ADisabledColouredButton_LooksDisabled_LikeWpfUisOwn_AndRecoversWhenEnabled asserts it). Fix: while disabled, set a text colour that still reads as disabled but is legible in the light theme (WCAG exempts disabled controls; aim for about 3:1 on the disabled fill, against WPF-UI's current value, measured), keeping the dark theme as it is; replace the 'like WPF-UI's own' assertion with the measured target in both themes.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A disabled coloured button's text reaches the measured target contrast on its fill in the light theme, still looks disabled, and the dark theme is unchanged
- [x] #2 ButtonContrastTests asserts the disabled contrast in both themes, and a re-enabled button still has white text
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
1. Measure WPF-UI's disabled look as drawn in Core's dialogs (text and fill composited over RadBackgroundBrush). 2. A theme key RadDisabledButtonTextBrush (light stronger, dark = WPF-UI's own) referenced by DialogChrome.ApplyText while a coloured button is disabled. 3. ButtonContrastTests: disabled contrast in [3, 4.5) per appearance and theme; WPF-UI's disabled fill kept; dark text unchanged; re-enabled white.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A disabled coloured button (Success, Danger, Caution, Info; e.g. Module Management's Update or Remove when nothing applies) now draws its text in the theme's RadDisabledButtonTextBrush on WPF-UI's disabled fill. Measured as seen, composited over the dialogs' RadBackgroundBrush: light was WPF-UI's #5C000000, 2.51:1, which the owner found too faint, and is now #8A8A8A, 3.19:1; dark keeps WPF-UI's own #5DFFFFFF, 3.02:1, which the owner found fine. The band is at least 3:1 (legible; WCAG's bar for large text and non-text contrast, as disabled controls are exempt) and under 4.5:1, the enabled text's minimum, so it still reads as disabled. A re-enabled button still has white text. ButtonContrastTests replaces the 'like WPF-UI's own' assertion with the measured band per appearance and theme (light seen failing at 2.51:1 first), plus WPF-UI's disabled fill kept, the dark text unchanged and white again when re-enabled. Headless 1874, format clean, CI's matrix; the owner may glance at the light theme (MANUAL-CHECKS).
<!-- SECTION:FINAL_SUMMARY:END -->
