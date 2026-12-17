---
id: TASK-270
title: >-
  Release follow-up: after each tag, move PublicAPI.Unshipped to Shipped and
  raise RadKitApiBaselineVersion; optionally check the baseline against
  nuget.org in release.yml
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T04:35:59Z'
updated_date: '2026-12-17T00:37:38Z'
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
- [x] #1 The post-tag step (PublicAPI.Unshipped to Shipped, RadKitApiBaselineVersion raised) is written into the RC checklist after RC-70 step 0, or automated as a PR that release.yml opens after the tag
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
Trivial, docs only (owner decision 2026-12-17: a checklist step, not automation). Add RC-70 step 2: on 1.0.0 only, after the tag, the post-release pull request that compatibility.md › Public API describes (Unshipped into Shipped for SDK and SDK.Testing, RadKitApiBaselineVersion to the release, Version to the next patch -dev), with what to expect: the build and the API policy pass, Test-CiGuards passes. Name TASK-270 on RC-70's Tasks line. The optional nuget.org baseline check in release.yml is not built (the owner chose the checklist). Verify: docs strict build (CI); no code.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17, working through the decision tasks together): a written step in the RC checklist after RC-70 step 0, not automation in release.yml.

Done as RC-70 step 2 in docs/release/rc-checklist.md: Claude opens the post-release pull request at 1.0.0 and every later stable release, never at a release candidate. It moves Unshipped into Shipped for SDK and SDK.Testing, raises RadKitApiBaselineVersion and moves Version to the next patch -dev, as compatibility.md › Public API describes. The optional nuget.org baseline check in release.yml is not built (owner chose the checklist, 2026-12-17). No leg-index row: the AC is the written step; the step itself runs with each release. DoD: docs only, so nothing to build; verified by CI's strict docs build. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The release checklist now carries the step that follows each stable release's tag (RC-70 step 2). The step moves the SDK and SDK.Testing PublicAPI.Unshipped lines into Shipped, raises RadKitApiBaselineVersion and moves Version to the next patch with -dev. It names when (1.0.0 and later, never an rc), what CI should show, and why it must merge before the next API change. Owner's choice: a checklist step, not automation in release.yml.
<!-- SECTION:FINAL_SUMMARY:END -->
