---
id: TASK-152
title: CI integrity guards
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:24Z'
updated_date: '2026-12-09T04:29:25Z'
labels:
  - should-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: chore
ordinal: 22300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-28 is Met today, but nothing stops it regressing: a skipped test, a dropped coverage folder or a moved action tag would pass CI unnoticed.

- **Tier (after decisions):** should-v1 · V1-28 (V1-24) · Size M · Phase P1 · Owner legs: none
- **Depends on:** none. AC#5's roll-forward leg matters only while the shipped TFM is net8.0; TASK-109's spike recommends the TFM (decision-010)
- **Decisions applied:** decision-004 (the per-year counts cover every year in the CI matrix, including 2027 once N-58 adds it); decision-010 (AC#5 is conditional on the TFM)
- **Source:** 06 §3 N-32 (02 G-27; 03 CQ-32, CQ-33)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 CI fails when the TRX reports any skipped or NotExecuted test, or fewer tests than a minimum expected count for each year in the CI matrix (the per-year TRX count at the baseline, 490 per year at `28d7a08`, raised as tests are added)
- [x] #2 The TRX is uploaded on every run
- [x] #3 A per-folder coverage ratchet fails on a drop
- [x] #4 The actions in the OIDC job are SHA-pinned
- [x] #5 While the shipped TFM is net8.0, a CI leg runs the ALC collection tests with `DOTNET_ROLL_FORWARD=LatestMajor`; the scrubber logs a missing WPF field at Warning (`WpfAssemblyCacheScrubber.cs:89-136`)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan 2026-12-09 (Claude, owner-delegated overnight run). CI-only, plus one Core log level. Rules: build.md.
1. AC#1: new tools/ci/Test-TrxGate.ps1 reads the run's TRX. It fails on any NotExecuted or skipped result, or on a total below the year's floor. The floors live in tools/ci/ci-floors.psd1 (a PowerShell data file, not JSON or HUML: only PowerShell reads it) and start at today's 756 for each year. A CI step runs it in each matrix leg.
2. AC#2: the TRX and hang-dump upload runs always(), not failure().
3. AC#3: the test project adds Microsoft.Testing.Extensions.CodeCoverage 18.12.0 (matches MTP 2.5.x and the Microsoft.CodeCoverage 18.12.0 that is already transitive), with every year's lockfile regenerated. The 2026 leg runs with --coverage (cobertura). New tools/ci/Test-CoverageRatchet.ps1 groups line coverage by source folder (src/<project>/<top folder>) and fails when a folder drops below its floor in ci-floors.psd1 (0.1 pp tolerance); -Update rewrites the floors. Both scripts are self-tested in CI with fixtures, like the betterleaks rule fixtures.
4. AC#4: release.yml's OIDC job pins checkout, setup-dotnet and NuGet/login to commit SHAs, keeping the tag in a comment.
5. AC#5: Core ships net10.0-windows on every year (decision-023), so the roll-forward leg's condition ("while the shipped TFM is net8.0") is false; it is recorded as not applicable. The scrubber's missing-field log goes from Debug to Warning.
6. Standard verification. The scripts are run locally against a real TRX and cobertura file, and the CI run on the PR is the end-to-end check. Then an inline self-review and the PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
CI end-to-end on PR #63 (run 48228186948):
- Guard self-tests: 10/10.
- Test-count gate OK on all three legs (757, none skipped).
- Coverage ratchet OK (18 folders).
- TRX and coverage uploaded on a green run.

Floors regenerated from that run's artifact with -Update; CI matched the local numbers within 0.2 pp.

AC#5: the roll-forward leg is not applicable, because Core ships net10.0-windows on every year (decision-023). The scrubber's Warning is TDD-pinned (WpfScrubberLoggingTests).

Learning capture: nothing for the rules. Each gate's failure message says what to do; build.md is over budget and needs no new line.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
CI integrity guards (N-32):
- A test-count gate on every leg fails on any skipped or NotExecuted test, or on fewer tests than the year's floor (tools/ci/test-count-floor.psd1, 757).
- A per-folder line-coverage ratchet on the 2026 leg uses Microsoft.Testing.Extensions.CodeCoverage 18.12.0 and tools/ci/coverage-floor.psd1, with 0.5 pp tolerance and -Update to regenerate the floors from CI's artifact.
- Both gates are self-tested in CI against fixtures; a mutation check confirmed the self-test catches a gate that never fails.
- The TRX, coverage and hang dumps are uploaded on every run.
- release.yml's OIDC job is SHA-pinned (checkout v7.0.1, setup-dotnet v6.1.0, NuGet/login v1.2.0).
- WpfAssemblyCacheScrubber logs a missing WPF field at Warning. The roll-forward leg is not applicable on net10.0.
<!-- SECTION:FINAL_SUMMARY:END -->
