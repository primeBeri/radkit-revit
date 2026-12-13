---
id: TASK-232
title: >-
  Read-only Core diagnostics dump (loader records, versions, ribbon ownership)
  for scripted smoke legs
status: To Do
assignee: []
created_date: '2026-12-09T02:11:07Z'
updated_date: '2026-12-09T02:31:11Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90510
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-217. The scripted smoke (tools/smoke) reads loader state from log lines and the ribbon through UI Automation; rvt-mcp cannot be called from a script. A leg that needs state the log does not show (a module's state, hidden items, panel ownership) would need a read-only dump, e.g. Core writing a JSON snapshot at start-up complete when an environment variable names a path. Not needed by TASK-162's legs.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T02:31:11Z

---

Triage (TASK-217): Ideas, post-v1. Not needed by any encoded leg (log lines + UIA suffice); revisit when a leg needs loader state the log does not show.

---
<!-- COMMENTS:END -->
