---
id: TASK-136
title: Pin the .NET SDK to 10.0.404 via global.json and move CI to SDK 10
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:35:53Z'
updated_date: '2026-12-05T16:06:36Z'
labels: []
milestone: m-20
dependencies: []
references:
  - .github/workflows/ci.yml
  - .github/workflows/release.yml
  - Directory.Build.props
priority: medium
type: chore
ordinal: 130000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the 2026-12-05 toolchain dependency check. .NET 8 and 9 reached end of support on 2026-11-10, so the installed 8.0.428 SDK is final. The repo has no `global.json`, so local builds resolve the highest installed SDK (10.0.404) while `.github/workflows/ci.yml` and `release.yml` use `dotnet-version: 8.0.x`. Because `Directory.Build.props` sets `LangVersion=latest` and `AnalysisLevel=latest` with `TreatWarningsAsErrors`, local builds compile with C# 14 and the .NET 10 analysers and CI with C# 12 and the .NET 8 analysers: code can build locally and fail in CI, or the analyser warnings (errors here) can differ. The `net8.0-windows` TFM stays: the Nice3point 2025/2026 reference packages (up to 2025.4.60 / 2026.4.10) still target net8.0-windows, and Revit 2025.5/2026.5 run net8 add-ins on .NET 10. While in the workflows, bump the stale actions: `actions/setup-dotnet` v5→v6 and `actions/upload-artifact` v4→v7 (`actions/checkout@v7` and `NuGet/login@v1` are current).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A `global.json` pins SDK 10.0.404 with a patch-level roll-forward policy, and `dotnet --version` in the repo resolves to it
- [x] #2 CI and release workflows install SDK 10.0.x; TargetFramework stays net8.0-windows in every project
- [x] #3 `actions/setup-dotnet` and `actions/upload-artifact` are on their current major versions
- [x] #4 CI matrix (R25 + R26 build, headless tests, format check, bundle) is green on the PR
- [x] #5 `.claude/rules/build.md` and CLAUDE.md state the SDK pin and the SDK/TFM split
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
1. (Trivial) Add global.json: sdk.version 10.0.404, rollForward latestPatch, allowPrerelease false; confirm dotnet --version.
2. (Standard) ci.yml + release.yml: setup-dotnet@v6 with dotnet-version 10.0.x (step names), upload-artifact@v7. TFM untouched.
3. (Trivial) Docs: build.md (SDK pin + SDK/TFM split) and CLAUDE.md Build & Test one-liner.
4. Validation: standard verification both years + bundle tier (pack-bundle.ps1); fix any new C#14/.NET10 analyser fallout (none expected: local builds already used 10.0.404).
5. Review: inline self-review (<=3 Standard tasks). Learning capture: admission test.
6. PR; AC#4 checked from the PR's CI run.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Used setup-dotnet's global-json-file input rather than dotnet-version 10.0.x so CI cannot drift to a newer feature band. Verification: standard (both years, 476/476 each, format clean) + bundle tier OK. Learning capture: the SDK/TFM rule went into build.md (it is the guidance an agent would get wrong); nothing else. PR #17.

AC#4: PR #17 CI green — run 47539811615 (R25, R26, format, bundle all pass on SDK 10).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Pinned the .NET SDK to 10.0.404 via global.json (latestPatch) and moved CI/release to setup-dotnet@v6 reading that file, so local and CI compile with the same C# version and analysers; bumped upload-artifact to v7. TFM stays net8.0-windows everywhere. build.md and CLAUDE.md document the SDK pin vs TFM split. Verified: standard verification both years, bundle tier. PR #17.
<!-- SECTION:FINAL_SUMMARY:END -->
