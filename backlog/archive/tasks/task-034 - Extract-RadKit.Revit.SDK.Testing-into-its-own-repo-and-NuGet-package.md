---
id: TASK-034
title: 'Publish RadKit.Revit.SDK + SDK.Testing to NuGet, per-year versioned (MV-10)'
status: Done
assignee:
  - Claude (RV1-E delivery)
created_date: '2026-06-21 21:07'
updated_date: '2026-07-04 21:19'
labels: []
milestone: m-18
dependencies:
  - TASK-080
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: medium
ordinal: 36000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Modules today must ProjectReference the SDK by path — impossible for third-party authors and for the TASK-035 template. Authors need versioned, restorable packages for both the SDK contract and the testing fakes.

**Outcome:** `RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing` are packed and published to NuGet from this repo, per-Revit-year versioned (mirroring the Nice3point idiom, e.g. 2026.0.x), as part of the release pipeline. (Rescoped by the route-to-v1 review from the original "extract SDK.Testing into its own repo" — same author value, no repo-split overhead; a separate repo remains a post-V1 option if the packages need an independent cadence.)

**Handoff context:** Depends on TASK-080 (Nice3point.Revit.Api references) so the packages' Revit references are NuGet-resolvable by consumers. SDK.Testing's package must reference the SDK package and stay free of Core dependencies.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RadKit.Revit.SDK and RadKit.Revit.SDK.Testing pack cleanly (dotnet pack) with correct metadata, XML docs and per-year versioning
- [x] #2 SDK.Testing's package depends on the SDK package, not a project path, and carries no Core dependency
- [x] #3 A module project outside this repo can restore both packages and build a working module + headless tests against them
- [x] #4 Publishing is scripted (release pipeline step), not manual
- [x] #5 The versioning scheme and its relation to RevitYear is documented
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Plan (RV1-E delivery, 2026-07-04)

**Versioning decision (AC#5):** `PackageVersion = $(RevitYear).$(Version)` → always 4-part `{year}.{major}.{minor}.{patch}` (e.g. `2026.0.9.0`), prerelease tags append naturally (`2026.1.0.0-rc.1`). Year-first mirrors the Nice3point idiom; the full RAD·kit SemVer stays intact after it, derivable from one release tag ("one version number, N per-year artefacts" — versioning.md). Assembly `<Version>` stays year-free (unchanged).

1. `Directory.Build.props`: `IsPackable=false` default + `PackageVersion=$(RevitYear).$(Version)` + shared package metadata (license MIT, repo URL, authors).
2. SDK + SDK.Testing csprojs: `IsPackable=true`, Description, tags, snupkg symbols. Pack maps the SDK.Testing→SDK ProjectReference to a package dependency at the same PackageVersion (AC#2); Revit API refs are PrivateAssets=all so they do NOT flow as dependencies — consumers declare their own (existing repo rule; documented for authors).
3. `tools/pack-sdk.ps1`: per year (2025, 2026) locked restore + `dotnet pack -c "Release R2x"` into `artifacts/packages/`; `-Publish` switch pushes with `--skip-duplicate` using NUGET_API_KEY env var (AC#4).
4. AC#3 automated: temp out-of-repo consumer in scratchpad — nuget.config with local source → module classlib (IRadKitModule impl) + xunit test project using FakeRadKitUiService → build + `dotnet test` green.
5. Docs: versioning.md gains the package-version scheme section; CI pack-validation step added to ci.yml (pack both years, no publish) so pack rot is caught.
6. User action (doc-005): create nuget.org account/API key + first `-Publish` run.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Rescoped by the route-to-v1 review (register MV-10): the original outcome was extracting SDK.Testing into its own repo; the review concluded packing and publishing RadKit.Revit.SDK + RadKit.Revit.SDK.Testing from THIS repo (per-year versions mirroring the Nice3point idiom, e.g. 2026.0.x) delivers the same author value without repo-split overhead — modules today must ProjectReference the SDK by path, which is impossible for third-party authors and for the TASK-035 template. Depends on TASK-080 so the packages' Revit references are NuGet-resolvable. A separate repo remains a post-V1 option if the packages need an independent cadence.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Both packages pack per year (`tools/pack-sdk.ps1`): RadKit.Revit.SDK and RadKit.Revit.SDK.Testing at PackageVersion `{RevitYear}.{Version}` (2025.0.9 / 2026.0.9 after NuGet normalisation), with XML docs, snupkg symbols, MIT licence + repo metadata. Verified via nuspec inspection: SDK.Testing depends on the RadKit.Revit.SDK *package* at the same version — no project path, no Core dependency, no leaked Revit API dependencies (PrivateAssets=all holds).

AC#3 proven end-to-end: an out-of-repo consumer (scratchpad; nuget.config → local package source) restored both packages, built an IRadKitModule implementation + xunit test project using FakeRadKitLogger, `dotnet test` green (1/1).

AC#4: publishing scripted — `pwsh tools/pack-sdk.ps1 -Publish` (NUGET_API_KEY env var, --skip-duplicate for idempotent re-runs). Actual first publish to nuget.org needs the user's API key — logged as a pending user action in doc-005. CI packs both years on every push as validation (pack-rot guard).

AC#5: scheme documented in docs/conventions/versioning.md (new "NuGet package versions" section: year-first 4-part mapping, zero-part normalisation, prerelease flow, consumer Revit-refs note).

DoD: gotchas in .claude/rules/build.md ("NuGet packaging is year-first" section — notably the PropertyGroup-ordering trap: the pack block must sit below the RevitYear derivation). No HUML changes. Tech debt: none new — README package badges/installation docs will come with the release itself (RV1-F/G).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
