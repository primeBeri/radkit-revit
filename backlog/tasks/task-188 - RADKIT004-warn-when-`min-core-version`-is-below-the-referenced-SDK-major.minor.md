---
id: TASK-188
title: >-
  RADKIT004: warn when `min-core-version` is below the referenced SDK
  major.minor
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:33Z'
updated_date: '2026-12-10T16:21:00Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 32500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25: a module whose `min-core-version` is below the SDK it was compiled against can be offered to a Core older than that SDK. A build warning catches the mismatch before release. Moved here from TASK-125.

- **Tier (after decisions):** should-v1 · V1-25 · Size S · Phase P2 · Owner legs: none
- **Depends on:** none to start. AC#2's negative fixture runs in TASK-131 AC#6's consumer job (an AC-level edge). On the freeze-gate list (MSBuild surface)
- **Decisions applied:** none
- **Source:** 06 §3 N-42 (02 G-18; 05 A-06, P-05, G-10; 04 E-01 #4)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A build warning fires when `module.huml`'s `min-core-version` is below the SDK major.minor; the year prefix is stripped from the year-first PackageVersion before comparing (`Directory.Build.props:64`)
- [x] #2 A negative fixture runs in TASK-131 AC#6's consumer job
- [x] #3 It is documented in the manifest reference and listed in TASK-131's document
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
Plan (self-approved under the owner's delegation):
1 (Complex: frozen MSBuild surface): the pack-time Year.props also sets RadKitSdkVersion = the SDK's $(Version) (the year-first PackageVersion without its year). RadKitReadModuleManifest outputs MinCoreVersion. RadKitValidateModule reads module.huml when present and raises warning RADKIT004 when min-core-version is present and its major.minor is below RadKitSdkVersion's (a prerelease or build suffix is ignored; an unparseable value is left to the load gate). In-repo, src/modules/Directory.Build.props sets RadKitSdkVersion from the root Version, so every sample build runs the check.
2 (Standard): the consumer job (Test-ConsumerModule.ps1) gains a warning-expecting case, min-core-version 0.0.1 -> RADKIT004 only, exit 0.
3: docs: compatibility.md RADKIT004 row (TASK-131's document), versioning.md's manifest bullet, module-csproj.md's checks, the template AGENTS.md row, build-release.md's code list.
4: validation: standard verification; the consumer job locally against a freshly packed SDK for every year; the deploy output byte-identical against master (build-release.md); the template test.
5: inline self-review against build-release.md (3 tasks at most are code, one Complex: Pass 1 agent).
6: learning capture.
Minor calls (Claude): warn only when the key is present and below (absent stays silent, per the audit's 'do not widen V1-25'); a warning, not an error, so MSBuildWarningsAsMessages or NoWarn can silence it.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Plan deviations after the Pass 1 review (all minor calls, Claude):
- The baked property is _RadKitSdkPackageVersion, not RadKitSdkVersion: generated repositories already set RadKitSdkVersion for their package pin, which would have overridden it.
- AC#1's year strip is done at the source: the SDK's pack bakes its plain $(Version) beside the year, so no consumer value is ever parsed.
- min-core-version is read with property functions, not the RadKitReadModuleManifest inline task: compiling that task on every module build cost ~0.4 s warm (1100 vs 680 ms, measured), and hot-reload rebuilds would pay it. The reader is unchanged against master.
- The warning's suggestion follows the template's rule: a prerelease of X.Y.0 is its own minimum.
- Absent key: silent (the audit: do not widen V1-25). A malformed value: silent, left to the load gate.
Accepted: in-repo samples only warn after a minor bump (an MSBuild Warning is not a compiler warning); the consumer fixture's clean case is the hard gate, and versioning.md's bump note says so. PrivateDepFixtureModule is not checked (harmless: a lower bound only); no draft.
Checks: standard verification at 5121a3e (1356 tests, every year, 0 warnings, samples, format); deploy output byte-identical to master's every year; consumer job against a freshly packed SDK, 17/17 per year including RADKIT004; the template test (every check, including no-warning builds on a packed 0.9.1-tpl SDK); a manifest-shape matrix (quoted with comment, unquoted, tab separator, single quotes, indented, commented, 'latest', a 10+ digit part, and a line of MSBuild-special characters). No Revit tier: build-time only.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## RADKIT004: min-core-version below the SDK's major.minor (TASK-188)

A module built against RadKit.Revit.SDK X.Y may use X.Y's API, so a module.huml min-core-version below X.Y lets an older Core be offered a module it cannot load (V1-25). RadKitValidateModule now raises the build **warning** RADKIT004 in that case, naming module.huml and suggesting the value to raise it to.

- **The SDK's version is baked at pack time:** Year.props gains _RadKitSdkPackageVersion = the SDK's $(Version), the year-first PackageVersion without its year. In-repo, src/modules/Directory.Build.props sets it from the root Version.
- **The check:** min-core-version is read with property functions (no inline-task compile on each build) and compared by major.minor with VersionLessThan. A prerelease or build suffix is ignored. An absent key, or a value that is not a version, is silent (the load gate owns it).
- **The suggestion** follows the template's rule: X.Y.0, or for a prerelease of X.Y.0 the prerelease itself, because Core 1.0.0-rc.1 is below 1.0.0.
- **Silencing it:** NoWarn or MSBuildWarningsAsMessages (both checked).
- **The consumer job** (tools/ci/Test-ConsumerModule.ps1) gains a -Warning mode and a RADKIT004 case: success, with that warning only.
- **Docs:** compatibility.md defines the reserved RADKIT004. versioning.md: the manifest bullet, plus a bump note to raise the samples' and the fixture's min-core-version. module-csproj.md, the template's AGENTS.md, and build-release.md (the code list; the baked property, never named RadKitSdkVersion).

**Tests:** standard verification (1356 per year on R25/R26/R27, 0 warnings, samples, format); the consumer job against a packed SDK (17/17 per year); the template test; deploy output byte-identical to master's every year; a manifest-shape matrix. **Review:** Pass 1 by Radberi-ProductionReadiness. Two Important findings (the property name, the RC suggestion) and three Minor ones were fixed. The re-check passed, and its tab nit was fixed. No Revit tier: build-time only.
<!-- SECTION:FINAL_SUMMARY:END -->
