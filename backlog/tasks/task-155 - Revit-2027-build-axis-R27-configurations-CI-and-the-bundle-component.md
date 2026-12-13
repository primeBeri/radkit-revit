---
id: TASK-155
title: 'Revit 2027 build axis: R27 configurations, CI and the bundle component'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:30Z'
updated_date: '2026-12-08T20:38:04Z'
labels:
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 20600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Split from N-58 at the owner's P0b answers (2026-12-07). Smoke window 1 runs on 2025, 2026 and 2027 at the P1 gate, and N-37's revit2027 zip and TASK-128's 2027 bundle need a 2027 build, whatever TASK-109's spike finds about isolation. So the build axis starts in P1 beside the spike; N-58 keeps the isolation work and the 2027 in-Revit tier and smokes.

- **Tier (after decisions):** must-v1 · V1-42, V1-01 · Size M · Phase P1, from its start (r1 needs it by about [5]) · Owner legs: none
- **Depends on:** none to start. The target framework follows TASK-109 AC#3: start on net8.0-windows and switch if the spike recommends a net10.0-windows axis. N-37, N-58 and TASK-128 depend on it
- **Decisions applied:** decision-004 (2027 in 1.0); decision-010 (the target framework follows TASK-109's spike and is on the freeze-gate list)
- **Source:** N-58 AC#3-5 and the build.md half of AC#7 (06 §3 N-58, widened by decision-004)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Debug R27 and Release R27 configurations exist with the `REVIT2027` constant, a per-year lockfile and obj, and the `Addins\2027` deploy; the target framework is the one TASK-109 recommends and the freeze gate confirms
- [x] #2 CI restores, builds and tests 2027 beside 2025 and 2026, with zero warnings and zero skipped tests
- [x] #3 The bundle gains an R2027 component, and `pack-bundle.ps1`'s per-DLL RevitAPI check (N-27) covers it
- [x] #4 The per-year build matrix in `.claude/rules/build.md` names 2027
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
1. Build axis + TFM (Complex): Debug/Release R27 (RevitYear 2027); Packages.props 2027 group (API 2027.0.0, Toolkit 2027.0.0, Extensions 2027.0.0: lowest; both reference RevitAPI 27.0.10, none <= 27.0.0), 2026 group narrowed; net10.0-windows everywhere (IconHelper net10.0) except the Bootstrap (net8 on 2025/2026, net10 on 2027); sln R27 rows; lockfiles x3 years incl. Alpha/Beta. AssemblyRefs checked per year.
2. Headless suite on net10 (Standard, TDD): newer-platform tests take System.Text.Json 11 from NuGet (ExcludeAssets=all, after-build copy to TestAssets) instead of a newer installed runtime; guard test fails with a bump message once the runtime catches up.
3. CI + scripts (Standard): ci.yml 2027 leg; pack-bundle 3 years, TFM-derived output path, R2027 component, Bootstrap System.Runtime major check (8 on 2025/2026, 10 on 2027); pack-sdk/release.yml 3 years; TFM comments.
4. Docs/rules sweep (Standard): build.md, CLAUDE.md, README, CONTRIBUTING, module-csproj.md, loader.md heading, skills/agent/command per the implementation notes.
5. Validation: standard verification R25/R26/R27; in-Revit 2025/2026/2027 on net10; bundle pack + ApplicationPlugins install on each year; production smoke x3; one-off net8-built module load; TASK-146 record.
6. End-of-plan review: Radberi-ProductionReadiness Pass 1.
7. Learning capture.
Call (YAGNI): the net8-built module check is a one-off smoke leg, not a permanent fixture: a net8 project cannot reference the net10 SDK (NU1201/CS1705), so a permanent fixture would mean committed binaries for a 0.9.x-only case.

2a (added in Task 2, blocks AC#2): PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload used a tight 10-pass GC loop; it failed 1 in 7 full R27 runs on net10. It now uses ModuleUnloadCollectionTests.GcUntilCollected, which yields 100 ms between later passes like the loader's WaitForUnload (its comment records ~1 in 10 failures without the sleep).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-109 (decision-023; docs/decisions/2026-12-08-revit-2027-isolation-and-tfm.md).

Target framework:
- net10.0-windows on every year: the SDK, SDK.Testing, Core, both test projects, the fixtures, Alpha and Beta, and the template. The Icon Helper becomes net10.0.
- Exception: the Bootstrap stays net8.0-windows on 2025 and 2026 (net10 on 2027). TASK-165 adds its floor message.

Measured in the spike's throwaway build:
- Switch per csproj (a conditional TargetFramework), never with a global /p:TargetFramework: restore and project refs fail with NU1202.
- 0 warnings on all three years, with no source changes.
- The unsigned prompt on every year is 'Security - Unsigned Add-In', with a 'Load Once' button that can be clicked via EnumChildWindows + BM_CLICK.

2027 pins (lowest stable line, per Directory.Packages.props):
- RevitAPI, RevitAPIUI and AdWindows at 2027.0.x. The spike used 2027.4.0, which references RevitAPI 27.4 against a 27.3 host.
- Pick a Toolkit and Extensions whose RevitAPI reference is 27.0 or lower. Toolkit 2027.0.5 references 27.4, and Extensions 2027.0.6 references 27.3. If none exists, record why a higher reference is acceptable on 2027.0 to 2027.3: it bound on 27.3, probably through Revit's resolver, which isn't recorded anywhere. Record the real floor in the props comment.
- The old !='2025' group becomes =='2026'.

Verification beyond AC#2:
- Run the in-Revit suite on net10 on 2025.5 and 2026.5 (only 2027 has run it).
- Keep one net8-built fixture module in the in-Revit tier, to prove that net8-built modules still load.
- Install from the ApplicationPlugins bundle on 2027 (AC#3).

Sweep, because these state net8 or two years:
- .claude/rules/build.md:25-30 ('Don't raise the TFM');
- CLAUDE.md:7,30; README.md:5,39; CONTRIBUTING.md:8;
- docs/conventions/module-csproj.md:12;
- the comments at ci.yml:35,88,110 and release.yml:28;
- tools/pack-bundle.ps1:17 () and :42 (the hard-coded bin\\net8.0-windows path, which is a code change);
- revit-manual-test-checklist/SKILL.md:20 and its per-year table;
- Radberi-PlanExecute/SKILL.md:92; Radberi-CodeSimplification/SKILL.md:7,45-48;
- .claude/agents/Radberi-ProductionReadiness.md:4; .claude/commands/Analyse.Architecture.md:66;
- loader.md's heading 'Core's own dependencies stay un-isolated (until Revit 2027)', which becomes '(1.x; TASK-218, decision-022)'.

From TASK-220 (2026-12-08): ModuleLoadContextTests' newer-platform tests (NewerRuntimeCopyOf) take System.Text.Json from a .NET runtime newer than the test process's: .NET 10 today, in a net8 test process. When this task retargets the tests to net10, those tests need a .NET 11 runtime on the machine and in CI, or a test asset that stands in for a newer platform assembly.

Validation at 983f09c (2026-12-08): standard verification R25/R26/R27 (locked restore, 0 warnings, 634/634 each, format clean). pack-bundle: three components; Core RevitAPI 25.0/26.0.4/27.0; Bootstrap System.Runtime 8/8/10. In-Revit 18/18 on 2025, 2026 and 2027 (the first net10 runs for 2025/2026). Production smoke on all three: Core startup 19 steps; PrivateDepFixture Active with its dependency from its shadow copy. On 2025 and 2026 the already-deployed net8-built modules (Alpha, Beta, pyRevit Analysis/Project: System.Runtime 8.0, SDK 0.9.0.0) load Active beside the net10 Core, which is the one-off net8 check (GammaModule rejected on 2025 by min-revit-version, as designed). Bundle install (AC#3) on all three: RADkit.bundle in ApplicationPlugins with the Addins deploy moved aside; Revit mapped Bootstrap and Core from Contents\{year}; Core startup 19 steps; no new errors. Unload-timeout warnings today still 5 (all from one earlier 2026 run, TASK-223).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Revit 2027 joins the build, and every year moves to .NET 10 (decision-023). Debug/Release R27 select RevitYear 2027 (REVIT2027, packages.2027.lock.json, obj\2027, Addins\2027). Directory.Packages.props pins 2027 on its lowest lines: API 2027.0.0; Toolkit and Extensions 2027.0.0, whose RevitAPI reference is 27.0.10, because no release references 27.0.0 or lower. The reason and the floor are recorded in the props comment. The old !='2025' group is narrowed to 2026, so an unknown year fails restore. Every project targets net10.0-windows (Icon Helper net10.0) except the Bootstrap, which stays net8.0-windows on 2025/2026 so a host below the .NET 10 floor still loads it; pack-bundle.ps1 checks that from the built DLL. CI gains a 2027 leg. pack-bundle builds three components and takes Core's output folder from MSBuild; pack-sdk and release.yml pack all three years. The headless suite needed only test-side changes on net10: the newer-platform tests use System.Text.Json 11's net10.0 build (PackageDownload, so its dependencies stay out of the test process); the year tests check against the build's own RevitYear; one collect-after-unload test uses the suite's yielding GC wait. Rules, skills, the agent, CLAUDE.md and the docs now say net10 and 2025-2027, with a history entry for the replaced net8 rule. Verified at d55c44b: standard verification R25/R26/R27 (0 warnings, 634/634 each, format clean); bundle validated. At 983f09c (later commits change tests, docs and the bundle script's output parsing only): in-Revit 18/18 on 2025, 2026 and 2027; production smoke on all three, with already-deployed net8-built modules Active beside the net10 Core on 2025/2026; the ApplicationPlugins bundle installed and started on all three, with Bootstrap and Core mapped from Contents\{year}. Readiness review: Pass 1 found 0 critical, 2 important and 5 minor; all resolved, and the re-check reports nothing blocking. Follow-ups: TASK-128 depends on TASK-165 and records the packaging break (the first publish must be at least a minor bump; module and test projects must retarget); TASK-147 records 2027's per-DLL floor of 27.0.10; TASK-195 keeps the installation.md rewrite; TASK-209 also condenses build.md; TASK-224 (Mop-up) for the runner's 'Always Load' advice. Call: no permanent net8 fixture; the deployed net8 modules cover the check.
<!-- SECTION:FINAL_SUMMARY:END -->
