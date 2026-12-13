---
id: TASK-272
title: >-
  InterfaceGrowthTests: making an abstract member a default needs a minor, like
  an addition
status: To Do
assignee: []
created_date: '2026-12-10T05:23:07Z'
updated_date: '2026-12-10T05:29:13Z'
labels:
  - should-v1
milestone: m-18
dependencies: []
priority: low
type: chore
ordinal: 59510
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-185 (end-of-plan review). InterfaceGrowthTests' 'gone' message says a member given a default body is fine. Binary-compatible for old modules, yes, but forward: a module built on the newer SDK that omits the member fails with TypeLoadException on an older Core of the same minor. Neither the PublicAPI analyser nor RadKitCheckApiVersionPolicy sees it. Fix: the message and compatibility.md (Interface growth) say it needs a minor version, like an addition; optionally the policy target could detect it from the test's pinned list.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 InterfaceGrowthTests' message for a member that lost abstract says it needs a minor version, like an addition
- [ ] #2 compatibility.md › Interface growth says the same
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
