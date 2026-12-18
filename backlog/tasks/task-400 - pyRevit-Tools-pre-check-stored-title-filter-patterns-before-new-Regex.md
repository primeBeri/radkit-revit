---
id: TASK-400
title: 'pyRevit Tools: pre-check stored title-filter patterns before new Regex'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T15:51:54Z'
updated_date: '2026-12-18T16:39:25Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41770
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.10 (Pass 2 review, out of scope). TabColouringPlan.CompileFilters (radkit-module-pyrevit-tools, Toggles/TabColouringPlan.cs) runs new Regex on each title filter read from settings.huml inside a catch, once per TabRestyler (Tab Colouring start or an options change). The Settings window now refuses to save an invalid pattern, so a bad one only arrives by a hand edit or an older pyRevit-format file; but each such compile throws a first-chance exception in the module frame, which can pin the ALC on hot reload (RAD·kit loader.md). Fix: skip patterns for which TabColouringMenu.IsValidPattern is false before new Regex (same 'unusable' warning). Small; headless test with a first-chance counter like PatternCheckTests.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 CompileFilters skips a stored pattern that TabColouringMenu.IsValidPattern refuses, before new Regex, with the same unusable warning; a headless test counts no first-chance exception for an unfinished stored pattern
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
Self-approved (standing delegation). radkit-module-pyrevit-tools, branch feat/task-400-precheck-stored-patterns from feat/task-399-save-out-of-layout, local only. (1) Red first, headless: CompileFilters over stored unfinished patterns (*Central*, a(, [x, trailing backslash) names them unusable with no first-chance exception (counter as in PatternCheckTests). (2) CompileFilters: a pattern TabColouringMenu.IsValidPattern refuses goes to unusable before new Regex; the compile then cannot throw a parse error, so its catch goes. (3) Headless suite R25-R27, format; no in-Revit change (TabRestyler unchanged).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
radkit-module-pyrevit-tools 0f… see git log; branch feat/task-400-precheck-stored-patterns (stacked on feat/task-399-save-out-of-layout; local). Red first: AnUnfinishedStoredPattern_IsDropped_WithoutThrowing counted 4 first-chance exceptions for *Central*, a(, [x and a trailing backslash. Fix: CompileFilters sends a pattern IsValidPattern refuses to unusable before new Regex; the now-dead catch around the compile is gone (IsValidPattern has already compiled it). The 'unusable' warning in TabRestyler is unchanged. Verification: headless 348/348 on R25, R26, R27; 0 warnings each; format clean. No in-Revit tier: TabRestyler's call is unchanged. Learning capture: nothing to record.

Commit: 0ce8a74 (the line above has a placeholder for it).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Tab Colouring's title filters from settings.huml are now pre-checked before they are compiled. TabColouringPlan.CompileFilters sends a pattern that TabColouringMenu.IsValidPattern refuses (empty, or plainly unfinished such as *Central*, a(, [x, a trailing backslash) straight to the unusable list, so it no longer throws a first-chance exception in the module frame, which can keep the module from unloading. The Settings window already refused such patterns; this covers hand-edited or older files. Test first (headless, first-chance counter: 4 then 0). Verified: headless 348/348 on R25-R27, 0 warnings, format clean. Module commit 0ce8a74, local only.
<!-- SECTION:FINAL_SUMMARY:END -->
