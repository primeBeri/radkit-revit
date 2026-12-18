---
id: TASK-389
title: >-
  Proxy: a command whose module services fail to resolve says 'No active
  document'
status: To Do
assignee: []
created_date: '2026-12-18T00:25:12Z'
updated_date: '2026-12-18T00:42:49Z'
labels:
  - bug
  - commands
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 41960
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.01 (ProductionReadiness Pass 1). When CommandRegistry.TryGetModuleServices fails, the proxy leaves NullRevitCommandContext in place, so a command that reads Context reports 'No active document.' (or throws from Context.UiApplication) instead of saying its module's services are unavailable. Pre-existing; nothing runs either way, but the message misleads. Check the proxy path and give such a run an honest message or a logged warning.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A command whose module services fail to resolve gets a context or message that says so, not 'No active document.'
- [ ] #2 A headless test covers the proxy path
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
