# 03 — Code quality, SOLID, test coverage, TDD health and architectural fit

Date: 2026-12-06 · Audited commit: 28d7a08 (master) · Status: audit finding, proposals only

**Method.** Five review lenses read the code read-only, using codegraph first and then Read/Grep. The lenses were:
the runtime loop (Loader, Versioning, Updates, Bootstrap, App start-up and shutdown); ribbon and commands; UI,
output and logging; the SDK surface; and tests, TDD and CI. Together they produced 64 findings and 48 strengths.
An independent sceptic then challenged every item, reopened each cited path:line and returned Upheld, Downgraded
or Refuted, with corrected impact, tag and evidence where needed.

For this synthesis I reopened the citations behind every High finding: OutputState, UpdateModulesCommand, App,
RibbonBuilder, ModuleLoadContext, UpdateStaging, CoreStagedUpdate, Bootstrap, ModuleLoader, ConfigLoader/CoreConfig,
the in-Revit test classes, `ci.yml` and the Radberi-TDD skill. I also re-ran the commit sample with
`git log`/`git show --stat` and viewed TASK-045, TASK-105 and TASK-116 with the backlog CLI in read-only mode.

Nothing was built, tested or run in Revit by this deliverable. The headless numbers below are the orchestrator's.

**Dispositions.** 0 Refuted, 21 Downgraded, 43 Upheld. Every correction is applied in the body. Six duplicate
pairs across lenses were merged, keeping the best evidence, which gives 58 ranked rows. Claims that rest on
code-path analysis without a runtime reproduction are marked *unverified at runtime*.

**Path key used in the tables** (all relative to the repo root):

| Prefix | Means |
|---|---|
| `Core/` | `src/RadKit.Revit.Core/` |
| `SDK/` | `src/RadKit.Revit.SDK/` |
| `Testing/` | `src/RadKit.Revit.SDK.Testing/` |
| `Tests/` | `src/RadKit.Revit.SDK.Tests/` |
| `ITests/` | `src/RadKit.Revit.SDK.IntegrationTests/` |
| `Boot/` | `src/RadKit.Revit.Bootstrap/` |
| `rules/` | `.claude/rules/` |
| `conv/` | `docs/conventions/` |
| `00` | `docs/audit/2026-12/00-v1-definition.md` |
| `test-results.md` | orchestrator's headless results, reproduced verbatim with their line numbers in [Appendix - test-results.md](#appendix---test-resultsmd-verbatim) |

## Sources and baselines

| Source | Use |
|---|---|
| `00` (v1.0 definition, final input) | V1-xx criteria, tagging rules (`00:163-175`) and open decisions |
| `test-results.md`, reproduced in [Appendix - test-results.md](#appendix---test-resultsmd-verbatim) (original: `<session scratchpad>\audit\test-results.md`, a local session file; path redacted), and `<session scratchpad>\verify3.log` (not copied) | Headless build, test and coverage results (orchestrator run, 2026-12-06) |
| Five lens reports plus sceptic verdicts (orchestrator-supplied) | Findings and strengths, re-verified as described in Method |
| `<session scratchpad>\audit\pyrevit-v7.1-inventory.md` (local session file; not copied) | pyRevit v7.1.0 capability IDs P-A01, P-A02, P-F02, P-G01, P-G02, P-G06, P-G07; release <https://github.com/pyrevitlabs/pyRevit/releases/tag/v7.1.0.26319%2B1907> |
| Baselines (re-verified, not copied): `plans/route-to-v1/02-code-quality-and-architecture.md` (2026-07-02), `plans/route-to-v1/00-04`, `.Analysis/Review_20260621.md`, `.Analysis/Review_20260621_Security_Architecture.md`, `docs/planning/2026-06-13-pyrevit-feature-review.md` | Only the QC delta below was checked. No claim in this document rests on a baseline alone |

**Delta from the July code-quality baseline** (`plans/route-to-v1/02-code-quality-and-architecture.md:8-111`):

| Baseline item | State at 28d7a08 | Evidence |
|---|---|---|
| QC-01 lenient-enum integer branch throws | Fixed, with test | commit 44bbc37 |
| QC-02 multi-module rebuild drops prompts | Fixed, **no regression test** (see CQ-34) | commit 29ee1d9 (no test file) |
| QC-03 map builders leak proxy slots | Fixed, with test | commit 3302097 |
| QC-04 theme stream leak | Fixed (5 lines, no test) | commit 7bb790a |
| QC-05/06 manifest id path and containment | Fixed, with tests | commit b36c8b0; `Core/Loader/PathContainment.cs:24-34` |
| QC-07 unified leaf enumerator | Done (`RibbonLeafWalker`) | `Core/Ribbon/RibbonLeafWalker.cs`; `Tests/RibbonLeafWalkerTests` |
| QC-13 GitHub Actions CI | Done | `.github/workflows/ci.yml:21-116` |
| QC-19, QC-21/22 seam and characterisation tests | Done | commits 26c35cb, 06aad16 |

## Summary

- **The headless gates are solid, but product coverage is 30.4 %.** Both years build with 0 warnings and pass
  490/490 tests with 0 skipped, and the format check is clean. Line coverage is high in the Revit-free layers
  (Config 98.6 %, Versioning 94.4 %, Updates 74.1 %, Output 71.6 %). The orchestration shells are uncovered:
  App.cs is 0/290 lines, Commands 3.5 %, Ribbon 10.9 % and UI 6.3 % (`test-results.md:23-44`).
- **There are nine High findings, all Must-v1.** Four are reliability defects on release paths:
  - CQ-01: a blocking `Dispatcher.Invoke` in the log and output path can hang Revit during Update Modules
    (unverified at runtime).
  - CQ-02: start-up steps have no fault isolation, so one blank or over-limit ribbon tab aborts every later
    module and the rest of Core start-up.
  - CQ-03: the restart-path appliers delete the backup before the new version has loaded.
  - CQ-04: the module ALC hands every `System.*` and `Microsoft.*` name to the Default context, so
    module-private NuGet dependencies with those prefixes cannot load.
- **The largest testability debt is logic that could run headless but is held behind the load wall by placement
  or static coupling.** This covers update orchestration, which is duplicated and has already drifted (CQ-05); the
  loader lifecycle, which calls RibbonBuilder statics (CQ-06); and the Bootstrap hand-off (CQ-07). The Must
  update-loop criteria V1-08, V1-09, V1-11, V1-13 and V1-44 all land in this code, so extract the seams first and
  then do the feature work test-first.
- **The 1.x freeze is not enforced by tests yet.** There is no API baseline for removals or changes, no golden HUML
  corpus and no consumer test of the SDK MSBuild targets (CQ-09). Several frozen surfaces still need an owner
  decision before the baseline: the interface-growth rule (CQ-11), cross-module panel sharing (CQ-12), the
  `IOutputChannel` semantics (CQ-21) and the public, mutable manifest (CQ-22).
- **The in-Revit tier (12 tests, not run here) cannot meet V1-29 as written (CQ-08).** It never builds the loader
  with the running year. It writes real `%APPDATA%` state. Its documented "Revit 2025 ignores the document tests"
  path does not exist in code.
- **Red/green discipline is real where the code is pure, and absent where it is not.** 29 of 42 feat/fix commits
  since 2026-07-03 touch a test project, and library-level bug fixes carry reproducing tests. But shell
  orchestration lands untested (ac0090c, 31dd08d, 29ee1d9). The Radberi-TDD skill also tells agents the suite is
  on xUnit 2.9, which is wrong (CQ-35).
- **The architecture fits the goals.** Highlights are collectible ALCs with a measured unload fix, crash-safe
  journals, a Revit-free updater layer and a dependency-free bootstrap. The gap to pyRevit-like ease is ceremony,
  not structure: an entry class with four hooks, transaction attributes that are never read, and a nullable
  service locator for dialogs (CQ-23, CQ-24, CQ-46). The legacy year-literal clash from 00 is Must-v1 but Medium
  impact, because only configs generated before the first bundle are affected (CQ-10).

## Scorecard

| Dimension | Rating (1-5) | Evidence-based justification |
|---|---|---|
| Clean Code | 3 | Comments explain the why and cite tasks throughout, and error messages are actionable (`Core/Loader/ModuleCompatibilityGate.cs:40-62`). But several units are oversized: `RibbonBuilder.cs` has 1,422 lines and its `SyncModuleButtons` spans `:194-530`; `LogPane.cs` has 864 lines. Logic is duplicated: update orchestration is written twice (CQ-05), the load and stage validation twice (CQ-38) and the leaf button data four times (CQ-54). About 140 lines of AdWindows reflection are dead and some comments are stale (CQ-44) |
| SOLID | 3 | Real seams exist: `IModuleActivator`, `IDisabledModulesStore` and the running year are injected (`Core/Loader/ModuleLoader.cs:48-58`), and `IRadKitUiService` uses default interface methods (`SDK/Ui/IRadKitUiService.cs:81-90`). The violations are DIP (the loader calls ribbon statics, CQ-06), SRP (`App.OnStartup` mixes about 15 concerns in `Core/App.cs:110-241`; `UpdateModulesCommand` is a transaction script, CQ-05) and a service locator for the main author convenience (CQ-24) |
| Testability and coverage | 3 | The Revit-free layers are well covered (Config 98.6 %, Updates 74.1 %). The load wall is honoured deliberately. Product coverage is 30.4 %, and much of the uncovered code could run headless: App.cs 0/290, Commands 3.5 %, `ModuleLoader` 47.2 %, SDK.Testing 29.6 % (`test-results.md:23-54`). See the Coverage section |
| TDD health | 3 | 29/42 feat/fix commits touch a test project, and the TASK-122 and TASK-124 fixes came with reproducing tests (03d1436, a847a18). Shell orchestration landed without tests (ac0090c, 31dd08d, 29ee1d9). The Radberi-TDD skill gives a wrong stack instruction (`.claude/skills/Radberi-TDD/SKILL.md:39`) |
| Reliability | 2 | File and item-level safety is strong: the crash-safe journal (`Core/Updates/UpdateStaging.cs:590-722`), per-button build isolation, and config fallbacks. But four High gaps sit on the release paths (CQ-01 to CQ-04), and the unload-timeout, swap-failure and same-year-instance paths are mishandled (CQ-14, CQ-15, CQ-17) |
| Architecture fit | 4 | Core and modules use collectible ALCs, HUML manifests, a Revit-free updater and a minimal bootstrap (`Boot/Bootstrap.cs:8-20`), which matches the goals. The weak points are the ALC prefix delegation (CQ-04), the manifest schema living in the binary SDK (CQ-22) and author ceremony compared with pyRevit (CQ-23) |
| Build/CI | 4 | CI runs a per-year matrix with locked restore and hang dumps, packs and bundles, builds the samples and checks format (`.github/workflows/ci.yml:21-116`), with warnings as errors (`Directory.Build.props:14`), and drift tests pin the build gotchas. Missing: a skip guard or minimum test count, the TRX on green runs, coverage, SHA-pinned actions, a guarded release workflow (CQ-33) and a consumer test of the SDK targets (CQ-09) |

## Test results

Reproduced from `test-results.md:7-17` (the orchestrator's run on master @ 28d7a08, 2026-12-06). The commands are
CLAUDE.md's standard verification, run in PowerShell with `/p:AppData=<scratchpad>` so that nothing was deployed to
the live Revit Addins folder (`test-results.md:3-4`). The full log is `<session scratchpad>\verify3.log`.

| Step | Result |
|---|---|
| `dotnet restore RadKit.Revit.sln /p:RevitYear=2025 --locked-mode` | OK |
| `dotnet build RadKit.Revit.sln -c "Release R25" --no-restore --no-incremental` | Build succeeded, 0 warnings (warnings are errors) |
| `dotnet test --project src/RadKit.Revit.SDK.Tests/... -c "Release R25" --no-build` | 490 total, 490 passed, 0 failed, 0 skipped |
| `dotnet restore ... /p:RevitYear=2026 --locked-mode` | OK |
| `dotnet build ... -c "Release R26" --no-restore --no-incremental` | Build succeeded, 0 warnings |
| `dotnet test ... -c "Release R26" --no-build` | 490 total, 490 passed, 0 failed, 0 skipped |
| `dotnet format RadKit.Revit.sln --verify-no-changes --no-restore` | clean (exit 0) |

The elided project path is `src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`. The in-Revit NUnit tier was
**not run** (`test-results.md:17`). This matches V1-28's "Met" status in `00:102`. That status is fragile because
CI has no skip guard or minimum-count guard (CQ-33).

## Coverage

Coverage was measured on the headless suite against the R26 binaries, with dotnet-coverage 18.12 run through
`dnx` (external tool, no repo change; `test-results.md:19-27`).

| Assembly | Lines | Line % | Branch % |
|---|---|---|---|
| RadKit.Revit.Core | 2080 / 7267 | 28.6% | 32.5% |
| RadKit.Revit.SDK | 136 / 232 | 58.6% | 58.1% |
| RadKit.Revit.Bootstrap | 128 / 201 | 63.7% | 78.0% |
| RadKit.Revit.SDK.Testing | 34 / 115 | 29.6% | 12.5% |
| **Product total** | **2378 / 7815** | **30.4%** | — |

| Core folder | Lines | Line % |
|---|---|---|
| Config | 143/145 | 98.6% |
| Versioning | 85/90 | 94.4% |
| Services | 18/22 | 81.8% |
| Updates | 703/949 | 74.1% |
| Output | 232/324 | 71.6% |
| Loader | 522/960 | 54.4% |
| Icons | 69/268 | 25.7% |
| Logging | 12/97 | 12.4% |
| Ribbon | 127/1170 | 10.9% |
| UI | 149/2381 | 6.3% |
| Commands | 20/567 | 3.5% |
| App.cs | 0/290 | 0.0% |

Partial classes: `ModuleLoader` 47.2 %, `CommandRegistry` 51.2 %, `UpdateStaging` 80.2 %, `CoreStagedUpdate` 71.9 %,
`LogPane` 14.3 % and `SerilogLogger` 32.4 % (`test-results.md:53-54`). Coverage of the in-Revit tier is not measured.

**The load-wall split.** `RevitAPI.dll` and `RevitAPIUI.dll` cannot load in the headless test process. The SDK
references them as compile-only (`ExcludeAssets=runtime`, `SDK/RadKit.Revit.SDK.csproj:28-33`). Any type that names
an `Autodesk.Revit.*` type in a field, or that a headless-tested type forces to load, falls behind that wall
(`CLAUDE.md:166-169`; `rules/testing.md`). The split is deliberate and sound. Two corrections apply, though:

- **WPF is not part of the wall.** `CLAUDE.md:168` puts `System.Windows.*` behind it. But WPF types load and run
  headless under `[StaFact]`, and `Tests/LogPaneUiTests.cs:97` even instantiates `LogPane`'s own template.
- **Much of the uncovered code sits behind the wall only because of where it lives**, not because it needs Revit.

| Area (headless coverage) | Logic that is Revit-free in substance | Proposed seam | Finding |
|---|---|---|---|
| `UpdateModulesCommand`, `App.StartUpdateCheck` (0 %) | Eligible set, selection, Core-first sequencing, outcome tally, notice and confirm text | `UpdatePlanner` and `UpdateBatchRunner` in `Core/Updates/` | CQ-05 |
| `App.OnStartup` (0/290) | Config, cleanup, reconcile, load, commit or rollback decision, step isolation | `CoreStartup` returning a `StartupReport` | CQ-02, CQ-03 |
| `ModuleLoader` lifecycle (47.2 %) | Reload, Update (RolledBack/StagedForRestart), Disable/Enable, Error transitions | Internal `IModuleRibbonSync` injected like `IModuleActivator` | CQ-06 |
| Bootstrap entry (0 %) | Hand-off, journalled restore, outcome file | `CoreHandOff.Start(..., Func<string, object> activate, ...)` | CQ-07 |
| Ribbon sync (`RibbonBuilder` 0 %) | The diff decisions of `SyncModuleButtons` | `RibbonSyncPlanner` with an injected slot-name resolver | CQ-20 |
| Dev-loop handlers and watcher (0 %) | Coalescing queue, deferral, Active/Error policy, path routing | `PendingReloadQueue`, `ModuleChangeRouter` | CQ-34, CQ-39 |
| Logging and `OutputState` (12.4 % / 0 %) | Sink property mapping, level gating, ring, UI-thread marshalling | `IUiDispatcher`; tests with constructed `LogEvent`s | CQ-30, CQ-01 |
| UI panes (6.3 %) | Log filter semantics, Module Management row state | `LogFilterModel`, `ModuleRowModel` (the `SelectionListModel` pattern) | CQ-30, CQ-28 |
| SDK.Testing (29.6 %) | Fake behaviour against each interface clause | `FakesContractTests` | CQ-26 |

What legitimately stays behind the wall: `RibbonBuilder` execution, `AdWindowsBridge`, `RadKitCommandProxy`
dispatch, `RevitCommandContext`, `ThemeManager`'s Revit theme hook and WPF rendering. That is the in-Revit tier's
and the manual smoke's job.

## In-Revit tier

**Not run in this audit.** The last recorded run was on Revit 2026 on 2026-12-05 (TASK-138 AC#5, "passed with no
errors"). It recorded no build number and no counts (`00:103`). There are 12 `[Test]` methods: 2 in
`RevitSmokeTests`, 6 in `LoaderIntegrationTests` and 4 in `RibbonIntegrationTests`. The fixtures are
HappyFixtureModule, ThrowingFixtureModule, RibbonFixtureModule and `sample.rvt`.

| Class | Tests | Covers |
|---|---|---|
| `RevitSmokeTests` | `Harness_InjectsLiveUiApplication`, `Harness_LaunchesConfiguredRevitYear` | The harness itself and year selection (`ITests/RevitSmokeTests.cs:30-38`) |
| `LoaderIntegrationTests` | Load to Active, shadow copy and collectible ALC, Reload collects the old ALC, UpdateModule swaps in-session (Updated outcome only), a throwing module lands in Error without taking down peers, Disable then Enable | The real ALC lifecycle inside Revit (`ITests/LoaderIntegrationTests.cs:100-155`) |
| `RibbonIntegrationTests` | Build a panel and button and keep the proxy slot across reload, composite buttons survive reload, dispatch resolves the module command, availability presets by document state | Ribbon and dispatch on an **unchanged** manifest (`ITests/RibbonIntegrationTests.cs:34-213`) |

| Gap | Evidence | Finding |
|---|---|---|
| No test builds the loader with the running year, so the RevitAPI-major gate and the year-scoped paths never run inside Revit | `new ModuleLoader()` at `ITests/LoaderIntegrationTests.cs:42,61,85,123,161,184` and `ITests/RibbonIntegrationTests.cs:43,87,128` | CQ-08 |
| The documented R25 "Ignore" path for the document tests does not exist: the only guard is `File.Exists`, and one 2026-format `sample.rvt` is copied for every year | `ITests/RibbonIntegrationTests.cs:182-186`; IntegrationTests csproj `:72-74`; `rules/integration-testing.md:88` | CQ-08 |
| `Assert.Ignore` when the Core tab is missing conflicts with V1-29's "0 ignored" | `ITests/RibbonIntegrationTests.cs:39-40, 83-84` | CQ-08 |
| Tests write the real legacy `%APPDATA%` disabled store, although the seam exists | `ITests/LoaderIntegrationTests.cs:202-205, 235-244`; `Core/Loader/ModuleLoader.cs:48-56` | CQ-08 |
| No coverage of the RolledBack or StagedForRestart update outcomes, reload or enable from Error, the Bootstrap hand-off or `App.OnStartup` | `ITests/LoaderIntegrationTests.cs:118-155` | CQ-06, CQ-07 |
| No test of the UI service dialogs, theme and icon refresh, or the developer-mode watcher | TASK-048 | CQ-34 |
| Ribbon reload tests use unchanged manifests only, so add-panel and remove-panel are unexercised | `ITests/RibbonIntegrationTests.cs:34-122` | CQ-18, CQ-20 |
| Runs produce no TRX and do not record the Revit build | `tools/run-integration-tests.ps1:31` | CQ-08 |

## TDD health

**Sample.** 42 feat/fix commits from 2026-07-03 to 2026-12-05
(`git log --no-merges --grep '^feat\|^fix' --since=2026-07-02`). For each, `git show --name-only` was checked for a
path inside a `*Tests` project.

| Measure | Result | Commits |
|---|---|---|
| Touch a file in a test project | 29 of 42 (69 %) | e.g. 03d1436, a847a18, 0574125, 3e1de69, df76361, a378d50 |
| No test-project change: build, release, signing, packaging or docs (within the skill's "config" exception) | 8 | d9a45dd, 34369b4, 45ac315, b2a0b8f, 47093bc, ae93b09, 6593c38, d03ed53 |
| No test-project change: AdWindows reflection and relayout, verified by the manual log | 3 | 0a003f8, 2a25156, 4cc3c0b |
| No test-project change: other | 2 | 7bb790a (stream disposal, 5 lines); **29ee1d9** (dev-reload queue fix for TASK-065/QC-02, shell logic, no regression test) |
| Tests cover only the pure helper while the Revit shell grew | 4 | ac0090c (`UpdateModulesCommand.cs` +175, `ModuleLoader.cs` +111; tests only in `UpdateStagingTests.cs`), 31dd08d (`App.cs` +87; `UpdateCheckerTests.cs` only), 2ea0ef5 (`RibbonBuilder.cs` +52; `RibbonSyncReportTests.cs` only), e9c3c8a (unload pacing in `ModuleLoader.cs`; `CoreUpdateTests.cs` only) |
| Bug fixes with reproducing tests | 5 shown | 03d1436 (TASK-122, 3 test files), a847a18 (TASK-124, 3), 44bbc37 (QC-01), 3302097 (QC-03), 7fe226f |
| Test-only commits | 7, all characterisation, follow-up or runner work, none a red commit before a fix | 26c35cb, 06aad16, ad2f469, 524cc47, c85dcb1, 4e5815d, 59cefec |

**Reading.** The Radberi-TDD skill requires watching each new test fail *locally* before writing code
(`.claude/skills/Radberi-TDD/SKILL.md:14-15`). Commit history therefore cannot prove or disprove the red step, and
"no red-only commits" is not evidence of non-compliance. Where the code is pure, the discipline is visible:
library-level fixes carry reproducing tests. The recurring gap is mixed changes. The helper gets tests and the
Revit-shell orchestration gets none, and the shells are where defects later appeared: the V1-08 eligible-set drift
(CQ-05) and the TASK-065 regression risk (CQ-34). The skill's exception clause ("pure WPF layout") is being
stretched to cover orchestration that could have been extracted.

Two process defects stand out:

- **The skill gives a wrong stack instruction.** It says "xUnit 2.9, not v3: no `TestContext.Current`"
  (`SKILL.md:39`). The suite is on xunit.v3 4.0.4 (`Directory.Packages.props:35`), and the xUnit1051 analyser
  requires `TestContext.Current.CancellationToken` (CQ-35).
- **CI cannot detect a test that silently stops running** (CQ-33).

**Flakiness** is low and managed. The ALC collection tests run in a non-parallel collection
(`Tests/ModuleUnloadCollectionTests.cs:199-209`). The Debouncer tests use bounded real time
(`Tests/LogPaneUiTests.cs:20-34`). The concurrency race test can pass when it should fail, but cannot fail
spuriously (tests lens).

## Ranked findings

Sorted by impact (High, then Medium, then Low). Within each impact band, Must-v1 comes first. Tags follow
`00:163-175`.

| ID | Finding | Category | Impact | Evidence | Recommendation | v1 tag (V1-xx) | Related tasks |
|---|---|---|---|---|---|---|---|
| CQ-01 | Off-UI-thread log and output writes block on `Dispatcher.Invoke` with no timeout. Update Modules blocks the UI thread on the source check, so any log from a thread-pool continuation can deadlock Revit permanently (unverified at runtime) | Reliability | High | `Core/Output/OutputState.cs:130-137`; `Core/Logging/OutputWindowSink.cs:46-60` registered at `Core/Logging/AppLog.cs:41`; `Core/Commands/UpdateModulesCommand.cs:73-76`; pool-thread logs at `Core/Updates/UpdateCatalogue.cs:84,91` and `Core/Updates/GitHubReleasesSource.cs:104`; dispatcher live in Revit (`Core/Icons/ThemeManager.cs:124`); false safety claims at `rules/updater.md:99-100`, `Core/Output/CoreOutputChannel.cs:21-22`, TASK-116 | Make off-thread writes non-blocking (`BeginInvoke`, or a queue drained on the UI thread). Add a dispatcher seam and an STA regression test. Remove the sync-over-async as part of V1-13. Correct the safety claims | Must-v1 (V1-13, V1-16, V1-06) | TASK-116, TASK-123 |
| CQ-02 | Start-up steps are not isolated. `BuildAll` creates tabs and panels with no try, so a blank `tab:` or panel name, a 21st custom tab or a 101st panel stops every later panel and Core steps 7-8b. Creating `modules-directory` is unguarded too | Reliability | High | `Core/Ribbon/RibbonBuilder.cs:50-60, 798-818` (in-session path catches per panel at `:148-166`); `Core/App.cs:201, 203-235, 144`; `Core/App.cs:368-382` (Core tab); `SDK/Config/RibbonConfig.cs:14-15,17,37`; RevitAPIUI.xml 2026.0.4 (`CreateRibbonTab` maximum 20; `CreateRibbonPanel` throws on an empty name or the 100-panel maximum); `conv/core-config.md:54` | Reject blank tab and panel names in `ModuleManifest`. Add a per-panel try/catch in `BuildAll` that names the Revit limit. Isolate each `App.OnStartup` step. Extract a headless `CoreStartup` | Must-v1 (V1-06) | none (new) |
| CQ-03 | The restart-path appliers commit before verifying: the reconciler and the bootstrap delete the backup before the new version loads, although the in-session `InSessionApply` already defers the commit | Reliability | High | `Core/Updates/UpdateStaging.cs:465-467, 494-504` vs `:180-208`; journal sequence written twice (`:240-248` vs `:489-501`); `Boot/CoreStagedUpdate.cs:165-168`; `Boot/Bootstrap.cs:46-53` | Merge the two module appliers into one `ApplyTransaction` with Commit and Rollback. App commits each after load, or rolls back. The bootstrap keeps the `core.apply` backup until Core records a successful start | Must-v1 (V1-11, V1-10) | TASK-092, TASK-095 |
| CQ-04 | `ModuleLoadContext` delegates every `System.*` and `Microsoft.*` name to the Default ALC before consulting the module's resolver. Module-private NuGet dependencies with those prefixes never load from the module folder (runtime symptom unverified) | Architecture fit | High | `Core/Loader/ModuleLoadContext.cs:16-24, 40-51`; no `Resolving`/`AssemblyResolve` handler in `src`; `Tests/ModuleLoadContextTests.cs:44` pins the behaviour; TASK-126 excludes System/Microsoft; .NET loading order (<https://github.com/dotnet/docs/blob/main/docs/core/dependency-loading/loading-managed.md>) | Delegate these names only when the Default context can serve them (on the TPA list or already loaded). Keep the contract names unconditional. Add a fixture module with a private `Microsoft.*` dependency. Land with TASK-126 | Must-v1 (V1-18, V1-21) | TASK-126 |
| CQ-05 | Update orchestration lives in two untested Revit shells, and the two copies have drifted: the eligible set, release notes and Core source differ | Testability | High | `Core/Commands/UpdateModulesCommand.cs:63-126, 128-213`; `Core/App.cs:250-312, 315-337`; drift `Core/App.cs:257-260` vs `UpdateModulesCommand.cs:85-88`; `App.cs:323-325, 330-333` vs `UpdateModulesCommand.cs:107-111`; `test-results.md:43-46`; commits ac0090c, 31dd08d | Extract a Revit-free `UpdatePlanner` and `UpdateBatchRunner` used by both shells. Bound V1-13 by running the gather off the UI thread with a timeout: a token alone cannot bound `FileSystemSource`'s synchronous enumeration (`Core/Updates/FileSystemSource.cs:54,56`) | Must-v1 (V1-08, V1-09, V1-13) | TASK-116, TASK-094, TASK-7 |
| CQ-06 | `ModuleLoader` lifecycle methods call `RibbonBuilder`, `CommandRegistry` and `ModuleRibbonRegistry` statics. Reload, update rollback, disable/enable and Error recovery therefore cannot run headless, and the RolledBack branch has never run under any test | DIP | High | `Core/Loader/ModuleLoader.cs:162,179,211,250,319,386,402,455,460`; branches `:323-331, 348-359`; `rules/loader.md:34-37`; `Tests/ModuleUnloadCollectionTests.cs:88-89`; `ITests/LoaderIntegrationTests.cs:118-155` (Updated only); TASK-105 assumes headless tests | Inject an internal ribbon seam through the existing optional constructor parameters. Add headless tests for RolledBack, StagedForRestart, reload from Error, and Disable/Enable | Must-v1 (V1-08, V1-11) | TASK-105, TASK-122, TASK-124 |
| CQ-07 | The Bootstrap-to-Core hand-off sits inline in the Revit entry point. The entry-type string, the staging root and the journal states are pinned by no test | Testability | High | `Boot/Bootstrap.cs:37-53` (string at `:41`); staging root duplicated (`Core/Updates/UpdateStaging.cs:105-113` vs `Boot/CoreStagedUpdate.cs:46-55`, linked only by the comment at `:46`); `Tests/CoreUpdateTests.cs:99-187` (no downgrade or activation-failure case); `test-results.md:51` | Move the hand-off into a Revit-free `CoreHandOff` with an activation factory. Journal a restore for the next start, because a broken Core loaded with `LoadFrom` cannot be unloaded. Add `BootstrapContractTests` | Must-v1 (V1-44, V1-11, V1-10) | TASK-095 |
| CQ-08 | The in-Revit tier is not year-aware, writes real `%APPDATA%` state and tolerates Ignores, and its documented R25 Ignore path does not exist | Testability | High | See the In-Revit tier section; `ITests/LoaderIntegrationTests.cs:42, 202-205`; `ITests/RibbonIntegrationTests.cs:39-40, 182-186`; `rules/integration-testing.md:88`; `00:103` | Add a year-aware class with a temp disabled store. Commit a sample model per year. Turn Ignores into failing preconditions for the RC. Emit a TRX and the Revit build | Must-v1 (V1-29, V1-03) | TASK-110, TASK-048, TASK-113 |
| CQ-09 | Frozen 1.x surfaces have no pinning tests: there is no consumer test of the SDK targets and RADKIT000-003, no golden manifest or config corpus, and no API baseline covering removals and changes | API stability | High | `SDK/build/RadKit.Revit.SDK.targets:13-17, 28-52, 59`; no `RADKIT00` test in `Tests/`; manual procedure at `rules/build.md:112`; package packed but never consumed (`ci.yml:61-64`); `Directory.Packages.props:30` (Huml.Net rc) | Add a per-year CI consumer job against the packed SDK, with negative RADKIT fixtures. Add a golden-corpus parse test. Widen TASK-131 to a PublicAPI or package-validation baseline that includes SDK.Testing | Must-v1 (V1-27, V1-18) | TASK-131, TASK-126, TASK-084, TASK-035 |
| CQ-10 | A pre-TASK-081 year literal in `modules-directory` is never migrated or warned about. The scan, the developer watcher, the reconcile install target and the start-up-check snapshot then use the other year's folder | Correctness | Medium | `Core/Config/ConfigLoader.cs:49-50, 75-94`; `Core/Config/CoreConfig.cs:62, 98-102`; `Core/App.cs:153, 186-197, 257-260`; `Core/Updates/UpdateStaging.cs:477-481`; `Tests/CoreConfigTests.cs:145-206` (`{year}` only); dev machine `config.huml:4` and `radkit-20261206_001.log:4,6,41,77`; df76361 (2026-07-04 20:57) predates the first bundle commit 6593c38 (22:29) | Write the tests in `CoreConfigTests` first. Rewrite the exact legacy default to `{year}` (keeping a `.bak`) and warn on any other foreign-year segment; only `modules-directory` needs this. Sunset the TASK-111 fallback. Add a 0.9 migration note | Must-v1 (V1-03, V1-43) | TASK-081, TASK-110, TASK-111 |
| CQ-11 | There is no interface-growth rule. The promise freezes interfaces that authors implement (`IRadKitModule`, logger fakes) without saying that additions must be default interface methods, and `IRadKitCommandInitializer` is public infrastructure | API stability | Medium | `conv/versioning.md:23-25, 37-38, 55-59`; `SDK/IRadKitCommandInitializer.cs:8-18, 29`; `rules/commands.md:20-22`; `Tests/EventTrackerTests.cs:12`; `SDK/RadKitCommandBase.cs:85` and `Core/Commands/RadKitCommandProxy.cs:174-187` are the only users of `Initialize` | In the V1-27 compatibility document, state default-interface-method-only growth and list which interfaces authors may implement. Decide whether `IRadKitCommandInitializer` stays public | Must-v1 (V1-27) | TASK-131, TASK-086, TASK-087 |
| CQ-12 | Cross-module panel sharing is contradictory. One document says panels merge by name, the SDK says a panel belongs to one module, and nothing validates either. One module's disable or failed reload hides the other module's buttons | Architecture fit | Medium | `conv/module-naming.md:69` vs `SDK/Config/RibbonConfig.cs:27-28, 33-35`; `Core/Ribbon/RibbonBuilder.cs:810-818, 55-57, 122-126`; `Core/Loader/ModuleLoader.cs:211, 219-222, 386, 402`; `rules/ribbon-highlight.md:28-30` | Before the freeze, forbid sharing: warn and skip, naming both modules, and fix `module-naming.md`. Item-level sharing is Post-v1 | Must-v1 (V1-27) | TASK-058 |
| CQ-13 | There is no crash-on-load marker. A module that kills the process in `OnLoad` or `OnRevitStartup` reloads at every start, and a crash between the in-session swap and Commit is recovered as "keep the new version" | Reliability | Medium | `Core/Loader/ModuleLoader.cs:590-600, 120-133`; `Core/Updates/UpdateStaging.cs:176-178, 630-636`; no marker or sentinel in `src` | Write a per-module `{year}\Loading\{guid}` marker around the load hooks and skip that module at the next start. Land it with CQ-03's pending-verify step | Should-v1 (V1-06, V1-11) | TASK-092, TASK-094 |
| CQ-14 | Reload ignores an unload timeout. A leaked module loads beside its still-pinned predecessor, `FinishReload` deletes files from the live copy, and the user is told the reload succeeded | Correctness | Medium | `Core/Loader/ModuleLoader.cs:211-217, 160-169, 633-640` vs `:323-332`; `:236-246`; `rules/loader.md:54`; `Core/Commands/DevReloadHandler.cs:109-113`; pyRevit P-F02 clears handlers on reload (<https://github.com/pyrevitlabs/pyRevit/blob/v7.1.0.26319%2B1907/pyrevitlib/pyrevit/revit/events.py#L47-L235>) | Stop, or flag the module as leaked with an Output warning. Never delete a live copy. Add an SDK event-tracking helper later (V1-25) | Should-v1 (V1-24, V1-49) | TASK-122, TASK-105 |
| CQ-15 | An exception in the in-session swap after unload leaves the module Unloaded with hidden panels while the command says "the installed version is untouched". `MoveDirectory` treats every IOException as a cross-volume move | Reliability | Medium | `Core/Loader/ModuleLoader.cs:319-321, 334, 352`; `Core/Updates/UpdateStaging.cs:243-248, 201-207, 727-738`; `Core/Commands/UpdateModulesCommand.cs:194-197` | Wrap the apply, load and rollback and report the true outcome. Copy-and-delete only when the path roots differ. Add a locked-file staging test | Should-v1 (V1-11, V1-31) | TASK-094 |
| CQ-16 | Duplicate module identity is not detected: two folders with the same GUID both load and overwrite each other's registry entries | Correctness | Medium | `Core/Loader/ModuleLoader.cs:101-111, 139-140, 194-196, 294`; `Core/Ribbon/CommandRegistry.cs:96-97, 109-110`; `Core/Updates/UpdateStaging.cs:563-569`; `UpdateModulesCommand.cs:166-169` | Group records by GUID and by id after the scan, and put the extras in Error naming the duplicate. Reuse the rule for V1-17 | Should-v1 (V1-17, V1-06) | none (new) |
| CQ-17 | Two Revit instances of the same year: start-up sweeps can delete the other instance's live shadow copies and in-flight staging, and a locked Core install quarantines a valid update (inferred, not reproduced) | Reliability | Medium | `Core/Loader/ShadowCopyHelper.cs:60-68, 78-88`; `Core/Updates/UpdateStaging.cs:434-440, 131-133`; `Core/Updates/CoreUpdateStager.cs:32`; `Boot/CoreStagedUpdate.cs:171-179, 212-221`; no Mutex or `FileShare.None` in `src` | Add a `FileShare.None` pre-flight that defers the Core apply, per-process shadow roots, a named mutex around reconcile, stage and apply, and an age gate on the sweep | Should-v1 (V1-47, V1-10) | TASK-100 |
| CQ-18 | Hot reload has no panel-level diff. Adding a panel rebuilds every existing panel (Error-level log noise), a panel on a missing tab is reported Applied (which suppresses the restart advisory), and removed panels are re-shown | Correctness | Medium | `Core/Ribbon/RibbonBuilder.cs:252-254, 143-172, 154-161, 507-512, 864-869, 491-492`; RevitAPIUI.xml (repeat `AddItem`/`AddSlideOut` throw); `ITests/RibbonIntegrationTests.cs:34-122` | Show only the panels in the new manifest. Build only new panels, with per-panel outcomes. Report RestartRequired when the tab is missing | Should-v1 (V1-24, V1-31) | TASK-106, TASK-104 |
| CQ-19 | The ribbon diff baseline is the last-parsed manifest, not what was built. Enable after an edit leaves stale buttons, and ReloadAll after a gate Error diffs against a manifest that was never built | Correctness | Medium | `Core/Ribbon/RibbonBuilder.cs:71-115`; `Core/Loader/ModuleLoader.cs:452-456, 155-157, 208, 489` (manifest set before the gates at `:513-531`); `Core/Ribbon/ModuleRibbonState.cs:21,29`; `Core/Commands/RadKitCommandProxy.cs:53-58` | Record the last materialised ribbon in `ModuleRibbonState`. Make `SyncModuleButtons` the single path and retire `RebuildModule` | Should-v1 (V1-08, V1-49) | TASK-105 |
| CQ-20 | `SyncModuleButtons` is a 337-line, nine-step procedure whose decisions are Revit-free but interleaved with Revit mutation | Testability | Medium | `Core/Ribbon/RibbonBuilder.cs:194-530, 545-619`; `Core/Commands/ProxyTypePool.cs:41-46, 58, 93-96`; precedent `Core/Ribbon/RibbonSyncReport.cs:33-34`; `test-results.md:41` | Extract a `RibbonSyncPlanner` with an injected slot-name resolver. Write one test per `rules/ribbon.md` rule, then move the steps across one at a time | Should-v1 (V1-24, V1-29) | TASK-098, TASK-102, TASK-106 |
| CQ-21 | `IOutputChannel` semantics: writes outside a command are dropped silently but still pop an empty window, `Clear()` wipes every module's history, and the `ElementId` member makes the interface unrecordable headless | API stability | Medium | `Core/Output/OutputHistory.cs:107-128` (no-op at `:126`), `:158-168`; `Core/Output/CoreOutputChannel.cs:69-74, 30-34, 92-97`; `SDK/IOutputChannel.cs:25-26, 49`; `SDK/IRadKitServiceProvider.cs:26-34`; `Testing/FakeOutputChannel.cs:12-13`; pyRevit P-G01, P-G02 | Decide and document both semantics. This decision is an input to the V1-27 document and the author documents. Then fix the behaviour: open an ad hoc block for the module or log once, and do not pop an empty window. Add `WriteElementLink(long)`, with the `ElementId` overload kept as a default interface method | Should-v1 (V1-25, V1-40) | TASK-045, TASK-131, TASK-085 |
| CQ-22 | `ModuleManifest` and `Config/*` are public, mutable SDK surface, and `GetManifest()` returns Core's live instance | API stability | Medium | `SDK/ModuleManifest.cs:24, 30, 50, 119, 149-301`; `Core/Services/RadKitServiceProvider.cs:23, 40`; `Core/Loader/ModuleLoader.cs:593-594` then `:607-612`, so only mutation after registration desyncs; deliberate per the design spec (`docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md:121, 190`) | Decide before the baseline: return a snapshot or a deep copy, and mark the schema types `EditorBrowsable(Never)` or make them internal, leaving the schema itself to the golden corpus | Should-v1 (V1-27) | TASK-131 |
| CQ-23 | A first module needs a manifest `entry-type` and four abstract hooks with `object`-typed Revit parameters. The stated reason for `object` is stale, and the shutdown/unload order is undocumented | Architecture fit | Medium | `SDK/ModuleManifest.cs:163-164`; `SDK/IRadKitModule.cs:16, 36, 45, 51, 33, 42-43`; `src/modules/BetaModule/BetaModule.cs:24, 26`; `Core/App.cs:348-360`; pyRevit P-A01/P-A02 | Make three hooks default interface methods and `entry-type` optional. Keep the `object` signatures. Add a dual-host event helper and a lifecycle table in the XML docs | Should-v1 (V1-21, V1-25, V1-40) | TASK-035, TASK-085 |
| CQ-24 | Dialogs sit behind a nullable `Services` property and a generic locator, and the authoring guide contradicts itself on null checks | Clean Code | Medium | `SDK/RadKitCommandBase.cs:61` vs `:41, 48, 75`; `SDK/IRadKitServiceProvider.cs:40`; `Core/App.cs:219`; `conv/command-authoring.md:28` vs `:34`; pyRevit P-G06 | Make `Services` a null object. Add a `protected IRadKitUiService Ui` property (additive). Fix the guide | Should-v1 (V1-25, V1-21) | TASK-087 |
| CQ-25 | The manifest `version` is documented as cosmetic, yet the updater silently skips a non-SemVer value. BetaModule ships "1.0.0a", which the tests already call malformed | Correctness | Medium | `SDK/ModuleManifest.cs:46-48`; `conv/versioning.md:80-81`; `Core/Updates/UpdateChecker.cs:54-58`; `Core/Versioning/SemVersion.cs:81-89`; `src/modules/BetaModule/module.huml:6`; `Tests/SemVersionTests.cs:38` | Add soft-fail validation and a RADKIT build warning. Correct the docs. Fix the sample. *Superseded in part by 06:* the load-time soft-fail is N-43 and the sample fix N-45 (Should); the RADKIT build warning returns to DRAFT-1 as Post-v1 unless the owner widens V1-25 (06 §1, appendix A8) | Should-v1 (V1-08, V1-25, V1-40) | TASK-125, TASK-085 |
| CQ-26 | The published SDK.Testing fakes are barely tested and diverge from their interface contracts: no clamping, `MultiSelect` ignored, an empty data directory, and Committed returned with no document | Testability | Medium | `test-results.md:26, 51-52`; only `SampleGreetingLogicTests` uses the fakes; `Testing/FakeProgressScope.cs:31, 34` vs `SDK/Ui/IProgressScope.cs:29`; `Testing/FakeRadKitUiService.cs:50`; `Testing/FakeRadKitServiceProvider.cs:23` vs `SDK/IRadKitServiceProvider.cs:22`; `Testing/FakeRevitCommandContext.cs:81-86` | Add `FakesContractTests`, one test per interface clause, and fix the fakes (patch-level). Put SDK.Testing in the API baseline | Should-v1 (V1-21, V1-27) | TASK-045, TASK-035, TASK-131 |
| CQ-27 | The 5,000-entry block cap is not applied to live rendering: every append is rendered and queues its own scroll callback | Performance | Medium | `Core/Output/OutputHistory.cs:126-128`; `Core/Output/OutputCommandBlock.cs:73-79`; `Core/UI/OutputPane.cs:178-184` (compare the coalesced `Core/UI/LogPane.cs:617-628`); `Tests/OutputHistoryTests.cs:91-102` | Raise `EntryAppended` only for kept entries. Add a one-shot truncation event. Coalesce the scroll | Should-v1 (V1-06, loose) | none |
| CQ-28 | The Module Management refresh never shows why a module failed, and operation exceptions go only to the log | Correctness | Medium | `Core/UI/ModuleManagementDialog.cs:199-220, 403-433, 381-384, 307, 321`; `Core/Loader/ModuleLoader.cs:705-710` | Re-render the row from state. Add a WPF-free `ModuleRowModel` with headless tests. Then add Retry and Remove | Should-v1 (V1-49, V1-46) | TASK-105 |
| CQ-29 | Logs cannot tell Revit years or instances apart, and Open Log File guesses which file to open | Reliability | Medium | `Core/Logging/AppLog.cs:48, 53-55, 68-70, 16-22`; `Core/Config/CoreConfig.cs:65`; `Core/UI/LogPane.cs:715-717`; `Core/Logging/OutputWindowSink.cs:50`; dev machine `radkit-20261206_001.log:1-4` (a 2025 session shows the 2026 folder) | Enrich events with the Revit year, PID and Core version. Write a start-up banner. Capture the file actually opened. Put the year in the folder or file name | Should-v1 (V1-36, V1-03) | TASK-100, TASK-039, TASK-6 |
| CQ-30 | Logic that could run headless is trapped in WPF panes and static singletons, and `CLAUDE.md` overstates the wall for `System.Windows` | Testability | Medium | `Core/UI/LogPane.cs:640-658, 183-195, 789-837`; `Tests/LogPaneUiTests.cs:11-16, 97`; `Core/Output/OutputState.cs:27, 132`; `CLAUDE.md:166-169`; `rules/output-window.md:86`; Logging 12.4 % | Extract `LogFilterModel`. Add an `IUiDispatcher` seam to `OutputState`. Add sink and logger tests. Narrow the wall wording | Should-v1 (V1-36) | TASK-054 |
| CQ-31 | SelectFromList does not virtualise its rows, and each element row merges a new `Wpf.Ui.xaml` dictionary for its Locate button (cost unmeasured) | Performance | Medium | `Core/UI/SelectFromListWindow.cs:25, 96-101, 301-317, 190`; `Core/UI/DialogChrome.cs:33-36`; `Core/UI/RadKitUiService.cs:104, 110, 116, 122`; regex cost only in opt-in mode (`Core/UI/FuzzyFilter.cs:23-36`) | Measure with 2,000 sheets. Share one dictionary instance. Use a virtualising `ItemsControl`. Debounce the filter | Should-v1 (V1-25) | TASK-048 |
| CQ-32 | The ALC/WPF unload proofs run headless only on .NET 8, while Revit 2025.5 and 2026.5 host add-ins on .NET 10. The scrubber logs a missing WPF field only at Debug | Reliability | Medium | `Tests/RadKit.Revit.SDK.Tests.csproj:3` (no RollForward); `rules/build.md:25`; `Core/Loader/WpfAssemblyCacheScrubber.cs:89, 92, 114, 117, 136`; `Tests/ModuleUnloadCollectionTests.cs:34-66, 100-115` | Add a CI leg with `DOTNET_ROLL_FORWARD=LatestMajor` for the ALC collection. Raise the log to Warning. V1-24's manual run on the .5 builds remains the release gate | Should-v1 (V1-24, V1-29) | TASK-122, TASK-109 |
| CQ-33 | CI gates have no skip guard or minimum count, keep the TRX only on failure, measure no coverage, pin actions by mutable tag in the OIDC job, and leave the release workflow unguarded | Build/CI | Medium | `.github/workflows/ci.yml:46-48, 50-57` (`:47` says "TRX always"); `.github/workflows/release.yml:11-12, 19-20, 23, 26, 35, 31-45` | Add `--minimum-expected-tests` and a NotExecuted check. Upload the TRX on every run. Add a per-folder coverage ratchet. SHA-pin the actions. Deliver TASK-128 | Should-v1 (V1-28, V1-33) | TASK-128, TASK-090, TASK-113 |
| CQ-34 | The developer-loop handlers keep Revit-free queue logic behind `IExternalEventHandler`. The TASK-065 fix has no regression test, the Active-only filter must change for V1-49, and `IconRefreshHandler` lacks the Active re-check that `rules/icons.md` describes | Testability | Medium | `Core/Commands/DevReloadHandler.cs:15, 25-48, 58-86, 77`; `Core/Icons/IconRefreshHandler.cs:27-38, 61-72`; `rules/icons.md:42`; commit 29ee1d9; `test-results.md:46-49` | Extract a Revit-free `PendingReloadQueue` and prompt builder. Add headless tests for coalescing, deferral and the Error policy | Should-v1 (V1-24, V1-49) | TASK-105, TASK-065 |
| CQ-35 | Test-infrastructure guidance is stale, and Radberi-TDD tells agents the suite is on xUnit 2.9 with no `TestContext.Current` | Docs | Medium | `.claude/skills/Radberi-TDD/SKILL.md:39` vs `Directory.Packages.props:35` and `Tests/GitHubReleasesSourceTests.cs:156`; `conv/testing.md:15, 63-64, 78, 80-81` (signing half-stale, since V1-04 is Not met); `ITests/LoaderIntegrationTests.cs:202-204`; `rules/integration-testing.md:88`; `ci.yml:3-4` | Do one sweep, as CLAUDE.md's "Sweep" step describes, starting with `SKILL.md:39` | Should-v1 (V1-41, V1-22, V1-23) | TASK-110, TASK-113 |
| CQ-36 | The start-up check marks the 6-hour throttle even when every source failed, contrary to "records a successful check" | Correctness | Low | `Core/App.cs:281`; `Core/Updates/UpdateCatalogue.cs:82-86`; `Core/Updates/UpdateCheckThrottle.cs:48` | Mark the throttle only when at least one source answered. Test with failing fake sources | Should-v1 (V1-07, V1-31) | TASK-7 |
| CQ-37 | Year-scoped path rules are hand-written in several places, and the Core and bootstrap staging roots are kept in step only by a comment | Clean Code | Low | `Core/Updates/UpdateStaging.cs:105-113` vs `Boot/CoreStagedUpdate.cs:47-55`; `Core/Updates/UpdateCatalogue.cs:22-30`; `Core/Loader/DisabledModulesStore.cs:76-84`; `Core/Loader/ShadowCopyHelper.cs:16-26`; `Core/App.cs:118-119` vs `Boot/Bootstrap.cs:28-29`; `core\` is already single-sourced (`Core/Updates/CoreUpdateStager.cs:21, 82`) | Add one dependency-free `RadKitPaths(int? year)` in the Bootstrap assembly. The pinning test itself is part of CQ-07 | Should-v1 (V1-44, V1-03) | none |
| CQ-38 | The load and stage validation pipelines are separate, and the stage path lacks the RevitAPI-major check | Clean Code | Low | `Core/Loader/ModuleLoader.cs:486-553` (RevitAPI check at `:537-553`) vs `Core/Updates/UpdateStaging.cs:337-389`; entry type checked at load by the activator (`Core/Loader/IModuleActivator.cs:59-61`) | Extract one `ModuleInstallabilityCheck` used by both, which makes TASK-142 and TASK-125 AC#2 one-line additions | Should-v1 (V1-05) | TASK-142, TASK-125, TASK-124 |
| CQ-39 | The developer-mode watcher matches module folders by bare prefix, so rebuilding `X.DrawingSet` can prompt for `X.Draw` | Correctness | Low | `Core/Loader/DeveloperModeWatcher.cs:173-174, 256-257` vs `Core/Loader/PathContainment.cs:29`; `SDK/build/RadKit.Revit.SDK.targets:63`; `DeveloperModeWatcher.cs:25, 27` (ExternalEvent fields) | Match on the directory path plus a separator, preferring the longest match. Split out a Revit-free router | Should-v1 (V1-24) | TASK-065 |
| CQ-40 | The module lifecycle state machine is implicit, its documentation is wrong, and the loader carries dead state | Clean Code | Low | `Core/Loader/ModuleState.cs:5`; `Core/Loader/ModuleLoader.cs:29, 89, 480, 482, 602`; `Core/Loader/ModuleRecordState.cs:32-37, 52-56` | Add a `TransitionTo` helper with an allowed-transition table and delete the dead members, together with the V1-46/V1-49 work | Should-v1 (V1-49, V1-46) | TASK-105 |
| CQ-41 | Core services are registered after module `OnLoad`, so `GetService` returns null in `OnLoad` on a cold start but not after a hot reload | Correctness | Low | `Core/App.cs:178` vs `:219`; `Core/Loader/ModuleLoader.cs:592-594`; `Core/Services/CoreServices.cs:24-25`; `SDK/IRadKitModule.cs:13`; `SDK/IRadKitServiceProvider.cs:36-40` | Register the services before step 5. Document availability from `OnLoad`. Add a headless loader test | Should-v1 (V1-27) | TASK-086, TASK-087 |
| CQ-42 | Theme tracking accepts only `PushButton`, so a pulldown face icon probably never switches theme, and the tracking list is kept twice by hand (unverified at runtime; mixed evidence) | Correctness | Low | `Core/Icons/ThemeManager.cs:21, 39-42, 205-209`; `Core/Ribbon/RibbonBuilder.cs:994-1003, 1080-1105, 637-641`; `Core/Ribbon/ModuleRibbonState.cs:29`; `src/modules/AlphaModule/module.huml:68-71`; TASK-101 re-verify comment | Confirm with AlphaModule's MoreTools2 in Revit. Track `RibbonButton`. Keep one tracking store. Fold into TASK-101. *Superseded by 06:* 02 archives TASK-101, so this becomes N-54, a repro-first bug (06 CR-08) | Should-v1 (V1-31) | TASK-101, TASK-057, TASK-037 |
| CQ-43 | The proxy-slot ceilings (256 command, 64 link, 256 availability) are undocumented for authors, and the availability pool spends one slot per button although availability depends only on the preset | Clean Code | Low | `Core/Commands/ProxySlotPoolSpec.cs:24, 30, 36`; `Core/Commands/CommandAvailabilityProxy.cs:35-51`; `Core/Ribbon/RibbonBuilder.cs:1389-1417` (Warning at `:1412-1415`); TASK-036 (In Progress) | Close TASK-036's exhaustion smoke and document the ceiling (V1-40). Replace the pool with five preset classes Post-v1 | Should-v1 (V1-40) | TASK-036, TASK-056, TASK-097, TASK-132 |
| CQ-44 | About 140 lines of AdWindows reflection are dead, and several comments describe superseded designs | Clean Code | Low | `Core/Ribbon/AdWindowsBridge.cs:88-140, 276-316, 323-353, 14-16`; `rules/ribbon.md:30`; `Core/Ribbon/RibbonBuilder.cs:183-184` vs `:214-218`; `Core/Ribbon/RibbonLeafWalker.cs:12, 96`; `Core/Commands/ResourceLinkCommand.cs:15`; `Core/Commands/RadKitCommandProxy.cs:24-29` | Delete the dead methods and the rule line. Correct the comments. Verify the CommandRegistry cross-ALC premise once in Revit | Should-v1 (V1-41, V1-42) | TASK-038, TASK-107 |
| CQ-45 | The resource-link scheme allowlist is presented as a security filter but permits `file:` with `ShellExecute` | Security | Low | `Core/Commands/ResourceLinkCommand.cs:28-38, 69-71, 73-74, 93` | Say in the V1-37 trust note that links run with full user rights. Reword the comment | Should-v1 (V1-37) | TASK-042 |
| CQ-46 | `[Transaction]` and `[Regeneration]` on module commands are never read, because proxy slots are fixed at Manual, yet the SDK says the attributes are required | Correctness | Low | `SDK/RadKitCommandBase.cs:26-30`; `Core/Commands/RadKitProxySlots.cs:6`; `Core/Commands/RadKitCommandProxy.cs:31-32, 170-187`; `src/modules/AlphaModule/AlphaModule.cs:49-50` | Document that commands always run under Manual. Drop the attributes from the samples and the template | Should-v1 (V1-40, V1-41) | TASK-085, TASK-035 |
| CQ-47 | The public XML docs reference `.claude/` rules (7 times), TASK IDs (13 times) and Core internals, and contradict the enforced rules in three places | Docs | Low | `SDK/ModuleManifest.cs:22`; `SDK/Config/ButtonConfig.cs:29, 114, 34-36` vs `SDK/ModuleManifest.cs:171-192`; `SDK/Config/PulldownItem.cs:19, 25`; `SDK/Config/RibbonConfig.cs:27`; `conv/command-authoring.md:7-9, 99, 118` | Make one pass before the RC. Add a CI grep that fails on `.claude/` or `TASK-` inside `///` | Should-v1 (V1-40, V1-41) | TASK-085, TASK-108 |
| CQ-48 | `IRadKitLogger` has no `Warning(Exception, ...)` or `IsEnabled`, names its levels differently from `RadKitLogLevel`, and `EventTracker` concatenates exception text into a template | Clean Code | Low | `SDK/IRadKitLogger.cs:13, 19, 22, 28, 34`; `SDK/RadKitLogLevel.cs:11, 17`; `SDK/EventTracker.cs:64, 68` | Add the members (as default interface methods once published). Fix the `EventTracker` templates and test them | Should-v1 (V1-25, V1-27) | TASK-131 |
| CQ-49 | The samples teach anti-patterns: a year literal in a link, icons with no PNG (silent placeholder), links to a private repository, a static singleton for module state, and no test project | Architecture fit | Low | `src/modules/AlphaModule/module.huml:65, 36, 120, 142, 161`; `Core/Icons/IconResolver.cs:97-112`; no `{year}` expansion for URLs (`Core/Commands/ResourceLinkCommand.cs:71`); Core's own Open Modules Folder button (`Core/App.cs:467-470`); `src/modules/BetaModule/BetaModule.cs:10, 18, 33-55` | Drop or redirect the year link. Add a RADKIT warning for missing icons. Add an SDK module-state channel. Give one sample a test project. *Superseded in part by 06:* the sample fixes are N-45 (Should); the missing-icon RADKIT warning returns to DRAFT-1 as Post-v1 unless the owner widens V1-25 (06 §1, appendix A8) | Should-v1 (V1-21, V1-22) | TASK-087, TASK-035 |
| CQ-50 | `GetDataDirectory` is shared across years and processes by policy, but the SDK contract does not say so | Reliability | Low | `SDK/IRadKitServiceProvider.cs:19-24`; `conv/core-config.md:43-46`; `Core/Services/RadKitServiceProvider.cs:33-36`; TASK-086 | Document the sharing in the XML docs. Write settings atomically in TASK-086 | Should-v1 (V1-25, V1-47) | TASK-086 |
| CQ-51 | Some Core click handlers are unguarded (`Clipboard.SetText`, `Process.Start`), and history subscribers have no isolation. No concrete renderer fault path was found | Reliability | Low | `Core/UI/OutputPane.cs:80-86`; `Core/UI/ModuleManagementDialog.cs:340-349`; `Core/Output/OutputHistory.cs:116, 122, 128`; `Core/Commands/RadKitCommandProxy.cs:112-123` | Guard Copy and Open now. Subscriber isolation is Post-v1 | Should-v1 (V1-06) | none |
| CQ-52 | The four-token theme uses the border brush as secondary text (about 1.5:1 to 1.9:1 contrast), including for the module error message, and the Log filter `TextBox` bypasses the dark-mode template | Clean Code | Low | `Core/Themes/RadKitTheme_Dark.xaml:3-6`; `Core/Themes/RadKitTheme_Light.xaml:3-6`; `Core/UI/ModuleManagementDialog.cs:208-214`; `Core/UI/LogPane.cs:206-209` vs `rules/wpf-templates.md:48` | Add a muted-foreground token with at least 4.5:1 contrast. Use `DialogChrome.TextBox()`. Add a contrast test | Should-v1 (V1-36, loose) | none |
| CQ-53 | Commit history cannot show the red step, and shell orchestration landed without tests | TDD health | Low | Commits ac0090c, 31dd08d, 29ee1d9, e9c3c8a; `.claude/skills/Radberi-TDD/SKILL.md:14-18` | Add a "seam first" rule to Radberi-TDD. Optionally add a "Red:" line to the PR template | Post-v1 | none |
| CQ-54 | Leaf button-data construction is copied four times, and `ButtonType` is switched in seven places | OCP | Low | `Core/Ribbon/RibbonBuilder.cs:942-992, 1247-1317`; switches at `:687, 880, 940, 1069, 1245` and `Core/Ribbon/RibbonLeafWalker.cs:111, 168`; `rules/ribbon.md:47-48` | Build the data from `RibbonLeaf` after CQ-20. Fix TASK-097 separately, because `rules/ribbon.md` forbids fixing it inside a refactor | Post-v1 | TASK-097, TASK-088 |
| CQ-55 | `LogPane` mixes DataGrid theming, log-file policy and filter state, duplicates brush helpers, and reconciles wastefully on every entry | SRP | Low | `Core/UI/LogPane.cs:443-589, 686-746, 63-68, 595-600, 634-638`; `Core/UI/OutputPane.cs:556-561` | Move the templates to `DialogChrome` and the file locator to `AppLog`, together with CQ-30 | Post-v1 | TASK-054, TASK-100 |
| CQ-56 | Dialog ownership relies on `Process.MainWindowHandle` in four places | Clean Code | Low | `Core/UI/RadKitUiService.cs:191-192`; `Core/UI/OutputWindow.cs:60, 93`; `Core/Commands/ModuleManagementCommand.cs:32` | Add one `DialogOwner` helper based on `UIControlledApplication.MainWindowHandle` | Post-v1 | none |
| CQ-57 | `ProgressScope` pumps the dispatcher on every step and ignores the window being closed | Correctness | Low | `Core/UI/ProgressScope.cs:27, 40-45, 56-57`; `Core/UI/ProgressWindow.cs:21-69` | Throttle pumping by elapsed time. Treat Closing as a cancel request | Post-v1 | none |
| CQ-58 | The build wrappers exit 0 on failure, one-off spikes are committed, `pack-sdk` can publish stale packages, and there is no single verify script | Build/CI | Low | `tools/build-core.ps1:1-10`; `tools/build-sdk-tests.ps1:1-10`; `tools/inspect-revit-api.ps1:1`; `tools/inspect-themechanged.ps1:1`; `tools/pack-sdk.ps1:41-49` | Propagate `$LASTEXITCODE`. Move the spikes out. Add `tools/verify.ps1` | Post-v1 | none |

### Detail: High findings

**CQ-01 — the log and output path can deadlock Revit.** `OutputState.InvokeOnUiThread` calls the blocking
`dispatcher.Invoke` whenever it is called off the UI thread (`Core/Output/OutputState.cs:130-137`). Every Serilog
event reaches it through `OutputWindowSink` (`Core/Logging/AppLog.cs:41`). Update Modules blocks the UI thread in
`GetAwaiter().GetResult()` (`Core/Commands/UpdateModulesCommand.cs:73-76`). Its comment says this is "safe" because
of `ConfigureAwait(false)`, but that only moves continuations onto the thread pool. Several continuations then log:

- a GitHub source failure (404 on today's private repository, 403 when rate-limited, or offline;
  `Core/Updates/UpdateCatalogue.cs:84`);
- the catalogue-filter warnings (`:91`);
- the 304 Debug line in developer mode (`Core/Updates/GitHubReleasesSource.cs:104`), which hangs on the happy path
  with no failure needed.

At that point the worker waits for the UI thread while the UI thread waits for the worker, with no timeout. The
same trap catches a module command that logs from `Parallel.ForEach` workers. The owner's runs used synchronous path
sources only, which explains why the hang has not been seen. This is code-path analysis, not a reproduction, so
confidence is medium. The fix is cheap: non-blocking marshalling, a dispatcher seam with an STA test, and corrected
claims in `rules/updater.md:99-100`, `Core/Output/CoreOutputChannel.cs:21-22` and TASK-116.

**CQ-02 — start-up has no fault isolation outside reconcile.** `RibbonBuilder.BuildAll` calls `EnsureTabExists` and
`GetOrCreatePanel` with no try (`Core/Ribbon/RibbonBuilder.cs:50-60`). `App.OnStartup` calls `BuildAll` unguarded
(`Core/App.cs:201`). According to the shipped `RevitAPIUI.xml` (2026.0.4), these inputs throw:

- an empty tab or panel name;
- a 21st custom tab in the session, counting every add-in's tabs;
- a 101st panel in a tab.

Each skips every later panel and steps 7-8b: theme, UI services, element selection, `OnRevitStartup` dispatch and
the developer watcher. The SDK even tells authors that an empty tab "just produces an unlabelled tab"
(`SDK/Config/RibbonConfig.cs:14-15`). Core's own tab has the same exposure (`Core/App.cs:368-382`), and so does
`Directory.CreateDirectory` for an unusable `modules-directory` (`Core/App.cs:144`). That breaks the contract in
`conv/core-config.md:54`. Whether the Nice3point wrapper passes the exception up to `Boot/Bootstrap.cs:46-53` is
unverified; steps 7-8b are skipped either way.

**CQ-03 — the restart path has no rollback.** The module reconciler deletes the backup and the journal straight
after the swap (`Core/Updates/UpdateStaging.cs:494-504`; "there is no rollback at startup", `:465-467`). The
bootstrap deletes `core.apply`, which holds the Core backup, at `copy-done`, before Core has loaded
(`Boot/CoreStagedUpdate.cs:165-168`). The in-session path already has the right primitive in `InSessionApply`'s
Commit/Rollback (`:180-208`), but it is wired to only one of two copies of the journal, backup and swap sequence
(`:240-248` vs `:489-501`). The gap is already recorded in 00 (V1-11, A1/B1). What is new here is the structural
fix: one transaction type, committed by App after load and verify.

**CQ-04 — module-private `System.*` and `Microsoft.*` dependencies cannot load.** The whitelist includes the bare
prefixes `"System."` and `"Microsoft."` (`Core/Loader/ModuleLoadContext.cs:16-24`). `Load` returns null for them
before the module's `AssemblyDependencyResolver` is consulted (`:40-51`), and no `Resolving` handler exists. This
catches ordinary packages such as `Microsoft.Extensions.*`, `Microsoft.Data.Sqlite`, a newer `System.Text.Json` and
`System.Reactive`. Each will either fail to load or bind to whatever another add-in loaded into the Default
context, which is the collision ALC isolation exists to prevent. The planned deployment fix (TASK-126) explicitly
excludes these names, so packaging and loading would agree on a limitation that V1-18 ("the dependency resolves")
does not allow. The runtime symptom is not reproduced. The code provably never loads these names from the module
folder.

**CQ-05 — update orchestration is untested and written twice.** The decision logic behind V1-08, V1-09, V1-12 and
V1-13 lives inline in an `ExternalCommand` (`Core/Commands/UpdateModulesCommand.cs:63-213`) and again in
`App.StartUpdateCheck` (`Core/App.cs:250-337`). Both have 0 % headless coverage. The copies already disagree:

- the start-up notice counts every module with a manifest, but the command updates Active modules only
  (`App.cs:257-260` vs `UpdateModulesCommand.cs:85-88`), which is exactly the V1-08 defect;
- release notes and the Core source appear only in the notice (V1-12).

One correction applies to the bound: `GatherAsync` already takes a token (`Core/Updates/UpdateCatalogue.cs:64-68`),
but `FileSystemSource` enumerates a share synchronously (`Core/Updates/FileSystemSource.cs:54`). Only off-thread
execution with a timeout can bound an offline UNC share.

**CQ-06 — the loader lifecycle is held behind the load wall by statics.** `ReloadModule`, `UpdateModule`,
`DisableModule`, `EnableModule` and `ReloadAll` call `RibbonBuilder` directly (`Core/Loader/ModuleLoader.cs:162`
to `:460`). `HideModulePanels` walks a `List<RibbonPanel>`, so none of these paths can run headless, and
`rules/loader.md:34-37` marks them "in-Revit only". As a result, the RolledBack and StagedForRestart outcomes
(`:323-331, 348-359`) have no test in either tier. TASK-105's plan says its loader legs are "headless-testable with
the fake activator", which is not true until this seam exists.

**CQ-07 — the Bootstrap-to-Core contract is unpinned.** The hand-off loads Core with `LoadFrom`, looks up
`"RadKit.Revit.Core.App"` by string and activates it (`Boot/Bootstrap.cs:37-53`), inside an `IExternalApplication`
that cannot run headless. No test asserts the entry type name or the staging root, and the staging root is computed
twice with only a comment linking the copies. Renaming `App` would compile, pass CI and then fail every install at
start-up. V1-44 requires the contract to be pinned by a headless test. A restore after a failed activation must be
journalled for the next start, because a loaded broken Core cannot be unloaded from the Default context.

**CQ-08 — the in-Revit tier cannot yet prove V1-29.** See the In-Revit tier section. It is the only tier that can
show the RevitAPI-major gate and the year-scoped paths inside Revit, and no test does so. The documented R25 path
would try to open a 2026-format model instead of ignoring the test, and Ignores are tolerated.

**CQ-09 — the frozen surfaces are policy text, not tests.** Asset names and the SDK assembly version are pinned
(`Tests/UpdateAssetNameTests.cs:21, 40`; `Tests/SdkAssemblyVersionTests.cs:20, 34`). Several other surfaces are
not:

- the author's consumer path through the NuGet-delivered targets, including year detection, RADKIT001-003 and the
  deploy set;
- complete HUML parse results;
- removals and changes in the public API.

These are the surfaces V1-27 freezes, and the Huml.Net release candidate (`Directory.Packages.props:30`) could
change parse results without anyone noticing.

## Strengths

| Strength | Evidence |
|---|---|
| The headless gates are green for both years with zero skips, warnings as errors and a clean format check | `test-results.md:10-15`; `Directory.Build.props:14` |
| The crash-safe journal defines a recovery for every last step, and quarantine keeps the evidence. Every module journal state and the interrupted Core apply are tested | `Core/Updates/UpdateStaging.cs:590-722, 518-546`; `Tests/UpdateStagingTests.cs:433-543`; `Tests/CoreUpdateTests.cs:168-187` |
| Real-ALC unload is tested headless: a NoInlining weak-reference helper, a WPF canary that flags when the scrubber is no longer needed, and a non-parallel collection that ended the CI flake | `Tests/ModuleUnloadCollectionTests.cs:34-48, 100-107, 136-138, 199-209`; `Core/Loader/ModuleLoader.cs:647-685`; `Core/Loader/WpfAssemblyCacheScrubber.cs:28-36` |
| The load wall is respected through seams: the year arrives as a constructor argument, the Revit application is passed as `object`, activation and persistence sit behind interfaces, and the whole Updates layer is Revit-free | `Core/Loader/ModuleLoader.cs:35-58`; `Core/Loader/IModuleActivator.cs:27-40`; `Core/Loader/DisabledModulesStore.cs:15-22`; `Core/Updates/UpdateStaging.cs:49-53` |
| Incompatible updates are rejected before anything is unloaded, and the entry type is read from metadata only | `Core/Loader/ModuleLoader.cs:304-313`; `Core/Updates/UpdateStaging.cs:76-102, 391-418` |
| One containment helper guards every manifest-supplied path segment and every zip entry | `Core/Loader/PathContainment.cs:24-34`; `Core/Updates/UpdateStaging.cs:294`; `Core/Updates/CoreUpdateStager.cs:63-64` |
| Functional-core extractions with tests: the ribbon leaf walker, panel ordering, proxy naming, the sync report and the slot counter; a pure reducer for the Output view (20 + 18 tests); one layout source for screen and Save; WPF-free selection and filter models | `Core/Ribbon/RibbonLeafWalker.cs:26-180`; `Core/Output/OutputViewSelection.cs:29-107`; `Core/UI/OutputPane.cs:321` and `Core/Output/OutputHistoryText.cs:85`; `rules/ui-service.md:40-41` |
| Build gotchas are pinned as failing tests rather than prose | `Tests/GlobalJsonPinTests.cs:17`; `Tests/ProxySlotDriftTests.cs:34`; `Tests/SdkAssemblyVersionTests.cs:20, 34`; `Tests/WpfUiSplitScopeTests.cs:43`; `Tests/UpdateAssetNameTests.cs:21, 40` |
| Proxy-slot exhaustion is non-fatal by construction and audited at start-up | `Core/Commands/ProxyTypePool.cs:69-98, 104-126`; `Core/Ribbon/RibbonBuilder.cs:951-953, 1032-1056` |
| Hot-reload outcomes are classified honestly and shown once per batch | `Core/Ribbon/RibbonSyncReport.cs:11-24`; `Core/Ribbon/RibbonSyncNotice.cs:15-30`; `Core/Commands/DevReloadHandler.cs:104-113` |
| Gate messages are actionable and name both sides | `Core/Loader/ModuleCompatibilityGate.cs:40-62, 101-103`; dev machine `radkit-20261206_001.log:6` |
| The SDK contract design is deliberate: `IRevitCommandContext` is limited to orchestration, null objects fail loudly, Revit-typed UI helpers are default interface methods, the options object is additive, and XML docs are mandatory | `SDK/IRevitCommandContext.cs:13-29`; `SDK/NullRevitCommandContext.cs:14-18, 33, 48-49`; `SDK/Ui/IRadKitUiService.cs:81-90`; `SDK/Ui/SelectFromListOptions.cs:13-74`; `SDK/RadKit.Revit.SDK.csproj:5` |
| The SDK build plumbing is opt-in, raises coded errors for multi-year mistakes, deploys only the module's own files, and keeps Revit references non-transitive | `SDK/build/RadKit.Revit.SDK.targets:27-53, 55-73`; `SDK/RadKit.Revit.SDK.csproj:28-33` |
| The bootstrap is small and dependency-free, with a RevitAPI-major check on the staged payload and a copy-based backup | `Boot/Bootstrap.cs:8-20`; `Boot/CoreStagedUpdate.cs:24-33, 65-84, 113-118, 148-157` |
| The start-up update check cannot delay start-up, and its throttle fails open (caveat: CQ-36) | `Core/App.cs:243-312`; `Core/Updates/UpdateCheckThrottle.cs:11, 41-45` |
| Config parsing and per-field fallbacks report problems once logging is up (caveat: an unusable path still aborts, CQ-02) | `Core/Config/ConfigLoader.cs:52-69`; `Core/Config/CoreConfig.cs:93-133`; `Core/App.cs:125-131` |
| Output and Log data are safe across hot reload: element ids are stored as raw `long`, exceptions as strings, and rows hold `object` | `Core/Output/CoreOutputChannel.cs:94-97`; `Core/Logging/OutputWindowSink.cs:56-57`; `Core/UI/RadKitUiService.cs:31-37` |
| CI runs a per-year matrix with locked restore, hang dumps, SDK pack, bundle, out-of-solution samples and format | `.github/workflows/ci.yml:21-28, 39-48, 61-73, 90-98, 115-116` |

## Architectural fit against goals

| Goal | Fit | Evidence | Gaps |
|---|---|---|---|
| Modular Core plus independently versioned modules (GUID identity, HUML manifest) | Good | Manifest validation with documented failure modes (`SDK/ModuleManifest.cs:149-289`); compatibility gates (`Core/Loader/ModuleCompatibilityGate.cs`) | CQ-16 duplicate identity; CQ-12 panel ownership; CQ-25 version semantics |
| Isolation and in-session hot reload through collectible ALCs | Good, with caveats | Measured unload fix and canary (`Core/Loader/ModuleLoader.cs:647-685`; `Tests/ModuleUnloadCollectionTests.cs:100-106`) | CQ-04 prefix delegation; CQ-14 timeout handling; CQ-32 .NET 10 coverage |
| pyRevit-like ease of development (`00:63`: V1-21, V1-24, V1-25, V1-49) | Partial | Watcher with coalesced prompts (`Core/Commands/DevReloadHandler.cs:25-80`); pyRevit-parity dialogs (P-G07) behind a fake-friendly SDK | Ceremony rather than structure: CQ-23 entry class (pyRevit P-A01/P-A02 need none), CQ-24, CQ-46, CQ-21; loop correctness: CQ-18, CQ-34, CQ-39 |
| Update loop: all or one, crash-safe, with rollback | Partial | Journal and quarantine (`Core/Updates/UpdateStaging.cs:590-722`); pre-unload rejection (TASK-124) | CQ-03, CQ-05, CQ-06, CQ-13, CQ-15; CQ-01 on the GitHub path |
| Distribution from a folder, UNC share or GitHub | Partial | Revit-free sources, Updates 74.1 % (`test-results.md:36`) | CQ-01 (GitHub path), CQ-05 (V1-13 bound), CQ-04 (V1-18 dependencies) |
| Revit 2025 and 2026 side by side | Good in code, weak in migration | Shadow, staging, cache and disabled list are year-scoped (`Core/Loader/ShadowCopyHelper.cs:24-26`; `Core/Updates/UpdateStaging.cs:105-113`) | CQ-10 legacy literal; CQ-29 logs; CQ-08 in-Revit year test; CQ-37 |
| 1.x compatibility promise | Weak | `Tests/SdkAssemblyVersionTests.cs`, `Tests/UpdateAssetNameTests.cs` | CQ-09, CQ-11, CQ-12, CQ-21, CQ-22, CQ-07 |
| Testability under the load wall | Good pattern, unevenly applied | Functional-core helpers and seams (see Strengths) | CQ-05, CQ-06, CQ-07, CQ-20, CQ-30, CQ-34 |
| Minimal, dependency-free bootstrap | Good | `Boot/Bootstrap.cs:8-20` | CQ-07 contract pin; CQ-03 Core rollback |

## Appendix - adversarial review log

All 64 lens findings and 48 strengths were challenged by a sceptic who reopened every citation. None was refuted.
"Final" names the row in this document.

| Lens item | Final | Disposition | Reason |
|---|---|---|---|
| runtime-loop-01 (year literal) | CQ-10 | Downgraded | High to Medium. Scope is limited to the consumers of `modules-directory` (shadow, staging, cache and disabled list stay year-correct). Only configs generated before df76361 are affected, and that commit predates the first bundle commit, 6593c38. Must-v1 kept per `00:77, 117`. Merged with ribbon-commands-02 |
| runtime-loop-02 (crash-on-load marker) | CQ-13 | Downgraded | High/Must to Medium/Should. V1-06's acceptance tests a managed throw. The developer case heals itself on rebuild. Land with CQ-03 |
| runtime-loop-03 (ALC prefixes) | CQ-04 | Upheld | All citations verified. The runtime symptom is unreproduced |
| runtime-loop-04 (startup commit-before-verify) | CQ-03 | Upheld | Restates 00 A1/B1. Its value is the unified transaction. Correction: reconcile outcomes reach the Log pane through `OutputWindowSink` (`Core/Logging/AppLog.cs:41`); only `bootstrap.log` is invisible inside Revit |
| runtime-loop-05 (reload after timeout) | CQ-14 | Upheld | Minor correction: the timeout Warning reaches the log and the Log pane (`Core/Loader/ModuleLoader.cs:635-637`), but there is no UI signal |
| runtime-loop-06 (swap exception) | CQ-15 | Upheld | Likelihood is modest because the module folder is not ALC-locked (shadow copy), but the message is still false |
| runtime-loop-07 (duplicate GUID) | CQ-16 | Upheld | Verified. No test or task covers it |
| runtime-loop-08 (unguarded CreateDirectory) | CQ-02 | Downgraded | Medium to Low on its own. The V1-15 mapping was dropped, because UNC distribution goes through `sources::` (`conv/core-config.md:17`). Merged into CQ-02, which shares the fix |
| runtime-loop-09 (path rules duplicated) | CQ-07 + CQ-37 | Downgraded | The `core\` subfolder is already single-sourced (`Core/Updates/CoreUpdateStager.cs:21, 82`), and only the root builder is duplicated. The pinning test is Must (part of CQ-07). The consolidation is Low/Should (CQ-37) |
| runtime-loop-10 (validation pipelines) | CQ-38 | Downgraded | The comment scopes "same rules" to the gate, and the entry type is checked at load by the activator. The only real divergence is TASK-142 |
| runtime-loop-11 (ribbon statics in loader) | CQ-06 | Upheld | Merged with tests-tdd-ci-02. The claim that this is why -05 and -06 "went unnoticed" is speculative and was dropped |
| runtime-loop-12 (App.OnStartup; duplicated check) | CQ-05, CQ-36, CQ-02 | Upheld | Split: the duplication goes to CQ-05, the throttle bug to CQ-36 (untracked), and the `CoreStartup` extraction to CQ-02's recommendation |
| runtime-loop-13 (same-year instances) | CQ-17 | Upheld | Effects are inferred from code; confidence medium |
| runtime-loop-14 (watcher prefix) | CQ-39 | Upheld | The colliding prefix is hypothetical in the current naming example |
| runtime-loop-15 (state machine) | CQ-40 | Upheld | Treat as cleanup alongside V1-46 and V1-49 |
| ribbon-commands-01 (BuildAll isolation) | CQ-02 | Upheld | API contracts checked in RevitAPIUI.xml. Added `SDK/Config/RibbonConfig.cs:14-15` and `Core/App.cs:368-382` |
| ribbon-commands-02 (config migration) | CQ-10 | Upheld | Merged. Only `modules-directory` needs detection, because the log-directory default has no year |
| ribbon-commands-03 (no panel-level diff) | CQ-18 | Downgraded | High to Medium. Per-button catches make duplicate adds log noise rather than breakage. The false Applied occurs only when the tab is missing |
| ribbon-commands-04 (panel sharing) | CQ-12 | Downgraded | High to Medium. Sharing is opt-in. Must applies only to the decision, the documentation fix and the warning; item-level sharing is Post-v1 |
| ribbon-commands-05 (UpdateModulesCommand) | CQ-05 | Upheld | Merged with tests-tdd-ci-01. The Must status comes from V1-08, V1-09 and V1-13 |
| ribbon-commands-06 (diff baseline) | CQ-19 | Upheld | Key fact added: the manifest is assigned before the gates (`Core/Loader/ModuleLoader.cs:489`) |
| ribbon-commands-07 (sync planner) | CQ-20 | Upheld | The slot-name resolver must be injected, because indices depend on session order |
| ribbon-commands-08 (pulldown theme) | CQ-42 | Downgraded | Medium to Low. Unverified at runtime with mixed evidence: TASK-101's re-verify reported icons switching. Fold into TASK-101 |
| ribbon-commands-09 (availability pool) | CQ-43 | Downgraded | Medium to Low. Overflow is logged at Warning. Pool replacement is Post-v1. "pyRevit has no such ceiling" was unverified and has been dropped |
| ribbon-commands-10 (services after OnLoad) | CQ-41 | Downgraded | Medium to Low. `conv/command-authoring.md:34` was dropped as evidence, because it concerns command run time |
| ribbon-commands-11 (leaf data duplication) | CQ-54 | Upheld | Correction: TASK-097 must be fixed separately, not "by construction" (`rules/ribbon.md` known-quirk rule) |
| ribbon-commands-12 (dead AdWindows code) | CQ-44 | Upheld | No callers in `src`. The stale comments are confirmed |
| ribbon-commands-13 (file: links) | CQ-45 | Upheld | Low is correct; modules already run at full trust |
| ui-output-01 (Dispatcher.Invoke deadlock) | CQ-01 | Upheld | Added `Core/Icons/ThemeManager.cs:124` and the `FileSystemSource` logs. The developer-mode 304 path hangs on the happy path. Not reproduced at runtime |
| ui-output-02 (live cap) | CQ-27 | Upheld | The V1-06 mapping is loose |
| ui-output-03 (Module Management errors) | CQ-28 | Upheld | Partly overlaps TASK-105 scope (c) |
| ui-output-04 (out-of-command writes, Clear) | CQ-21 | Downgraded | Must to Should for the behaviour fix. The decision and documentation belong to the V1-27/V1-40 work. Merged with sdk-surface-01 |
| ui-output-05 (logs and years) | CQ-29 | Upheld | The evidence is stronger than stated: the 2025 log reads the 2026 folder at `:4` |
| ui-output-06 (WPF-trapped logic) | CQ-30 | Upheld | `Tests/LogPaneUiTests.cs:97` loads `LogPane` headless, so the `CLAUDE.md` wording is overstated |
| ui-output-07 (UI exception boundary) | CQ-51 | Downgraded | Medium to Low. No renderer fault path was found; only the clipboard COMException is concrete |
| ui-output-08 (contrast) | CQ-52 | Upheld | The contrast was recomputed. The V1-36 mapping is loose |
| ui-output-09 (SelectFromList scale) | CQ-31 | Downgraded | Regex costs apply only in opt-in mode and use the static regex cache. The dictionary merge is the suspect, and it is unmeasured |
| ui-output-10 (LogPane SRP) | CQ-55 | Upheld | The wasted reconcile is trivial |
| ui-output-11 (dialog owner) | CQ-56 | Upheld | Verified in four places |
| ui-output-12 (ProgressScope) | CQ-57 | Upheld | Correction: `Dispose` is already idempotent (`Core/UI/ProgressScope.cs:48-53`) |
| sdk-surface-01 (IOutputChannel) | CQ-21 | Downgraded | High/Must to Medium/Should. Turning `ElementId` into a default interface method is binary-compatible in a minor. A global `Clear()` is the documented contract. The recording gap is tracked in TASK-045 |
| sdk-surface-02 (interface evolution) | CQ-11 | Downgraded | High to Medium; Must only as a sub-item of V1-27. Widening TASK-131 is already in 00. Widening `Initialize` breaks the baseline, not module binaries. `IRadKitModule` added |
| sdk-surface-03 (public manifest) | CQ-22 | Downgraded | High/Must to Medium/Should. Mutating the GUID in `OnLoad` cannot desync, because registration runs afterwards. The placement is deliberate (design spec `:121, 190`) |
| sdk-surface-04 (entry ceremony) | CQ-23 | Upheld | The startup and reload types are already documented (`SDK/IRadKitModule.cs:19-23`). The gap is shutdown and unload |
| sdk-surface-05 (nullable Services) | CQ-24 | Upheld | Verified; no backlog item covers it |
| sdk-surface-06 (transaction attributes) | CQ-46 | Downgraded | Medium to Low; the fix is documentation only |
| sdk-surface-07 (version semantics) | CQ-25 | Upheld | The tests already label "1.0.0a" malformed |
| sdk-surface-08 (fakes diverge) | CQ-26 | Downgraded | Medium to Low on its own, because fake fixes are patch-level. Merged at Medium with tests-tdd-ci-09 |
| sdk-surface-09 (XML docs) | CQ-47 | Upheld | Counts confirmed (7 `.claude/` and 13 `TASK-` references) |
| sdk-surface-10 (IRadKitLogger) | CQ-48 | Upheld | Not freeze-critical, because the members can be added later as default interface methods |
| sdk-surface-11 (samples) | CQ-49 | Downgraded | Medium to Low. There is no `{year}` token for URLs (`Core/Commands/ResourceLinkCommand.cs:71`). The links redirect to the private repository rather than a wrong one |
| sdk-surface-12 (data directory) | CQ-50 | Upheld | The policy is recorded only in a Core-facing document |
| tests-tdd-ci-01 (update orchestration) | CQ-05 | Upheld | The V1-13 recipe was corrected: a token cannot bound synchronous enumeration |
| tests-tdd-ci-02 (loader ribbon seam) | CQ-06 | Upheld | Contradicts TASK-105's headless claim. Kept at High/Must over runtime-loop-11's Medium/Should, because V1-08 and V1-11 changes land in these methods |
| tests-tdd-ci-03 (in-Revit tier) | CQ-08 | Upheld | The `IntegrationTestSupport` leak claim was softened: the dedicated test Revit is launched and closed per run |
| tests-tdd-ci-04 (Bootstrap hand-off) | CQ-07 | Upheld | Coverage line corrected to `test-results.md:51`. `core.apply` is partly pinned. A restore must be journalled for the next start |
| tests-tdd-ci-05 (frozen surfaces) | CQ-09 | Upheld | Matches 00 A9/B6. The consumer job would also regression-test TASK-126 |
| tests-tdd-ci-06 (.NET 10) | CQ-32 | Downgraded | High to Medium. V1-24's manual run on the .5 builds catches a break before release. The `verify3.log` label shows the TFM, not the runtime |
| tests-tdd-ci-07 (CI gates) | CQ-33 | Upheld | `00:102` itself recommends a skip guard |
| tests-tdd-ci-08 (dev-loop handlers) | CQ-34 | Upheld | The Debouncer tests use real time, not a scheduler seam. Merged with the ribbon STR-10 drift |
| tests-tdd-ci-09 (fakes untested) | CQ-26 | Upheld | Merged with sdk-surface-08 |
| tests-tdd-ci-10 (red/green evidence) | CQ-53 | Downgraded | Medium to Low, and Post-v1 (no criterion). The red step is local by design, and most untested commits fall within the skill's exceptions. The sample was re-run for this document: 42 commits, 29 touching a test project (the lens sampled 29 commits) |
| tests-tdd-ci-11 (stale guidance) | CQ-35 | Upheld | The signing and CI-comment lines are only half stale, because V1-04 is Not met |
| tests-tdd-ci-12 (tools scripts) | CQ-58 | Upheld | Two more spikes were found: `tools/inspect-themechangedeventargs.ps1` and `tools/inspect-uithememanager.ps1` |
| runtime-loop STR-1 to STR-9 | Strengths | Upheld | STR-8 caveat: the throttle is marked even after total failure (CQ-36) |
| ribbon-commands STR-1 to STR-8 | Strengths | Upheld | STR-5: `AdWindowsBridge.cs:133-139` is dead code, so the live evidence is `:53-71` |
| ribbon-commands STR-9 (config never fails load) | Strengths (caveat) | Downgraded | Holds for parsing and validation only; `Core/App.cs:144` is unguarded (CQ-02) |
| ribbon-commands STR-10 (handlers coalesce) | Strengths, CQ-34 | Downgraded | Holds for `DevReloadHandler`. `IconRefreshHandler` lacks the Active re-check that `rules/icons.md` describes |
| ui-output STR-1 to STR-9 | Strengths | Upheld | STR-3 was verified for the listed paths only. STR-9 cannot protect against CQ-01 |
| sdk-surface STR-1 to STR-10 | Strengths | Upheld | All citations confirmed |
| tests-tdd-ci STR-1 to STR-10 | Strengths | Upheld | All citations confirmed, including the four reproducing-test commits |

## Appendix - test-results.md (verbatim)

The orchestrator's headless test and coverage record, copied here on 2026-12-06 because the original lives in the
session scratchpad (`<session scratchpad>\audit\test-results.md`; the local path is redacted here and on line 5),
which can be cleared. The text is otherwise unchanged and the original line numbers are kept, so every `test-results.md:NN`
citation in 03, 04 and 06 resolves to the numbered line below. The full log it names (`verify3.log`) was not copied;
03 names it under Sources and Test results and uses it only for the target-framework label in the CQ-32 review row;
every figure above comes from this record.

```text
 1  # Headless test + coverage results — run by the orchestrator, 2026-12-06, master @ 28d7a08
 2  
 3  Method: standard verification from CLAUDE.md, run in PowerShell with `/p:AppData=<scratchpad>` so no deploy
 4  touched the live Revit Addins folder (verified: nothing deployed anywhere; `git status` clean afterwards).
 5  Full log: <session scratchpad>\verify3.log
 6  
 7  | Step | Result |
 8  |---|---|
 9  | `dotnet restore RadKit.Revit.sln /p:RevitYear=2025 --locked-mode` | OK |
10  | `dotnet build RadKit.Revit.sln -c "Release R25" --no-restore --no-incremental` | Build succeeded, 0 warnings (warnings are errors) |
11  | `dotnet test --project src/RadKit.Revit.SDK.Tests/... -c "Release R25" --no-build` | 490 total, 490 passed, 0 failed, 0 skipped |
12  | `dotnet restore ... /p:RevitYear=2026 --locked-mode` | OK |
13  | `dotnet build ... -c "Release R26" --no-restore --no-incremental` | Build succeeded, 0 warnings |
14  | `dotnet test ... -c "Release R26" --no-build` | 490 total, 490 passed, 0 failed, 0 skipped |
15  | `dotnet format RadKit.Revit.sln --verify-no-changes --no-restore` | clean (exit 0) |
16  
17  In-Revit NUnit tier (src/RadKit.Revit.SDK.IntegrationTests, ricaun.RevitTest): NOT run (needs Revit) — by instruction.
18  
19  ## Line coverage (headless suite, R26 binaries; dotnet-coverage 18.12 via `dnx`, external — no repo change)
20  
21  | Assembly | Lines | Line % | Branch % |
22  |---|---|---|---|
23  | RadKit.Revit.Core | 2080 / 7267 | 28.6% | 32.5% |
24  | RadKit.Revit.SDK | 136 / 232 | 58.6% | 58.1% |
25  | RadKit.Revit.Bootstrap | 128 / 201 | 63.7% | 78.0% |
26  | RadKit.Revit.SDK.Testing | 34 / 115 | 29.6% | 12.5% |
27  | **Product total** | **2378 / 7815** | **30.4%** | — |
28  
29  RadKit.Revit.Core by folder:
30  
31  | Folder | Lines | Line % |
32  |---|---|---|
33  | Config | 143/145 | 98.6% |
34  | Versioning | 85/90 | 94.4% |
35  | Services | 18/22 | 81.8% |
36  | Updates | 703/949 | 74.1% |
37  | Output | 232/324 | 71.6% |
38  | Loader | 522/960 | 54.4% |
39  | Icons | 69/268 | 25.7% |
40  | Logging | 12/97 | 12.4% |
41  | Ribbon | 127/1170 | 10.9% |
42  | UI | 149/2381 | 6.3% |
43  | Commands | 20/567 | 3.5% |
44  | App.cs | 0/290 | 0.0% |
45  
46  Notable 0% classes (headless): App, all Commands (UpdateModulesCommand, ModuleManagementCommand, ReloadModulesCommand,
47  DevReloadHandler, RadKitCommandProxy, ProxyTypePool, RevitCommandContext, ReflectionCommandActivator), RibbonBuilder,
48  AdWindowsBridge, ModuleRibbonRegistry, ButtonBuildContext, RibbonSyncNotice, ThemeManager, IconRefreshHandler,
49  DeveloperModeWatcher, OutputState, CoreOutputChannel, UpdateCatalogue, all WPF windows/panes (OutputWindow,
50  ModuleManagementDialog, SelectFromListWindow, AlertWindow, AskValueWindow, ProgressWindow, RadKitUiService),
51  Bootstrap.Bootstrap (entry), SDK RadKitCommandBase / Null* objects; SDK.Testing FakeRevitCommandContext,
52  FakeOutputChannel, FakeProgressScope.
53  Partial: ModuleLoader 47.2%, CommandRegistry 51.2%, GitHubReleasesSource 66.4%, UpdateChecker 73.1%,
54  FileSystemSource 78.9%, UpdateStaging 80.2%, CoreStagedUpdate 71.9%, LogPane 14.3%, SerilogLogger 32.4%.
55  Much of the 0% set sits behind the RevitAPI/WPF load wall by design (see docs/conventions/testing.md) and is the
56  in-Revit tier's job — coverage of that tier is NOT measured.
```
