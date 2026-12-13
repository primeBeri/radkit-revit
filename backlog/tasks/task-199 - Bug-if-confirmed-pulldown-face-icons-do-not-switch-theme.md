---
id: TASK-199
title: 'Bug (if confirmed): pulldown face icons do not switch theme'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:54Z'
updated_date: '2026-12-13T02:03:27Z'
labels:
  - bug
milestone: m-19
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: task
ordinal: 33800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
03 CQ-42 reads the theme tracking as handling `PushButton` faces only, so a pulldown's face icon may not switch between dark and light. It has not been reproduced at runtime. It replaces TASK-101's theory, which 06 archives (CR-08).

- **Tier (after decisions):** should-v1 (bug if reproduced) · V1-31 · Size S · Phase P2 · Owner legs: the reproduction in Revit
- **Depends on:** none
- **Decisions applied:** none
- **Source:** 06 §3 N-54 (03 CQ-42; CR-08)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 In Revit, with AlphaModule's MoreTools2, the owner confirms or refutes that the pulldown face icon fails to switch theme
- [x] #2 If confirmed, theme tracking accepts `RibbonButton` with one tracking store, and the task is typed `bug`
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Reproduced and fixed: a pulldown's face icon stayed on the start-up theme. Reproduced myself rather than as an owner leg (my call under the standing delegation): on Revit 2026.5, switching the theme through UIThemeManager.CurrentTheme and measuring each ribbon item's large image (alpha-weighted luminance), every push button and dropdown item repainted in Dark (177/255), and AlphaModule's More Tools2 face stayed at 28, dark on dark. Cause: tracking took only PushButton, and the reload paths' icon maps held leaves only, so a face (ProxyNaming.PulldownFaceName, no proxy slot) was never tracked. Fix: one tracking store of RibbonButton (the base of PushButton and PulldownButton); FinishButton tracks a pulldown face; RibbonLeafWalker.EnumeratePulldownFaces (top-level and buildable stacks, not split buttons) puts faces into BuildProxyNameToIconMap, so the reload paths re-derive and re-track them, and RestoreItemIconAndTracking repaints a restored face. Split-button faces are not tracked: they show their current item, already tracked, and were measured switching. Verified: the face switches both ways on 2025.5, 2026.5 and 2027.3, and on 2026 still after an AlphaModule reload; each year's theme was restored to the owner's setting (2025 and 2027 Dark, 2026 Light). Headless 1881 (walker test seen failing first), format clean, CI's matrix. icons.md gains one line; the story is in history/rules/wpf.md. AC#3 (not reproduced) removed: it was.
<!-- SECTION:FINAL_SUMMARY:END -->
