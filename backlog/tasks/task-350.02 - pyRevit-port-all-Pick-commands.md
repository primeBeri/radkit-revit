---
id: TASK-350.02
title: 'pyRevit port: all Pick commands'
status: To Do
assignee: []
created_date: '2026-12-15T12:08:01Z'
updated_date: '2026-12-17T19:48:43Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies:
  - TASK-351
  - TASK-129
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41720
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. Selection › Pick holds simple, useful selection tools, several of which behave differently when Shift-clicked; the owner chose them to exercise that through the SDK change this task depends on.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every command in pyRevit's Selection › Pick group exists in the module, with its Shift-click behaviour
- [ ] #2 Selection logic has headless tests; a smoke on every year covers a plain click and a Shift-click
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

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Blocked (Claude, 2026-12-17): the module builds against nuget.org's RadKit.Revit.SDK 0.9.1 (8 November), which predates TASK-351: CommandModifierKeys and IRevitCommandContext.ModifierKeys are not in it. Master's SDK has them but targets .NET 10, so consuming it needs TASK-129's template move (AC#5), which the owner sequenced after rc.1. Now depends on TASK-129. Owner decision pending (MANUAL-CHECKS 2026-12-17 item 2): A wait for rc.1, or B move early against a local pack (0.9.1-local.1, made; nothing published).

2026-12-17, owner decision (MANUAL-CHECKS item 2, answer B): move early, locally. TASK-129's template move (.NET 10, the Radberi rename, 2027) goes ahead now against a local SDK pack, 0.9.1-local.1 in %LOCALAPPDATA%\RadKit\local-feed (nothing published), so TASK-350.02 (Pick) and TASK-350.05 (Tab Colouring) can be ported; the version switches to the real rc.1 when it exists. The pyRevit repository is committed locally only, never pushed (owner works locally; Claude publishes).
<!-- SECTION:NOTES:END -->
