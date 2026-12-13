---
id: TASK-318
title: >-
  RADKIT011: an opt-out for a third-party file that holds a path under the user
  profile
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T13:17:44Z'
updated_date: '2026-12-13T12:44:50Z'
labels:
  - should-v1
  - sdk
milestone: m-20
dependencies: []
priority: low
ordinal: 33640
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-280 (Production Readiness I-3). RADKIT011 fails a pack when any payload file holds the project folder, its obj folder or the user profile followed by a separator. A non-deterministic NuGet package built on a machine whose profile path equals this one's (both C:\Users\user, say) would fail the pack with no fix open to the author. The boundary match (TASK-280) removed the common prefix case (C:\Users\user against C:\Users\username). An opt-out (a RadKitSkipMachinePathCheck property, or a warning for files with NuGetPackageId metadata) is new public surface in compatibility.md: an owner decision.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Self-approved (owner delegation); Standard, TDD. Owner decision B.
1. Move RADKIT011's scan out of RadKitPackModuleZip into an internal target, _RadKitCheckMachinePaths (no new public surface), so a test can run it on crafted payload items.
2. RadKitFindMachinePaths keeps each file's metadata on its output items, so NuGetPackageId reaches the check.
3. A file with NuGetPackageId gets a RADKIT011 warning naming the package and its version; the author's own files keep the error.
4. Test: tools/ci/Test-ModulePack.ps1 runs a temp project that imports the SDK targets and calls the target on two files holding the profile path, one tagged with a package. Expect one warning naming the package and one error naming the other file. Red first.
5. Docs: compatibility.md, module-csproj.md, module-publishing.md and build-release.md's '004 is a warning' line; CHANGELOG.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Also (Pass 1 re-review): RADKIT011's roots include $(HOME). On a shared CI account (Linux GitHub runner, HOME=/home/runner) a non-deterministic package built on the same kind of runner carries /home/runner/work/..., a false positive of the same family.

Owner decision 2026-12-11: yes. RAD·kit cannot control third-party DLLs, so RADKIT011 gets either an opt-out for such a file or is downgraded to a warning; choose at planning (the warning is the smaller public surface). Promoted from post-v1 to should-v1: it changes the SDK's build surface, which freezes at 1.0.

Owner decision (MANUAL-CHECKS, 2026-12-13): B — a packed file that came from a NuGet package (carries NuGetPackageId) gets a RADKIT011 warning naming the package instead of the error; the author's own files keep the error. No new property; RADKIT011's documented behaviour changes (compatibility.md).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
RADKIT011 now separates a NuGet package's file from the module's own (owner decision B).

- A payload file carrying NuGetPackageId that holds this machine's path is a warning naming the file, the package and its version, and the root it holds. Its author cannot rebuild the file, and a publisher's profile path can equal theirs.
- The module's own files and its project references' files keep the error.
- No new property. RADKIT011's documented behaviour changed in compatibility.md, module-csproj.md, module-publishing.md and build-release.md.

The scan moved from RadKitPackModuleZip into an internal target, _RadKitCheckMachinePaths, which the pack depends on. RadKitFindMachinePaths now keeps each file's metadata on its output items; before, it dropped NuGetPackageId.

Test: Test-ModulePack.ps1 runs the target in a bare project that imports only the SDK targets, on two files holding the profile path. One is tagged Acme.Vendor 1.2.3. It expects a warning naming that package and an error naming only the other file. Red first (the target did not exist), then green.

Checks: the full Test-ModulePack.ps1 passes locally on every year (12 PASS). AlphaModule R26 builds with 0 warnings. Deploy is untouched (the change is pack-only). CI runs Test-ConsumerModule per year.
<!-- SECTION:FINAL_SUMMARY:END -->
