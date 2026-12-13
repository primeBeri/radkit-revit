---
id: DRAFT-002
title: Condense .claude/rules/updater.md under its 8 KB budget
status: Draft
assignee: []
created_date: '2026-12-07T22:49:09Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-158. updater.md is 9,150 bytes (8,866 on master before TASK-158 added the post-never-Invoke clause), over the ~8 KB rule-file budget in CLAUDE.md Recording Learnings. Condense or split by paths: (as TASK-209 does for loader.md), moving stories to .claude/history/rules/updater.md.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
