---
id: TASK-272
title: >-
  InterfaceGrowthTests: making an abstract member a default needs a minor, like
  an addition
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T05:23:07Z'
updated_date: '2026-12-13T04:00:08Z'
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
- [x] #1 InterfaceGrowthTests' message for a member that lost abstract says it needs a minor version, like an addition
- [x] #2 compatibility.md › Interface growth says the same
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (owner delegation); Trivial: the test's failure message and compatibility.md. The optional policy-target detection is not done (YAGNI: the test already names it and a minor bump is a release-time decision).
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
InterfaceGrowthTests' message for a pinned abstract member that lost abstract now says a default body needs a minor version, like an addition: a module built on the new SDK may omit the member and then fails with TypeLoadException on an older Core of the same minor. compatibility.md › Interface growth says the same and notes that neither the API baseline nor the version policy sees it. The optional detection in RadKitCheckApiVersionPolicy was not built: the test already flags the change at the moment it is made. Checks: InterfaceGrowthTests pass; format clean.
<!-- SECTION:FINAL_SUMMARY:END -->
