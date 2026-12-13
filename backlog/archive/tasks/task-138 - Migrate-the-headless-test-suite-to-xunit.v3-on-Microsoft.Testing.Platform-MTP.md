---
id: TASK-138
title: >-
  Migrate the headless test suite to xunit.v3 on Microsoft.Testing.Platform
  (MTP)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:36:11Z'
updated_date: '2026-12-05T23:15:39Z'
labels: []
milestone: m-20
dependencies:
  - TASK-136
references:
  - src/RadKit.Revit.SDK.Tests
  - docs/conventions/testing.md
  - src/RadKit.Revit.SDK.IntegrationTests/integration.runsettings
  - >-
    https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test
  - https://xunit.net/docs/getting-started/v3/microsoft-testing-platform
priority: low
type: chore
ordinal: 132000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the 2026-12-05 toolchain dependency check: the `xunit` 2.9.3 package is marked deprecated on nuget.org (reason Legacy, alternative xunit.v3, now 4.0.4). The three test packages move together: xunit.v3, Xunit.StaFact 4.x (StaFact 1.x targets xunit v2) and xunit.runner.visualstudio 4.x. xunit v3 test projects build as executables, which matters for the RevitAPI load wall (the headless suite must never load RevitAPI.dll) and for the ALC collection tests de-flaked in PR #15 (non-parallel collection + GC-loop yield).

MTP (2026-12-05 review): xunit v3 supports Microsoft.Testing.Platform natively, and Microsoft states that VSTest-mode running of MTP projects "will be removed in MTP version 2 if run with .NET 10 SDK", so the headless suite should move to MTP in the same change. Native MTP `dotnet test` needs SDK 10, MTP 1.7+ and `"test": { "runner": "Microsoft.Testing.Platform" }` in global.json (hence the dependency on TASK-136). The main gain is the `Microsoft.Testing.Extensions.HangDump` extension: a hung GC/unload test produces a dump instead of a bare timeout. Constraint: the runner setting is repo-wide and a VSTest-only project errors under MTP mode. The in-Revit NUnit tier stays on VSTest (ricaun.RevitTest is a VSTest adapter, NUnit pinned 3.13.3, `/viewer` comes from `integration.runsettings`, which MTP does not read). RevitDevTool documents a cwd-scoped escape: a nested global.json selecting VSTest applies only when `dotnet test` runs from inside that folder; that nested file also governs SDK resolution, so it must repeat the TASK-136 SDK pin. Unverified for our layout: spike it first. MTP-mode CLI differs (`dotnet test --project X.csproj`, MTP args after `--`, VSTest `--logger` ignored). Keep `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk` while Test Explorer in any supported IDE still needs VSTest (xunit guidance).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RadKit.Revit.SDK.Tests runs on xunit.v3 with StaFact and the runner on matching majors
- [x] #2 All headless tests pass for both years with zero skips, and the ALC collection tests stay stable across repeated runs
- [x] #3 `tools/run-tests.ps1`, CI and docs/conventions/testing.md work with or describe the v3 runner
- [x] #4 The headless suite runs under native MTP `dotnet test` from the repo root (root global.json selects Microsoft.Testing.Platform)
- [x] #5 The in-Revit integration suite still runs via ricaun on VSTest, proven by a successful `tools/run-integration-tests.ps1` run after the change (nested global.json or another verified mechanism, recorded in .claude/rules/build.md)
- [x] #6 HangDump extension is enabled for the headless suite with a timeout that a hung ALC collection test would trip
- [x] #7 CLAUDE.md standard verification, `.github/workflows/ci.yml` and `tools/run-tests.ps1` use MTP-mode `dotnet test` syntax
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Packages: xunit 2.9.3 -> xunit.v3 4.0.4 (MTP v2), Xunit.StaFact 1.1.11 -> 4.0.24, xunit.runner.visualstudio 3.1.5 -> 4.0.2 (kept for VSTest Test Explorer), Test.Sdk kept; add Microsoft.Testing.Extensions.HangDump. Fix any v3 compile breaks (OutputType Exe is implicit).
2. Root global.json: test.runner = Microsoft.Testing.Platform. Nested src/RadKit.Revit.SDK.IntegrationTests/global.json repeating the SDK pin with test.runner VSTest; run-integration-tests.ps1 runs dotnet test from inside that folder.
3. HangDump: enable for the headless suite (--hangdump, timeout well above the slowest test and the ALC GC loop) via project-level default args so every entry point gets it.
4. MTP-mode syntax: CLAUDE.md standard verification, ci.yml, tools/run-tests.ps1 (dotnet test --project ...); docs/conventions/testing.md + .claude/rules/build.md (nested global.json mechanism).
5. Validation: standard verification both years; ALC collection tests repeated (10x loop); confirm root dotnet test on integration project is refused/VSTest only from nested folder (no Revit launch). AC#5 in-Revit run left to the user.
6. Review: Production Readiness agent Pass 1 (>3 tasks). Learning capture. PR stacked on #18.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Evidence: xunit.v3 4.0.4 / Xunit.StaFact 4.0.24 / xunit.runner.visualstudio 4.0.2 (AC1). 477/477 both years, zero skips; full suite repeated 10x per year, all exit 0 (AC2). run-tests.ps1 (runs from repo root regardless of cwd; verified from %USERPROFILE%), ci.yml, testing.md/integration-testing.md updated (AC3). Root global.json test.runner=Microsoft.Testing.Platform; native dotnet test --project from the root runs the suite (AC4). HangDump: probe test hung -> .dmp after the timeout, exit 7; reviewer measured the timeout as idle-time (slowest test ~2s, so 2m = ~60x headroom) (AC6). CLAUDE.md / ci.yml / run-tests.ps1 use MTP syntax (AC7). Nested src/RadKit.Revit.SDK.IntegrationTests/global.json selects VSTest (same SDK pin, enforced by GlobalJsonPinTests); from the root dotnet test refuses the VSTest project with 'All projects must use that test runner'; from inside the folder VSTest resolves SDK 10.0.404 and ricaun lists the in-Revit tests without launching Revit. Mechanism recorded in .claude/rules/build.md. Review: Production Readiness Pass 1 — no Critical; fixed run-tests cwd, CI TRX, pin drift test, doc wording, null exit guard; re-check passed. Pass 2 skipped (<200 non-lockfile lines).
BLOCKED ON USER (AC#5): run the in-Revit suite after this change: 1) close Revit; 2) from any directory run 'pwsh <repo>\tools\run-integration-tests.ps1' (Revit 2026 launches in viewer mode; click 'Always Load' if the publisher prompt appears); 3) expect 'Test Run Successful' and exit 0. Optionally also confirm Visual Studio/Rider Test Explorer still discovers both suites. Then check AC#5, drop the Blocker label and mark Done.

AC#5 verified by the user on 2026-12-05: 'pwsh tools\run-integration-tests.ps1' passed with no errors (in-Revit suite on ricaun/VSTest via the nested global.json).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Headless suite moved to xunit.v3 4.0.4 on Microsoft.Testing.Platform v2 (Xunit.StaFact 4, runner.visualstudio 4 kept for VSTest Test Explorer). Root global.json selects MTP; a nested global.json under SDK.IntegrationTests keeps ricaun on VSTest (same SDK pin, guarded by GlobalJsonPinTests) and run-integration-tests.ps1 runs from that folder. --hangdump --hangdump-timeout 2m everywhere the suite runs; CI uploads TRX + dumps on failure. Docs, CLAUDE.md, TDD skill and build.md updated. Verified: standard verification both years, 10x repeat runs per year, hang-dump probe, runner selection from both directories, and the in-Revit suite run by the user (passed).
<!-- SECTION:FINAL_SUMMARY:END -->
