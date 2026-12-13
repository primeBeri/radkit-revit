---
id: TASK-318
title: >-
  RADKIT011: an opt-out for a third-party file that holds a path under the user
  profile
status: To Do
assignee: []
created_date: '2026-12-11T13:17:44Z'
updated_date: '2026-12-13T12:19:46Z'
labels:
  - should-v1
  - sdk
milestone: m-20
dependencies: []
priority: low
ordinal: 33640
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-280 (Production Readiness I-3). RADKIT011 fails a pack when any payload file holds the project folder, its obj folder or the user profile followed by a separator. A non-deterministic NuGet package built on a machine whose profile path equals this one's (both C:\Users\user, say) would fail the pack with no fix open to the author. The boundary match (TASK-280) removed the common prefix case (C:\Users\user against C:\Users\username). An opt-out (a RadKitSkipMachinePathCheck property, or a warning for files with NuGetPackageId metadata) is new public surface in compatibility.md: an owner decision.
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
Also (Pass 1 re-review): RADKIT011's roots include $(HOME). On a shared CI account (Linux GitHub runner, HOME=/home/runner) a non-deterministic package built on the same kind of runner carries /home/runner/work/..., a false positive of the same family.

Owner decision 2026-12-11: yes. RAD·kit cannot control third-party DLLs, so RADKIT011 gets either an opt-out for such a file or is downgraded to a warning; choose at planning (the warning is the smaller public surface). Promoted from post-v1 to should-v1: it changes the SDK's build surface, which freezes at 1.0.

Owner decision (MANUAL-CHECKS, 2026-12-13): B — a packed file that came from a NuGet package (carries NuGetPackageId) gets a RADKIT011 warning naming the package instead of the error; the author's own files keep the error. No new property; RADKIT011's documented behaviour changes (compatibility.md).
<!-- SECTION:NOTES:END -->
