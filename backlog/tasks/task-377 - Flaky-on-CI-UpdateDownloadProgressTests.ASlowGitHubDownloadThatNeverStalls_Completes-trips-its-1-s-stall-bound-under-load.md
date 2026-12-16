---
id: TASK-377
title: >-
  Flaky on CI:
  UpdateDownloadProgressTests.ASlowGitHubDownloadThatNeverStalls_Completes trips
  its 1 s stall bound under load
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T20:19:24Z'
updated_date: '2026-12-16T20:58:25Z'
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

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The test keeps proving the stall bound is per read (its transfer outlasts the bound) with enough slack per read for a loaded two-core runner
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Second occurrence: PR #93's 2025 job (run 49897741102), failing after 1.06 s, i.e. the first read's 100 ms delay continuation waited past 1 s: thread-pool latency under full-suite load, an absolute-slack problem rather than a ratio one. Fix (test only): bound 3 s, 40 reads of 25 KB at 100 ms (4 s total > bound). Verification: full headless suite three times in a row, R26 2222/2222 each; test-only, no year fork, CI's matrix covers R25/R27. Not red-first: a timing flake cannot be reproduced on demand; the two CI failures are the evidence. Learning capture: nothing to record (the slack reasoning is in the test's comment).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
`UpdateDownloadProgressTests.ASlowGitHubDownloadThatNeverStalls_Completes_StreamedWithItsLength` failed on CI twice in a row: on #92 (2027) and on #93 (2025), each time with "the download stalled: no data for 1 s". The second failure came after 1.06 s. A 100 ms `Task.Delay` continuation waited more than 1 s for a thread while the full suite ran on a two-core runner.

## Change
- The test's per-read bound is now 3 s, up from 1 s. The trickle is 40 reads of 25 KB every 100 ms, about 4 s in all.
- Each read has 2.9 s of slack, and the transfer still takes longer than the bound. A bound applied to the whole download would still fail it, so the test still proves the bound applies per read.
- Production code is unchanged.

## Tests
- A timing flake can't be shown red on demand. Its evidence is the two CI failures.
- Green: the full headless suite three times in a row (R26 2222/2222 each).
<!-- SECTION:FINAL_SUMMARY:END -->
