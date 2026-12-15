---
id: TASK-355
title: Move ricaun.RevitTest.TestAdapter to 1.12.1 once it is stable
status: To Do
assignee: []
created_date: '2026-12-15T19:40:36Z'
updated_date: '2026-12-15T20:03:53Z'
labels:
  - should-v1
  - chore
milestone: m-20
dependencies:
  - TASK-354
priority: low
ordinal: 41070
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-354. ricaun.RevitTest.TestAdapter 1.12.0 discovers no tests under a non-en-US Windows language: its console dies of a stack overflow (upstream ricaun-io/ricaun.RevitTest#90; en-GB here). 1.12.1-alpha.1 (2026-12-15) runs the console under InvariantCulture. On 2026-12-15 it passed 6 of 6 runs on this machine (2026 x1, 2027 x1, 2025 x4), every test reported once. 1.11.1 garbled 4 of 6 runs on 2025 the same day, so 1.12.1 also fixes TASK-354's copied results. A prerelease is not pinned on master: wait for the stable 1.12.1. Until then, TASK-354's report check fails any garbled run.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Directory.Packages.props pins ricaun.RevitTest.TestAdapter 1.12.1 (or a later stable), the three per-year IntegrationTests lockfiles are regenerated, and locked restore is clean on 2025/2026/2027
- [ ] #2 tools/run-integration-tests.ps1 prints 'In-Revit report OK' on 2026 and 2027 once and on 2025 at least four runs in a row
- [ ] #3 The pin's 'Not 1.12.0' comment is removed or rewritten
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
Owner decision (2026-12-15): keep 1.11.1 and wait for the stable 1.12.1; no prerelease pin.
<!-- SECTION:NOTES:END -->
