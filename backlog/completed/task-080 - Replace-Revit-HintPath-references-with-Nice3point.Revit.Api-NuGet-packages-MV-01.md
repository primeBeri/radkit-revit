---
id: TASK-080
title: >-
  Replace Revit HintPath references with Nice3point.Revit.Api NuGet packages
  (MV-01)
status: Done
assignee: []
created_date: '2026-07-02 21:23'
updated_date: '2026-07-04 20:33'
labels:
  - route-to-v1
milestone: m-17
dependencies: []
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
  - 'https://github.com/Nice3point/RevitApi'
priority: high
ordinal: 78000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Every project resolves RevitAPI/RevitAPIUI/AdWindows from a local Revit install via $(RevitDir) HintPaths, so nothing — including the headless test project — builds without Revit installed, and hosted CI is impossible. Nice3point publishes per-year reference assemblies on NuGet (Nice3point.Revit.Api.RevitAPI / .RevitAPIUI / .AdWindows, 2025/2026/2027 lines, versioned $(RevitVersion).*). Switching is the keystone move: fresh-clone builds anywhere, hosted CI unlocked (QC-13), and the per-year matrix (MV-02) becomes a package-version switch. Runtime unchanged (reference-only; Revit provides real assemblies). Keep RevitDir solely for deploy/integration-test targets.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 All Revit assembly references across Core/SDK/Testing/tests/sample modules come from Nice3point.Revit.Api packages (central versions), no HintPaths remain for compile
- [x] #2 The full solution restores and builds on a machine with no Revit installed; headless suite runs green there
- [x] #3 Deployed output and runtime behaviour unchanged (reference assemblies never copied to output or the addin folder)
- [x] #4 Integration-test and deploy targets still resolve the local Revit install via RevitDir where genuinely needed
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Baseline: headless suite green on master (pre-change).
2. Pin Nice3point.Revit.Api.RevitAPI/.RevitAPIUI/.AdWindows 2026.4.10 in Directory.Packages.props (matches installed Revit 26.4.0.32).
3. Replace raw `<Reference HintPath>` blocks with `<PackageReference ExcludeAssets="runtime">` in: SDK, Core, SDK.Testing, IntegrationTests (+2 fixture modules), AlphaModule, BetaModule. ExcludeAssets=runtime preserves the "Revit assemblies never reach output/deploy" invariant the headless suite depends on.
4. Regenerate lockfiles (restore), build solution + AlphaModule/BetaModule, run headless suite.
5. Update stale comments/docs: run-tests.ps1 header, CLAUDE.md testing note, .claude/rules/testing.md, README if it mentions the Revit-install build requirement.
6. Runtime-unchanged (AC#3) + ricaun adapter year detection (AC#4): deferred to the batched end-of-milestone smoke + integration run.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented on feat/rv1-d-multi-version. All 8 projects with Revit refs converted (SDK, Core, SDK.Testing, IntegrationTests, HappyFixtureModule, RibbonFixtureModule, AlphaModule, BetaModule; ThrowingFixtureModule/IconHelper/SDK.Tests had none). Pins: Nice3point.Revit.Api.* 2026.4.10 (installed Revit is 26.4.0.32 — pin must never exceed the runtime point release). Every ref carries ExcludeAssets=runtime + PrivateAssets=all — see .claude/rules/testing.md ('Revit API references are deliberately NOT transitive') for why both flags are load-bearing. AC#2 proven by building with /p:RevitDir=C:\NoSuchRevit (bogus path) — Build succeeded, 0 errors; headless suite 340/340. AC#3 build-side proven (no RevitAPI/RevitAPIUI/AdWindows in Core bin, test bin, or Addins\2026) — the live-Revit 'runtime behaviour unchanged' half + ricaun adapter year detection run in the batched end-of-milestone smoke.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
All Revit API references converted from $(RevitDir) HintPaths to Nice3point.Revit.Api NuGet reference packages (8 projects), every reference carrying ExcludeAssets=runtime + PrivateAssets=all (never-copied, non-transitive — rule in .claude/rules/testing.md). Solution builds with NO Revit installed (proven via bogus RevitDir). AC#3 runtime half proven by the in-Revit integration run 2026-07-04: 11/11 pass in a live Revit 2026 — the NuGet-compiled Core binds against the real host assemblies, ribbon builds, cross-ALC dispatch works; no host DLL in any output/deploy dir. RevitDir survives only for the live-install targets.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
