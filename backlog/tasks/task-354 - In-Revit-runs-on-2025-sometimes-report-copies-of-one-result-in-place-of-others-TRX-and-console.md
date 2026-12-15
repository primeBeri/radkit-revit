---
id: TASK-354
title: >-
  In-Revit runs on 2025 sometimes report copies of one result in place of others
  (TRX and console)
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T17:53:44Z'
updated_date: '2026-12-15T18:06:59Z'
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
- [ ] #1 tools/run-integration-tests.ps1 fails a run whose TRX lists fewer distinct tests than results, naming the tests with no result
- [ ] #2 Checked against a newer ricaun.RevitTest; reported upstream with a repro if it still occurs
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
<!-- SECTION:NOTES:END -->
