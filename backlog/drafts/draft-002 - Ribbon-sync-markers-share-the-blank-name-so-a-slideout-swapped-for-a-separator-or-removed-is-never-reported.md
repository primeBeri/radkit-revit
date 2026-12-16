---
id: DRAFT-002
title: >-
  Ribbon sync: markers share the blank name, so a slideout swapped for a
  separator (or removed) is never reported
status: Draft
assignee: []
created_date: '2026-12-16T04:28:09Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-305. RibbonSyncPlanner keys a panel's top-level buttons by name, and Separator and Slideout markers both have the blank name, so a panel that had a separator and gains a slideout plans nothing (the slideout appears silently at the next start), and a slideout removed in session is never reported (its buttons stay in the live slideout until a restart, while Removed skips markers since they own no live item). Fix idea: key markers by type, and report a removed slideout RestartRequired ('the slideout goes after a restart').
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
