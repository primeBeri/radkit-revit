---
id: TASK-270
title: >-
  Release follow-up: after each tag, move PublicAPI.Unshipped to Shipped and
  raise RadKitApiBaselineVersion; optionally check the baseline against
  nuget.org in release.yml
status: To Do
assignee: []
created_date: '2026-12-10T04:35:59Z'
updated_date: '2026-12-17T00:26:38Z'
labels:
  - should-v1
milestone: m-18
dependencies: []
priority: low
type: chore
ordinal: 59500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-128 (review, out of scope). TASK-131's implementation notes name a post-tag step (Unshipped -> Shipped, bump RadKitApiBaselineVersion) that no release doc carries, and a suggested release.yml check of the baseline against the latest nuget.org version that was not built. Either add the step to the RC checklist after RC-70 step 0, or automate it as a PR opened by release.yml after the tag.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The post-tag step (PublicAPI.Unshipped to Shipped, RadKitApiBaselineVersion raised) is written into the RC checklist after RC-70 step 0, or automated as a PR that release.yml opens after the tag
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
Owner decision (2026-12-17, working through the decision tasks together): a written step in the RC checklist after RC-70 step 0, not automation in release.yml.
<!-- SECTION:NOTES:END -->
