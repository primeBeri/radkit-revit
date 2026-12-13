---
id: TASK-334
title: A disabled coloured button's text is slightly too faint in the light theme
status: To Do
assignee: []
created_date: '2026-12-12T22:43:27Z'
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
- [ ] #1 A disabled coloured button's text reaches the measured target contrast on its fill in the light theme, still looks disabled, and the dark theme is unchanged
- [ ] #2 ButtonContrastTests asserts the disabled contrast in both themes, and a re-enabled button still has white text
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
