---
id: TASK-241
title: Core says when a staged Core update is waiting for another Revit to close
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T11:48:27Z'
updated_date: '2026-12-11T00:28:49Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-172
priority: medium
ordinal: 33100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-172 (Pass 1, M7). The Bootstrap leaves a staged Core (staging\core\) or an interrupted apply (core.apply\journal.txt) for a later start while any same-year Revit runs, and says so only in bootstrap.log. A user who always keeps two Revits open never gets the update and is not told. Core is updatable, so this needs no Bootstrap change: after start-up, if core\ or core.apply\journal.txt is still there, add a line to the start-up Output block, e.g. 'A RAD·kit Core update is waiting: close the other Revit {year} and restart.'
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 After start-up, when staging\core\ or core.apply\journal.txt is still there, the start-up Output block says a Core update is waiting and what to close (headless test on the decision)
- [x] #2 Nothing is written when neither is there
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Found at planning: TASK-164 AC#4 (51db8d1, after this task was written) already shows the Bootstrap's deferral in the start-up Output block ('RAD·kit Core update'), but no test pinned it and the line said 'another Revit of this year' and not what to close.
1. Tests first (CoreStagedUpdateTests): a deferral by another same-year Revit, and by the staging lock, each shows one info line naming the year and what to close; nothing staged shows nothing (AC#2).
2. Bootstrap: DeferralReason and the status line name 'Revit {year}' and end 'Close every other Revit {year}, then restart Revit to install it.'
3. Standard verification on every year; inline self-review (2 Standard tasks); learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor call (Claude, 2026-12-11): an interrupted apply with nothing staged (core.apply\journal.txt alone) stays log-only, as TASK-164 Pass 1 I-3 decided: its recovery restores the Core already running, so nothing waits for the user. AC#1's 'or core.apply\journal.txt' is read that way.

Revit leg (Claude, 2026-12-11, Revit 2026, this build deployed): with Revit A running, a Core staged and Revit B started, B's log and Output block said: 'A RAD·kit Core update is waiting: another Revit 2026 is running (pid 19156). Close every other Revit 2026, then restart Revit to install it.' bootstrap.log: 'Staged core update left for a later start: another Revit 2026 is running (pid 19156).' Staged copy removed afterwards. (B's close met Enscape 4.22's OnShutdown failure dialog, a third-party fault, as noted for 2025 in the smoke skill.) Standard verification: 1403 tests on R25/R26/R27, 0 warnings, format clean. Inline self-review (2 Standard tasks): the Bootstrap change is text only plus one string parameter; it binds nothing new, so BootstrapContractTests are unaffected. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TASK-164 AC#4 already showed the Bootstrap's deferral in the start-up Output block ('RAD·kit Core update'), so most of this task had landed. What was left: the line said 'another Revit of this year' and not what to do, and no test pinned it. Now the deferral names the year and ends 'Close every other Revit {year}, then restart Revit to install it.' Three CoreStagedUpdateTests pin it: a deferral by another same-year Revit (the exact line), a deferral by the staging lock, and nothing shown when nothing is staged (AC#2). An interrupted apply with nothing staged stays log-only (TASK-164 Pass 1 I-3: its recovery restores the running Core). Docs: installation.md and rc-checklist (TASK-172 leg 4) name the line. Verified on R25/R26/R27 (1403 each) and in Revit 2026 with two instances.
<!-- SECTION:FINAL_SUMMARY:END -->
