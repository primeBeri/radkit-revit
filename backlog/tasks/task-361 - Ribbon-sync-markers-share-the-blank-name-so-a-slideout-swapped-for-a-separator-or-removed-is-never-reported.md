---
id: TASK-361
title: >-
  Ribbon sync: markers share the blank name, so a slideout swapped for a
  separator (or removed) is never reported
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T04:28:09Z'
updated_date: '2026-12-16T05:52:40Z'
labels:
  - bug
  - post-v1
  - ribbon
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90215
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-305. RibbonSyncPlanner keys a panel's top-level buttons by name, and Separator and Slideout markers both have the blank name, so a panel that had a separator and gains a slideout plans nothing (the slideout appears silently at the next start), and a slideout removed in session is never reported (its buttons stay in the live slideout until a restart, while Removed skips markers since they own no live item). Fix idea: key markers by type, and report a removed slideout RestartRequired ('the slideout goes after a restart').
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A slideout added to a panel that had a separator, or removed in session, is reported (RestartRequired), with markers keyed by type in the planner
- [x] #2 A second separator added to a panel that had one is built (it was no change while all markers shared the blank key)
- [x] #3 A removed separator is reported RestartRequired ('a separator was removed — it goes after a restart'), since it cannot be hidden
- [x] #4 Unchanged markers plan nothing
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
Task 1 (Standard, TDD): PanelDiff keys a marker by type and occurrence (\u0001separator#n, \u0001slideout#n), a named button by its name; Removed reports a removed separator or slideout as AfterRestart (RestartRequired); Surviving skips markers; the AfterRestart log line takes the planned reason. Headless planner tests (second separator, removed separator, slideout added beside a separator, removed slideout, a swap, unchanged markers). ribbon.md's RestartRequired list. Task 2: validation R25/R26/R27 + format + docs; in-Revit on 2026 (the sync path). Review: inline against ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2057/2057 each (floor 2057); format clean; strict docs build clean; in-Revit on 2026.5 69/69 (the sync path, including TASK-362's separator test). Inline self-review against ribbon.md: classification in the headless planner; the executor only logs and reports. Learning capture: ribbon.md (removed markers are RestartRequired; key markers by type and occurrence). Smoke: not needed (no start-up change). No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A reload now reports every separator and slideout change: a second separator is drawn, and a removed separator or slideout is reported as taking effect after a restart. Before, they all shared one key in the sync's diff, so most of these changes were missed.

## What changed
- **The fault.** The sync planner keyed a panel's top-level buttons by name. Separator and slideout markers both have the blank name, so the first of them stood for all of them:
  - a second separator added beside one was no change, so it was never drawn (TASK-362 now draws separators);
  - a slideout added to a panel with a separator was never reported;
  - a removed separator or slideout was never reported, though neither can be taken out of a live panel.
- **Keys by type and occurrence.** A marker is keyed `\u0001separator#n` or `\u0001slideout#n`, which no button name can be. A named button keeps its name as its key.
- **Removed markers are reported.** A removed separator ("a separator was removed — it goes after a restart") or slideout ("the slideout was removed — its buttons leave it after a restart") is planned `AfterRestart`, which is RestartRequired. Nothing is hidden: a separator has no item, and the slideout is made only while a panel is built.
- **Smaller changes.**
  - `Surviving` skips markers, which have nothing inside to reconcile.
  - The `AfterRestart` log line now gives the planned reason, since it is no longer only "added".
  - `ribbon.md`'s RestartRequired list adds removed markers and says to key markers by type and occurrence.

## Tests
- Headless planner tests:
  - a second separator is built;
  - a removed separator is reported;
  - a slideout added beside a separator is reported;
  - a removed slideout is reported;
  - a slideout swapped for a separator reports both;
  - unchanged markers plan nothing.
- `RemovedKey_ThatOwnsNoLiveItem_IsLeftAlone` used a separator as its example. It now uses a button with no live items.
<!-- SECTION:FINAL_SUMMARY:END -->
