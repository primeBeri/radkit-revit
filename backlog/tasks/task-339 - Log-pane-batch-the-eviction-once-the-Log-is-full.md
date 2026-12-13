---
id: TASK-339
title: 'Log pane: batch the eviction once the Log is full'
status: To Do
assignee: []
created_date: '2026-12-13T02:13:01Z'
updated_date: '2026-12-13T02:13:25Z'
labels:
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90360
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-213 (Pass 1 review), split from TASK-294 item 3. Once the Log is full, every landed entry costs an Add and a RemoveAt(0), and each Remove makes LogPane run RefreshLogFilterChoices() over all 500 entries (LogPane.cs, CQ-55). Batch the eviction (one Reset) or reconcile the filter choices incrementally on Remove. Needs the manual Log-pane smoke (output-window.md › Verification).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
