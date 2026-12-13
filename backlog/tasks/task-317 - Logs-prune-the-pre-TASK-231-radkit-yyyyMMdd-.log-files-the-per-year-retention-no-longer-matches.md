---
id: TASK-317
title: >-
  Logs: prune the pre-TASK-231 radkit-yyyyMMdd*.log files the per-year retention
  no longer matches
status: To Do
assignee: []
created_date: '2026-12-11T11:19:53Z'
updated_date: '2026-12-11T14:19:29Z'
labels:
  - logging
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 94420
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-231. Serilog's retainedFileCountLimit matches only the current template's prefix (radkit-{year}-), so the up to seven old-style radkit-yyyyMMdd*.log files in %APPDATA%\RadKit\Revit\Logs are never pruned. Harmless (at most seven files); a one-off start-up sweep of old-style names older than seven days would remove them.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Old-style radkit-yyyyMMdd*.log files older than seven days are removed at start-up; the current per-year files are untouched (headless test)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
