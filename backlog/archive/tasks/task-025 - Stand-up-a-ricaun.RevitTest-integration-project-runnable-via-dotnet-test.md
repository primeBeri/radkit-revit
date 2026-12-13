---
id: TASK-025
title: Stand up a ricaun.RevitTest integration project runnable via dotnet test
status: Done
assignee:
  - primeBeri
created_date: '2026-06-21T21:06:00Z'
updated_date: '2026-12-13T00:35:53Z'
labels: []
milestone: m-11
dependencies: []
modified_files:
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/RadKit.Revit.SDK.IntegrationTests.csproj
  - src/RadKit.Revit.SDK.IntegrationTests/RevitSmokeTests.cs
  - src/RadKit.Revit.SDK.IntegrationTests/integration.runsettings
  - Directory.Packages.props
  - RadKit.Revit.sln
  - tools/run-integration-tests.ps1
  - docs/conventions/integration-testing.md
  - CLAUDE.md
  - .claude/rules/testing.md
priority: high
ordinal: 27000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The Revit-bound framework paths are verified manually today. A pull-based integration tier that launches a local Revit lets developers and agents run them on demand. Revit Viewer 2026 (free) is sufficient — in practice it permits model edits and only blocks save/sync.

**Outcome:** Add an integration test project using ricaun.RevitTest that runs inside a local Revit 2026 via `dotnet test`, with one trivial in-Revit assertion passing end-to-end.

**Handoff context:** Keep this suite separate from the fast headless unit suite (different project / filter) so the millisecond TDD loop is never blocked by Revit startup. ricaun.RevitTest is `dotnet test`-driven; Speckle xUnitRevit is an optional local in-Revit runner, not part of this task.

**Estimate:** ~1 ideal-dev-day.

Ref: brainstorm — integration tier; `.Analysis/Review_20260621.md` §7.1.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An integration test project using ricaun.RevitTest builds and is separate from the headless unit suite
- [x] #2 dotnet test launches local Revit 2026 and runs a trivial in-Revit test that passes
- [x] #3 The harness works against Revit running in Viewer mode (no licence checkout)
- [x] #4 The integration suite is excluded from the fast headless unit run via a separate project or filter
- [x] #5 A short runbook note tells developers how to invoke the suite
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Approach

Add a separate NUnit-based integration test project driven by `ricaun.RevitTest.TestAdapter` (NUnit TestAdapter that launches local Revit and runs `[Test]`s inside it on `dotnet test`). Kept entirely separate from the headless xUnit unit suite so the fast TDD loop is never blocked by Revit startup.

### Steps
1. **Verify Revit 2026 support** in the current `ricaun.RevitTest.TestAdapter` (search hit listed 2019–2025; confirm the newer 1.11.x supports 2026). If unsupported, pause and raise — do not downgrade the Revit target.
2. **New project** `src/RadKit.Revit.SDK.IntegrationTests/` — `net8.0-windows`, `IsPackable=false`. PackageRefs: `Microsoft.NET.Test.Sdk`, `NUnit`, `ricaun.RevitTest.TestAdapter`. `<Reference Include="RevitAPI">` via `$(RevitDir)` HintPath, `Private=false` (drives adapter's Revit-version selection → 2026). Add matching `PackageVersion` entries to `Directory.Packages.props` (CPM is on).
3. Add the project to `RadKit.Revit.sln`.
4. **`RevitSmokeTests.cs`** — single read-only `[Test]` taking injected `UIApplication`, asserting non-null + `Application.VersionNumber == "2026"`. No transaction/save → Viewer-mode safe.
5. **`tools/run-integration-tests.ps1`** — `dotnet test` on the new project (parallel to `run-tests.ps1`).
6. **Runbook** `docs/conventions/integration-testing.md` (linked from CLAUDE.md): how to invoke, Viewer-mode caveat, separation from fast suite.
7. Capture gotchas in `.claude/rules/testing.md` (NUnit-vs-xUnit split, adapter picks version from RevitAPI ref, Viewer-mode read-only constraint).

### Verification
`dotnet build` new project; `dotnet test` against local Revit 2026 → smoke test green (AC #2/#3). Confirm `pwsh tools/run-tests.ps1` unaffected (AC #4).

### Decisions (user)
- Runbook: separate `docs/conventions/integration-testing.md` (linked from CLAUDE.md).
- Test scope: minimal smoke only (no ribbon assertion).

## Viewer-mode design (added after user direction: run Revit explicitly in viewer mode)

Verified from ricaun.RevitTest source: the adapter has **no `/viewer` CLI option and no Revit-arg passthrough**. Viewer mode requires TWO cooperating knobs:
1. `RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer` env var — the Console (`EnvironmentVariable.ProcessArguments`) appends it to Revit's launch command. Set in `tools/run-integration-tests.ps1`.
2. `NUnit.Open=true` assembly-metadata — forces a fresh Revit process; without it the Console *attaches* to an already-running Revit (`TryGetProcess`) and `/viewer` is ignored (would run licensed, not viewer, on a dev box). `NUnit.Close=true` kills the spawned instance.

`NUnit.Language=ENG` is a separate `/language` switch the adapter adds itself (default ENU). All three set as `<AssemblyMetadata>` items in the csproj. User chose: force a fresh viewer Revit each run (deterministic over reuse). Net effect per run ≈ `Revit.exe /viewer /language ENG`, run tests, close.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Scaffolding complete and compiling. New NUnit project `src/RadKit.Revit.SDK.IntegrationTests` builds standalone with 0 errors (restore resolved NUnit 3.14.0, ricaun.RevitTest.TestAdapter 1.11.1, Microsoft.NET.Test.Sdk via CPM). Added to sln under `src`. `RevitSmokeTests` asserts injected UIApplication non-null + Application.VersionNumber == "2026" (read-only → Viewer-mode safe). Runner `tools/run-integration-tests.ps1`, runbook `docs/conventions/integration-testing.md`, CLAUDE.md Testing link, and `.claude/rules/testing.md` two-tier section all added.

AC #1/#4/#5 + DoD #1 met. DoD #3 (huml.md) N/A — no HUML change. AC #2/#3 (dotnet test launches Revit, smoke test passes in Viewer mode) still need the actual in-Revit run — pending.

Env note: full-solution `dotnet build` shows 4 errors, all the pre-existing `RadKit.Revit.Core` post-build deploy copy to `%APPDATA%\...\Addins\2026` failing because Revit (PID 58200) is running and locks the deployed DLLs. Compilation of Core succeeds; this is unrelated to TASK-025. ricaun adapter '2026' support to be confirmed empirically on the first in-Revit run (package is 'Revit 2019+', 1.11.1 published 2026-04-13).

Viewer mode wired and verified baked-in: `NUnit.Open`/`NUnit.Close`/`NUnit.Language=ENG` AssemblyMetadata confirmed present in the built assembly bytes; `/viewer` set via env var in run-integration-tests.ps1. Runbook + .claude/rules/testing.md updated with the two-knobs-required gotcha. Project rebuilds with 0 errors. Still pending: the actual in-Revit `dotnet test` run (AC #2/#3) on the user's machine.

GREEN end-to-end. `dotnet test` launched Revit 2026.4 (24.98s real run) and both smoke tests passed (UIApplication injected; VersionNumber=='2026'). Revit journal (journal.0102.txt) confirms `Status: Autodesk Revit 2026.4 is in viewer mode.` + `[Jrn.ViewerMode] 1` + `Actual language code=ENG` — i.e. exactly `Revit.exe /viewer /language ENG`. Headless unit suite unaffected: 75 passed / 0 failed / 662 ms.

Three blockers found and fixed during verification: (1) NUnit must be EXACTLY 3.13.3 — adapter rejects 3.14.0 at load (FileLoadException). (2) Viewer `/viewer` arg did not survive shell-env→testhost→console propagation, so it ran standard mode; moved to integration.runsettings <EnvironmentVariables> (applied by VSTest to the test host). (3) The runsettings XML comment originally contained '--settings' — XML comments cannot contain '--', which voided the whole settings file and broke discovery ('No test is available'). All captured in .claude/rules/testing.md.

DoD #2: no deferred scope/tech-debt to log — broader loader/ribbon/dispatch integration coverage is already planned as TASK-026/027 in this milestone.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-025 — ricaun.RevitTest integration tier (M04)

Stood up a second, in-Revit test tier that runs inside a live Revit 2026 via `dotnet test`, kept fully separate from the fast headless xUnit suite.

### What changed
- **New project** `src/RadKit.Revit.SDK.IntegrationTests/` (NUnit + `ricaun.RevitTest.TestAdapter` 1.11.1), added to the solution. `RevitAPI`/`RevitAPIUI` referenced by HintPath (drives the adapter's Revit-2026 selection).
- **`RevitSmokeTests`** — two read-only `[Test]`s: live `UIApplication` is injected (via `[OneTimeSetUp]`) and non-null; `Application.VersionNumber == "2026"`. Viewer-mode safe (no transaction/save).
- **Viewer mode enforced** (per user direction — explicit viewer mode, no licence checkout): `integration.runsettings` sets `RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer` on the test host (auto-applied via `<RunSettingsFilePath>`); `NUnit.Open`/`NUnit.Close`/`NUnit.Language=ENG` assembly-metadata force a fresh, dedicated Revit, close it after, and launch with `/language ENG`. Net effect ≈ `Revit.exe /viewer /language ENG`.
- **`Directory.Packages.props`** — `NUnit 3.13.3` (adapter-pinned) + `ricaun.RevitTest.TestAdapter 1.11.1`.
- **Tooling/docs** — `tools/run-integration-tests.ps1`; runbook `docs/conventions/integration-testing.md`; `CLAUDE.md` Testing link; `.claude/rules/testing.md` two-tier section + the three hard-won gotchas (NUnit 3.13.3 pin, runsettings env-var propagation, no `--` in runsettings XML comments).

### Verification
- `dotnet test` → Revit 2026.4 launched (24.98 s), **2/2 passed**. Journal confirms **viewer mode** (`[Jrn.ViewerMode] 1`) + `language code=ENG`.
- Headless suite unaffected: **75 passed / 0 failed / 662 ms**.

### Risks / follow-ups
- Adapter pins NUnit to exactly 3.13.3 — don't bump without re-checking.
- Coverage is intentionally a smoke test only; loader/ribbon/dispatch integration tests are the next tasks (TASK-026/027) in this milestone.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
