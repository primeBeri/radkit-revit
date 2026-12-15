---
id: TASK-354
title: >-
  In-Revit runs on 2025 sometimes report copies of one result in place of others
  (TRX and console)
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T17:53:44Z'
updated_date: '2026-12-15T19:41:17Z'
labels:
  - must-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41060
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-352 (2026-12-15). Two of four full in-Revit runs on Revit 2025 (25.5.10.17) listed 65 results with only 51 or 52 distinct test names. The repeated entries are exact copies: the same testId and the same duration (one result repeated 11 times, another 4 times). 13 or 14 real tests have no result at all, TASK-351's Dispatch_HandsTheKeysReadAtTheClick_ToTheCommandsContext among them. The counters still say 65 passed, so a failure can be hidden: TASK-351 and TASK-192 both recorded 2025 green while Reload_ANewPanel threw on every run. The console logger shows the same copies, so it is the adapter's reporting (ricaun.RevitTest 1.11.1), not the TRX writer. Not seen on 2026 or 2027, nor in about 40 earlier saved logs. dotnet test --filter matches nothing because ricaun discovers tests inside Revit, so a single test can't be rerun alone. Cheap guard: tools/run-integration-tests.ps1 compares the TRX's distinct test names with its total and fails loudly, naming the missing tests. Also check for a fix in a newer ricaun and report it upstream with a repro.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 tools/run-integration-tests.ps1 fails a run whose TRX lists fewer distinct tests than results, naming the tests with no result
- [x] #2 Checked against a newer ricaun.RevitTest; reported upstream with a repro if it still occurs
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. (Standard, Radberi-TDD) tools/ci/Test-InRevitTrx.ps1: fails when a TRX has more results than distinct tests (className.name via testId), naming the copies, and, given the test assembly, names expected [Test] methods (read from metadata, not source: a doc comment holds a [Test]) with no result. Fixtures trx-intact and trx-garbled; guard cases in Test-CiGuards.ps1 first (red). tools/run-integration-tests.ps1 calls it after each run and exits 1 with a banner. Rules: build.md (tools/*.ps1).
2. (Standard) Try ricaun.RevitTest.TestAdapter 1.12.0 (1.12.0 reworked the result pipe): bump the pin and per-year lockfiles, run 2025 four times and 2026/2027 once, the gate judging each. Keep it if clean and green; otherwise revert and report upstream (owner approves the public issue first).
3. Validation: CI 7/7; the gate on real runs of every year.
4. Inline self-review against build.md and integration-testing.md.
5. Learning capture: replace 'read the TRX counters' guidance if any rule or skill says it (sweep).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triaged at TASK-352's finish (2026-12-15): Bug Fixes, must-v1, because the RC record's in-Revit step on 2025 relies on these results, and a copy can hide a failure.

Task 2 (2026-12-15): ricaun.RevitTest.TestAdapter 1.12.0 tried (pin + three lockfiles, locked restore clean on 2025/26/27; no new dependencies, its console is embedded). It discovers NO tests on any year: 2026, 2027 and 2025 x2 each ended 'No test is available in …IntegrationTests.dll' 4 s after start (TRX total=0), and ricaun.RevitTest.Console.exe raised a 'A new guard page for the stack cannot be created' system error (a stack overflow) that the owner saw on screen. The new gate (Task 1) failed every one of those runs, naming all 65 tests with no result. Reverted to 1.11.1; the pin carries a one-line 'not 1.12.0' comment. So whether 1.12.0 still garbles on 2025 cannot be checked. Upstream report: needs the owner's approval (public issue).

Upstream (owner approved 'File it', 2026-12-15): the 1.12.0 crash is upstream issue ricaun-io/ricaun.RevitTest#90 (opened 2026-12-14 for es-ES; the maintainer traced a stack overflow in satellite-assembly loading under a non-English language). This machine is en-GB, so I commented there instead of opening a duplicate: en-GB triggers it too, on 2025/26/27, and 1.11.1 is unaffected. In the same comment I asked whether 1.12.0's CloneJson/IsTestFinish change covers the 1.11.1 duplicates on 2025, and offered a separate issue if not (https://github.com/ricaun-io/ricaun.RevitTest/issues/90#issuecomment-7747226204). Minor call: one comment, not a new issue, because the crash is already reported and the duplicates may already be fixed in 1.12.0. Follow-up: when a release fixes #90, retry the bump and rerun 2025 several times.

Alpha trial (owner pointed at it, 2026-12-15): ricaun.RevitTest.TestAdapter 1.12.1-alpha.1 (console forced to InvariantCulture) passed 6 of 6 real runs: 2026 x1, 2027 x1, 2025 x4, each 'In-Revit report OK: 65 results, 65 distinct tests, every one of 65 expected tests reported'. 1.11.1 garbled 4 of 6 runs on 2025 earlier the same day, so 1.12.x fixes the copied results too (P(4 clean | 67% garble) ~1%). Not pinned: a prerelease stays off master (minor call); TASK-355 (Mop-up, should-v1, ordinal 41070) moves to stable 1.12.1. Confirmed on upstream #90 (issuecomment-7747486007). Review fix in scope: a TRX with no result at all passed when no expected list was given (the #90 'green with 0 tests' shape); it now fails, quoting the TRX's RunInfo warning; a missing -TestAssembly is a sentence. Learning capture: RC-02 expected the counters, now expects the check's line first; history entry in .claude/history/rules/testing.md; no rule line (the runner enforces it).
<!-- SECTION:NOTES:END -->
