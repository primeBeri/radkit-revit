---
id: TASK-350.01
title: 'pyRevit port: all Wipe commands'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:07:59Z'
updated_date: '2026-12-17T02:19:17Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41710
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. Project › Wipe holds scripts that delete classes of unused or unwanted elements, behind selectors. Four are already ported (Unused View Templates, Unused Filters, Unused Views, All Constraints); this task ports the rest of the group.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every command in pyRevit's Project › Wipe group exists in the module, with pyRevit's behaviour, confirmations and undo as one transaction
- [ ] #2 Each command's pure part (what it would delete) has a headless test; an in-Revit test or smoke covers the deletion on every year
- [ ] #3 The gap analysis lists each command and any gap it exposed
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
Port each remaining pyRevit Project › Wipe command into radkit-module-pyrevit-tools (local repository, committed, never pushed: owner decision 2026-12-17), each as a command class over a Revit-free plan with headless tests, red first; record every command and deviation in that repository's docs/gap-analysis.md; build and test on 2025 and 2026 (the module has no 2027 configuration until TASK-129); a read-only Revit leg on 2025 and 2026 for the load and ribbon; in-Revit coverage of the deletions and 2027 follow TASK-129's move onto the module template (TASK-184's harness).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-17 overnight (Claude): every row of pyRevit's Project › Wipe group is ported, on branch feat/task-350.01-wipe-ports of the local radkit-module-pyrevit-tools repository (11 commits, not pushed). New: Empty Tags, Empty Elevation Tags, Arrowheads Types, SubCategories, Site Designer Line Styles, Data Schema, AVF, All Project Parameters, Selected Families, Unpurgable Viewport Types, Collab Cache, External Services, Model Components (pyRevit's 51 actions plus one per workset), Deep Purge. Each decision is a Revit-free plan with headless tests (97, red first, on 2025 and 2026); ManifestCommandsTests checks every module.huml command names a command class (metadata read, no Revit load). docs/gap-analysis.md (AC#3) lists every command and deviation. Undo: Model Components and Data Schema runs are one undo step (transaction group). ProductionReadiness Pass 1: 0 Critical, 3 Important (Project Parameters deleted more than pyRevit; Collab Cache could damage an open model's cache; Deep Purge rebuilt a usage set per pattern), 6 Minor; all fixed except one optional (Empty Tags message on a view that holds no elements, as pyRevit); re-review PASS. Revit: read-only legs on 2025 and 2026 (scratchpad run350.ps1, UIA): the module loads, the Wipe pulldown is on the ribbon, no warnings but the known missing icons. Open: AC#2's in-Revit coverage of the deletions on every year, and 2027, wait for TASK-129 (template move, TASK-184 harness); a Collab Cache check with a cloud model and cloud link open needs an ACC model (open models are left out by GUID); icons are not generated yet.
<!-- SECTION:NOTES:END -->
