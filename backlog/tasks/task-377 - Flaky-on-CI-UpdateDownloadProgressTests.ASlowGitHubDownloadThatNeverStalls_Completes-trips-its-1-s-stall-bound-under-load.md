---
id: TASK-377
title: >-
  Flaky on CI:
  UpdateDownloadProgressTests.ASlowGitHubDownloadThatNeverStalls_Completes trips
  its 1 s stall bound under load
status: To Do
assignee: []
created_date: '2026-12-16T20:19:24Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33597
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-376 (PR #92's CI, Build + headless tests (Revit 2027), run 49893580653). The test trickles 20 reads of 50 KB every 100 ms against a 1 s per-read stall bound (DownloadAllAsync's bound); on a loaded hosted runner one read waited past 1 s and the download failed with 'System.TimeoutException: the download stalled: no data for 1 s.' (Assert.Null(results[0].Error)). Unrelated to the change (loader only); R27 passed 2207/2207 locally. A timing margin of 10x per read is not enough under full-suite load on a 2-core runner. Fix idea: widen the bound (e.g. 5 s with the same 100 ms trickle, or a total that is still more than the bound) so the test still proves the bound is per read, not in total.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
