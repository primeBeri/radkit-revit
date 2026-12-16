---
id: TASK-305
title: >-
  An added top-level separator is reported 'added at the end' though nothing is
  built
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T05:13:00Z'
updated_date: '2026-12-16T04:35:20Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90210
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192. RibbonSyncPlanner plans a Build for a top-level Separator added to a kept panel (RibbonSyncPlannerTests pins that an added marker is planned). RibbonBuilder.BuildButton skips separators in session, yet SyncModuleButtons reports the item ApproximatelyPlaced 'added at the end', so the Output notice claims a change that did not happen. Predates TASK-192 (the old SyncModuleButtons did the same). Fix: report a separator added after start-up as RestartRequired ('a separator appears after a restart'), or plan nothing for it; headless test on the planner/report.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A top-level separator added to a kept panel is planned as nothing and reported nowhere: RibbonBuilder never builds one, at start-up either (headless planner test)
- [x] #2 A slideout marker added to a kept panel is reported RestartRequired ('a slideout was added', under 'Applies only after a Revit restart') and nothing is built (headless planner and notice tests)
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
Premise corrected: the task proposed 'a separator appears after a restart', but a top-level separator is never built (BuildButton skips it at start-up too), so the honest plan is nothing. The slideout marker had the same false 'added at the end' report; it does take effect at the next start (BuildPanel's AddSlideOut), so it gets a new ButtonSyncKind.AfterRestart (RestartRequired, report only). Task 1 (Standard, TDD): RibbonSyncPlanner.Added skips Separator, plans AfterRestart for Slideout; RibbonBuilder.ApplyButtonAction logs and reports AfterRestart; tests replace AnAddedMarker_IsBuilt_AsAnyNewButtonIs. Task 2: validation R25/R26/R27 + format; in-Revit tier on 2026 (RibbonBuilder changed). Review: inline self-review against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also (TASK-192 review): a Slideout declared in session builds nothing, yet buttons added after it are reported 'added into the panel's slideout' though no slideout exists; and RibbonSyncPlannerTests.cs's comment on an added Separator says it adds one at the panel end, which BuildButton does not.

Validation: R25/R26/R27 0 warnings, headless 2045/2045 each (floor 2045); format clean; strict docs build clean; ModuleManifestReferenceTests after the doc edit 2/2; in-Revit tier 67/67 on 2026.5 (RibbonBuilder changed). Inline self-review against ribbon.md: classification stays in the planner (headless), the ribbon layer only logs and reports AfterRestart; the notice wording follows the tier split (never call ApproximatelyPlaced restart-required). Learning capture: one imperative line in ribbon.md (plan nothing for what is never built), since an agent would otherwise plan a build for a marker. Smoke: not needed (no start-up change; the sync path is covered by the in-Revit tier and the planner tests). Drafts: DRAFT-002 -> TASK-361, DRAFT-003 -> TASK-362, both Bug Fixes, low, post-v1.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A ribbon reload no longer claims a change that did not happen when a module adds a top-level separator or a slideout to a panel that is already built.

## What changed
- **The fault.** The sync planned a Build for any added key, including the two markers. `BuildButton` builds neither in session, yet the Output notice reported each as "added at the end of the panel".
- **Separator: nothing is planned.** RAD·kit never draws a top-level separator, at start-up either.
  - The task suggested reporting "a separator appears after a restart", which would also have been untrue.
  - Revit's API does offer `RibbonPanel.AddSeparator`, so drawing it is now TASK-362.
  - `module-manifest.md` says a top-level separator is not drawn yet.
- **Slideout: reported for the next restart.** A slideout is made only while a panel is built (`AddSlideOut`), so one added in session takes effect at the next start.
  - The new `ButtonSyncKind.AfterRestart` reports it as RestartRequired, which shows as "panel 'X' — a slideout was added" under "Applies only after a Revit restart:". Nothing is built.
- **Rule.** `ribbon.md` adds the added slideout to the RestartRequired list and says to plan nothing for what is never built.

## Tests
- Headless: an added top-level separator plans nothing; an added slideout is planned AfterRestart and RestartRequired, with no items; the notice line.
- The old test that pinned the buggy behaviour (`AnAddedMarker_IsBuilt_AsAnyNewButtonIs`) is replaced.

## Drafts, promoted (Bug Fixes, low)
- **TASK-361:** markers share the blank name, so a slideout swapped for a separator, or removed in session, is never reported.
- **TASK-362:** a top-level separator is accepted but never drawn.
<!-- SECTION:FINAL_SUMMARY:END -->
