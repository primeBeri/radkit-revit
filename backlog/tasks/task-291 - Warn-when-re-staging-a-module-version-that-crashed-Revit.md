---
id: TASK-291
title: Warn when re-staging a module version that crashed Revit
status: To Do
assignee: []
created_date: '2026-12-10T17:06:10Z'
updated_date: '2026-12-17T00:26:37Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: low
ordinal: 41800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-178 (Pass 1 review). After a start-up rollback away from a version, nothing stops the user staging that same version again; its crash marker keeps it out only while the marker survives (a returned call of that version clears it). Idea: Update Modules notes a version that left a crash marker before offering it.
<!-- SECTION:DESCRIPTION:END -->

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
Triage (TASK-178 finish): Ideas, post-v1, low. Re-staging a crashed version needs a deliberate user action, and the next start keeps it out again only if its marker survived.

Owner decision (2026-12-17, working through the decision tasks together): build it for 1.0. First establish how long the crash marker lives after a start-up rollback; ACs to write at planning.
<!-- SECTION:NOTES:END -->
