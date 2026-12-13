# Plan 001: A green `dotnet test` baseline plus a one-command verification script

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- src/RadKit.Revit.SDK.Tests CLAUDE.md`
> If any of those paths changed since this plan was written, compare the
> "Current state" excerpts against the live code before proceeding; on a
> mismatch, treat it as a STOP condition.

## Status

- **Priority**: P1
- **Effort**: S–M
- **Risk**: LOW
- **Depends on**: none
- **Category**: tests / dx
- **Planned at**: commit `1fac21d`, 2026-06-19
- **Revised**: 2026-06-19 after a first execution attempt. The original Step 3
  (copy `RevitAPIUI.dll` into the test bin to make `ModuleLoaderTests`'
  malformed-HUML test load) was found unworkable — `RevitAPIUI.dll` has native
  Revit dependencies and cannot be loaded outside a running Revit process, so
  copying it to the output directory does not help (Windows error 126, "the
  specified module could not be found"). The maintainer chose to **skip** that
  one test with an honest, documented reason rather than refactor production
  code. This plan now reflects that decision. Note: the WPF-UI fix (Step 2) was
  committed during the first attempt on branch `advisor/001-green-test-baseline`
  (`c42c3b3`); this plan is written to be executed cleanly from `master`, so it
  re-applies that change. If you prefer, merge that branch instead of redoing
  Step 2 — the diff is identical.

## Why this matters

There is no green verification gate for this repo. `dotnet test` reports
**6 failed / 17 passed / 1 skipped** out of the box, and `CLAUDE.md` tells every
contributor (and every AI agent) "No automated tests — all testing is manual",
which is false. With no trustworthy `dotnet test`, no later plan can be verified
mechanically — an executor cannot tell a real regression from a pre-existing red.
This plan makes `dotnet test` green on a developer machine that has Revit 2026
installed, gives the team a single command to run it, and corrects the docs. It
is the prerequisite for executing plans 002–007 with confidence.

The 6 out-of-the-box failures split into two causes:

- **5 × `WpfUiSplitScopeTests.*`** — `System.IO.FileNotFoundException: Could not
  load file or assembly 'Wpf.Ui'`. The test project references WPF-UI with
  `ExcludeAssets="runtime"`, so `Wpf.Ui.dll` is never deployed to the test bin.
  **This is a genuine environmental gap and is fixable** by deploying the
  assembly (Step 2). `Wpf.Ui.dll` is a pure-managed assembly with no native
  Revit dependency, so it loads fine standalone.

- **1 × `ModuleLoaderTests.LoadAll_MalformedModuleYaml_SetsModuleToErrorState`** —
  the test constructs `RadKit.Revit.Core.Loader.ModuleLoader`, which internally
  creates `ModuleRecord` instances. `ModuleRecord` exposes `RibbonPanel` and
  `PushButton` fields (`ModuleRecord.cs:63,70`, `using Autodesk.Revit.UI;` at
  line 3), so loading the `ModuleRecord` type forces the CLR to load
  `RevitAPIUI.dll`. **`RevitAPIUI.dll` cannot be loaded outside a running Revit
  process** — it depends on native components that only the Revit host provides.
  No csproj change fixes this. The pragmatic, honest resolution is to skip this
  one test with a reason that matches the already-skipped sibling test
  (`ModuleLoaderTests.cs:57`), and to note the limitation in `CLAUDE.md`. Truly
  exercising `ModuleLoader` in an automated test requires either an in-Revit test
  runner or refactoring the Revit-typed fields out of `ModuleRecord` — both are
  out of scope here and tracked as a follow-up (see Maintenance notes).

## Current state

- `src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` — the test project.
  The WPF-UI reference (line 13 on `master`) currently reads:
  ```xml
  <PackageReference Include="WPF-UI" ExcludeAssets="runtime" Private="false" />
  ```
  Note the existing comment in that csproj: *"In the test project, Private=true is
  fine — tests run in a single ALC."* — i.e. the ALC-sharing constraints that
  force `ExcludeAssets=runtime` in Core and modules **do not apply** to the test
  project. It is safe to copy `Wpf.Ui.dll` into the test output.

- `src/RadKit.Revit.SDK.Tests/WpfUiSplitScopeTests.cs` — 5 `[StaFact]` tests that
  load `pack://application:,,,/Wpf.Ui;component/...` resource dictionaries. They
  need `Wpf.Ui.dll` present at runtime. They are **not** Revit-dependent (header
  comment: *"These tests … run WITHOUT needing a live Revit process"*).

- `src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs:14-55` — the malformed-HUML
  test, currently a plain `[Fact]` (line 14). It transitively forces a load of
  `RevitAPIUI.dll`, which fails outside Revit. The sibling test at line 57 is
  already decorated `[Fact(Skip = "…")]` — match that pattern exactly.

- `CLAUDE.md:75-77` (the "## Testing" section) currently reads:
  > No automated tests — all testing is manual within Revit 2026. Load Revit and
  > verify the "RAD·kit" ribbon tab appears.

- `tools/` contains `build-core.ps1` and `build-sdk-tests.ps1` (build-only helper
  scripts) but **no test-runner script**.

- There is **no** `.github/workflows/` directory.

**Repo conventions to match:**
- `Directory.Build.props` sets `TreatWarningsAsErrors=true` — builds fail on any
  warning. Keep edits warning-clean.
- PowerShell helper scripts live in `tools/` (see `tools/build-sdk-tests.ps1`).
- `[Fact(Skip = "…")]` is the established way to mark an environment-constrained
  test here — see `ModuleLoaderTests.cs:57`.

## Commands you will need

| Purpose            | Command                                                                  | Expected on success            |
|--------------------|--------------------------------------------------------------------------|--------------------------------|
| Restore            | `dotnet restore RadKit.Revit.sln`                                        | exit 0                         |
| Build test project | `dotnet build src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`  | `Build succeeded`, 0 warnings  |
| Run tests          | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`   | `Passed! - Failed: 0`          |

> This repo's projects reference Revit 2026 assemblies by absolute HintPath, so
> all builds/tests require Revit 2026 installed at
> `C:\Program Files\Autodesk\Revit 2026\`. This plan assumes the executor runs on
> such a machine (the same environment used for manual Revit testing).

## Scope

**In scope** (the only files you should modify or create):
- `src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` (edit — WPF-UI reference)
- `src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs` (edit — add a `Skip` reason to ONE test attribute; change nothing else)
- `CLAUDE.md` (edit the "## Testing" section only)
- `tools/run-tests.ps1` (create)
- `plans/README.md` (status row update)

**Out of scope** (do NOT touch, even though they look related):
- Production csproj files (`RadKit.Revit.Core.csproj`, `RadKit.Revit.SDK.csproj`,
  module csprojs) — their `ExcludeAssets=runtime` / `Private=false` settings are
  load-bearing for ALC type identity. **Do NOT add Revit `<Reference>` entries
  to the test csproj either** — it does not work (see "Why this matters").
- `src/RadKit.Revit.Core/Loader/ModuleRecord.cs` and `ModuleLoader.cs` — the
  "real" fix (moving Revit-typed fields out of `ModuleRecord`) is a production
  refactor and is explicitly a follow-up, not this plan.
- The skipped test `LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState`
  (`ModuleLoaderTests.cs:57`) — leave it as-is.
- The **body/assertions** of any test — do not change what any test asserts. The
  only allowed edit in `ModuleLoaderTests.cs` is adding `Skip = "…"` to the
  `[Fact]` attribute of `LoadAll_MalformedModuleYaml_SetsModuleToErrorState`.

## Git workflow

- Branch: `advisor/001-green-test-baseline` (already exists with the Step 2 commit
  `c42c3b3`). You may continue on it, or create it fresh from `master` if it is
  absent. Do NOT commit to `master`.
- Commit per logical unit. Message style matches the repo's conventional commits,
  e.g. `chore(tests): deploy Wpf.Ui to test output`,
  `test: skip Revit-host-only ModuleLoader test in standalone runs`.
- Do NOT push or open a PR unless the operator instructed it.

## Steps

### Step 1: Confirm the failing baseline

Run the tests and confirm you reproduce the documented failures before changing
anything.

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ ends with `Failed! - Failed: 6, Passed: 17, Skipped: 1, Total: 24`. The 6 named
failures are the 5 `WpfUiSplitScopeTests` + the 1 `ModuleLoaderTests` malformed
test. If the counts differ materially, STOP and report (the codebase has drifted).

### Step 2: Deploy `Wpf.Ui.dll` to the test output

In `src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`, change the WPF-UI
reference so its runtime assembly is copied to the test bin. Replace:

```xml
<PackageReference Include="WPF-UI" ExcludeAssets="runtime" Private="false" />
```

with:

```xml
<!-- Test project runs in a single (non-collectible) ALC, so it is safe — and
     required — to copy Wpf.Ui.dll into the test output for the WpfUiSplitScopeTests. -->
<PackageReference Include="WPF-UI" />
```

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ the 5 `WpfUiSplitScopeTests` now pass; failures drop from 6 to **1** (only the
`ModuleLoaderTests` malformed test remains red).

### Step 3: Skip the Revit-host-only ModuleLoader test

`LoadAll_MalformedModuleYaml_SetsModuleToErrorState` cannot run outside a Revit
process — constructing `ModuleLoader` forces a load of `RevitAPIUI.dll`, which has
native dependencies absent in a standalone `dotnet test` run. Mark it skipped,
mirroring the existing sibling at `ModuleLoaderTests.cs:57`.

In `src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs`, change the attribute on
line 14 from:

```csharp
    [Fact]
    public void LoadAll_MalformedModuleYaml_SetsModuleToErrorState()
```

to:

```csharp
    [Fact(Skip = "Constructing ModuleLoader loads ModuleRecord, whose RibbonPanel/PushButton " +
                  "fields force RevitAPIUI.dll to load. RevitAPIUI.dll has native Revit dependencies " +
                  "and cannot load outside a running Revit process (Win error 126). Validated " +
                  "manually during Revit load; revisit if ModuleRecord's Revit-typed fields are " +
                  "moved to Core-only code (see plans/README.md follow-up).")]
    public void LoadAll_MalformedModuleYaml_SetsModuleToErrorState()
```

Do **not** change the method body or any assertion.

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ `Passed! - Failed: 0, Passed: 22, Skipped: 2, Total: 24`. The build must emit
**0 warnings** (TreatWarningsAsErrors is on).

### Step 4: Add a one-command test runner script

Create `tools/run-tests.ps1` modelled on the existing `tools/build-sdk-tests.ps1`
(which uses `Select-String` to surface the result line):

```powershell
# Runs the RAD·kit test suite and prints a concise pass/fail summary.
# Requires Revit 2026 installed (test project references Revit assemblies by HintPath).
$proj = Join-Path $PSScriptRoot '..\src\RadKit.Revit.SDK.Tests\RadKit.Revit.SDK.Tests.csproj'
$output = dotnet test $proj --nologo 2>&1
$result = $output | Select-String -Pattern 'Passed!|Failed!|error'
Write-Host "=== Test Result ==="
$result
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
```

**Verify**: `pwsh tools/run-tests.ps1` (or `powershell -File tools/run-tests.ps1`)
→ prints a line containing `Passed!` and exits 0.

### Step 5: Correct the Testing section in CLAUDE.md

Replace the "## Testing" section body (`CLAUDE.md:75-77`) with an accurate
description. Use this text:

```markdown
## Testing

Automated tests live in `src/RadKit.Revit.SDK.Tests/` (xUnit + Xunit.StaFact).
They cover HUML config/manifest parsing, the ALC whitelist, shadow copy, the
event tracker, and the WPF-UI split-scope mechanism.

Run them with `pwsh tools/run-tests.ps1`, or directly:
`dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`.

The test project references Revit 2026 assemblies by HintPath, so a local Revit
2026 install is required to run the suite. Two tests are skipped because they
need a live Revit process: paths that construct `ModuleLoader` force a load of
`RevitAPIUI.dll`, which has native Revit dependencies and cannot load standalone.
Those paths — plus the ribbon assembly, command dispatch, and hot-reload — are
verified manually in Revit 2026: load Revit and verify the "RAD·kit" ribbon tab
appears.
```

**Verify**: `grep -n "No automated tests" CLAUDE.md` → returns nothing.

### Step 6: Full green confirmation

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ `Passed! - Failed: 0, Passed: 22, Skipped: 2, Total: 24`, 0 build warnings.

## Test plan

- No new tests are written in this plan. The goal is to make the suite green: 5
  previously-failing `WpfUiSplitScopeTests` are restored to passing (Step 2), and
  the one Revit-host-only test is honestly skipped (Step 3).
- Verification: `dotnet test …` → `Failed: 0` with `Passed: 22, Skipped: 2`.

## Done criteria

Machine-checkable. ALL must hold:

- [ ] `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` exits 0 and reports `Failed: 0, Passed: 22, Skipped: 2`
- [ ] Build emits 0 warnings (TreatWarningsAsErrors is on, so a warning would already fail the build)
- [ ] `grep -n "No automated tests" CLAUDE.md` returns no matches
- [ ] `tools/run-tests.ps1` exists and exits 0
- [ ] The only change in `ModuleLoaderTests.cs` is the added `Skip` reason — `git diff` shows no body/assertion edits
- [ ] No files outside the in-scope list are modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report back (do not improvise) if:

- Step 1 does not reproduce 6 failures (different count or different tests) — the
  codebase has drifted since this plan was written.
- After Step 2, a `WpfUiSplitScopeTests` test fails with a **logic** assertion
  error (not an assembly-load error). This plan only fixes deployment; a logic
  failure is a separate problem.
- After Step 3, the count is anything other than `Failed: 0, Passed: 22,
  Skipped: 2` — investigate before proceeding.
- Revit 2026 is not installed at `C:\Program Files\Autodesk\Revit 2026\` — the
  build cannot resolve the HintPaths. Report that the environment lacks Revit.
- Making the suite green appears to require editing a production csproj or
  production source (both out of scope) — report instead.

## Maintenance notes

- **Continuous integration is intentionally NOT added here.** Stock
  GitHub-hosted runners cannot build this solution: every project hard-codes a
  HintPath to a local Revit 2026 install, and the Revit assemblies cannot be
  redistributed to a public runner. Real CI requires either a self-hosted Windows
  runner with Revit 2026, or migrating Revit references to a restorable package —
  a decision for the maintainer, tracked as a direction follow-up, not this plan.
- **Follow-up: restore automated `ModuleLoader` coverage.** The skipped
  `LoadAll_MalformedModuleYaml_SetsModuleToErrorState` test exercises LOAD-04
  (module error isolation), which is now only verified manually. To bring it back
  under `dotnet test`, move the `RibbonPanel`/`PushButton` tracking fields out of
  `ModuleRecord` (so the loader no longer drags in `RevitAPIUI.dll`), or adopt an
  in-Revit test runner. Worth a dedicated plan if module-loading logic keeps
  changing.
- The "real" cause that defeated the original copy-the-assembly approach:
  `RevitAPIUI.dll` (and `RevitAPI.dll`) are not standalone-loadable. Do not
  reintroduce Revit `<Reference Private="true">` entries to the test csproj
  expecting them to make Revit-API-touching tests runnable — they will not.
