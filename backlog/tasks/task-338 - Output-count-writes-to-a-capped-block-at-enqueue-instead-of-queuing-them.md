---
id: TASK-338
title: 'Output: count writes to a capped block at enqueue instead of queuing them'
status: To Do
assignee: []
created_date: '2026-12-13T02:13:01Z'
updated_date: '2026-12-13T02:13:24Z'
labels:
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90350
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-213 (Pass 1 review), split from TASK-294 item 2. Queued Output writes have no bound: once the open block is at EntryCap, later writes only bump TruncatedCount, so they could be counted at enqueue time instead of queued as closures. Needs a thread-safe read of the open block's cap state off the UI thread.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
