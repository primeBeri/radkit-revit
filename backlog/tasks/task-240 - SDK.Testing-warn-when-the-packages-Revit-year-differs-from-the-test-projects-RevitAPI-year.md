---
id: TASK-240
title: >-
  SDK.Testing: warn when the package's Revit year differs from the test
  project's RevitAPI year
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T09:39:28Z'
updated_date: '2026-12-16T08:38:21Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
type: feature
ordinal: 90150
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-184 (Production Readiness, out of scope). RADKIT003 checks that a module's Nice3point RevitAPI year matches its RevitYear, but only for RadKitModule projects. An in-Revit test project (RadKitInRevitTests=true) can reference RadKit.Revit.SDK.Testing 2026.x while its RevitAPI reference is 2025.x. ricaun then launches 2025, and the SDK.Testing build carries 2026 references. A check like RADKIT003 for RadKitInRevitTests projects would catch it at build time.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An in-Revit test project on the packed SDK.Testing whose resolved Nice3point.Revit.Api.RevitAPI is another Revit year fails with RADKIT012; on its own year it builds (consumer harness)
- [x] #2 RadKitSkipRevitApiCheck=true skips RADKIT012; in-repo (no baked year) nothing changes
- [x] #3 compatibility.md and integration-testing.md list RADKIT012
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
Task 1 (Standard, TDD): SDK.Testing csproj bakes _RadKitSdkTestingRevitYear into a packed build/RadKit.Revit.SDK.Testing.props (as the SDK does); the targets gain RadKitCheckInRevitTestYear (after ResolveAssemblyReferences, not design-time) comparing the resolved RevitAPI NuGetPackageVersion's year. Minor calls: an error, not a warning (the title says warn, but a mismatch is always wrong, as RADKIT002/003 are errors); reuse RadKitSkipRevitApiCheck rather than a new knob; next free code RADKIT012. Test: tools/ci/Test-ConsumerModule.ps1 gains a consumer-inrevit-tests fixture and three cases (own year builds, other year RADKIT012, skip); red before (the mismatch built). Docs: compatibility.md, integration-testing.md; build-release.md bullet rewritten within budget. Task 2: validation R25/R26/R27 + format + docs; consumer harness on 2025, 2026, 2027. Review: inline against build-release.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings; headless 2091 each (R25, R27 green; R26 failed one unrelated loader test once, ModuleLoaderTests.LoadAll_DisabledGuidOnScan..., then 6/6 isolated and 2/2 full R26 runs green; captured as TASK-363, Mop-up). Format clean; strict docs build clean. Consumer harness (Test-ConsumerModule.ps1) all cases pass on 2025, 2026 and 2027 against freshly packed packages. Inline self-review against build-release.md. Drafts: TASK-363 (promoted: Mop-up, post-v1, ordinal 90395).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
An in-Revit test project whose `RadKit.Revit.SDK.Testing` package and RevitAPI reference are for different Revit years now fails its build with **RADKIT012**. Before, it built, and the runner started the RevitAPI reference's year against the package's other-year references.

## What changed
- **Baking the year.** At pack time, `RadKit.Revit.SDK.Testing` writes its Revit year into `build/RadKit.Revit.SDK.Testing.props` (`_RadKitSdkTestingRevitYear`), the props NuGet imports by name. This mirrors the SDK's year props.
- **The check.** `RadKit.Revit.SDK.Testing.targets` gains `RadKitCheckInRevitTestYear`, which runs after `ResolveAssemblyReferences` (not in design-time builds).
  - It compares the year of the `Nice3point.Revit.Api.RevitAPI` package the restore *resolved*, however it was pinned, with the package's year.
  - On a mismatch it fails with RADKIT012.
  - In-repo, no year is baked, so the check never runs.
- **Minor calls.**
  - **An error, not the warning the title suggests.** A mismatch is always wrong, as RADKIT002 and RADKIT003 (errors) are for modules.
  - **No new switch.** `RadKitSkipRevitApiCheck=true` skips it, the same knob that skips the modules' RevitAPI checks.
  - **The code.** RADKIT012 is the next free one.
- **Docs.**
  - `compatibility.md` lists RADKIT012 with SDK.Testing's codes and its skip knob.
  - `integration-testing.md` explains it.
  - `build-release.md`'s baked-props bullet now covers both packages, rewritten to stay within the rule's budget.

## Tests
`tools/ci/Test-ConsumerModule.ps1` gains a consumer in-Revit test project (`tools/ci/fixtures/consumer-inrevit-tests`), built outside the repository from the packed packages:
- It builds on its own year's RevitAPI.
- On the other year's RevitAPI it fails with exactly RADKIT012.
- `RadKitSkipRevitApiCheck=true` skips the check.

The RADKIT012 case was red before the change: the mismatched project built.
<!-- SECTION:FINAL_SUMMARY:END -->
