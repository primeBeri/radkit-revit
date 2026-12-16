---
id: TASK-321
title: >-
  Core releases publish a years marker asset, so a GitHub check knows a bundle's
  years without downloading it
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T13:42:44Z'
updated_date: '2026-12-16T20:30:30Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 93410
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-245 (Production Readiness design challenge). A Core bundle's name carries no years. TASK-245 reads them from the zip for a path source, and for GitHub remembers a staging refusal (core.unsupported-versions), so each release that drops a year costs every GitHub user of that year one full download and one Failed Core row. A separate asset in the same release that does not end in .zip (e.g. RADkit.bundle-{version}.years, listing the years) is ignored by older Cores and read by newer ones from the asset list they already fetch. Needs pack-bundle.ps1 and release.yml to publish it, and GitHubReleasesSource to read it. Avoid SemVer build metadata in the bundle name: GitHub may rename '+', which would hide the bundle from older Cores.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 pack-bundle.ps1 writes a years marker, RADkit.bundle-{version}-revit{years}.years, beside the bundle zip, and release.yml uploads and publishes it in the same release
- [x] #2 GitHubReleasesSource gives a bundle the years of the marker of the same version in its own release; with no marker the years stay unknown, as before
- [x] #3 A check leaves out a GitHub bundle whose marker lacks the running year, with no download; older Cores ignore the marker (not a .zip)
<!-- AC:END -->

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
Self-approved (standing delegation). Design call: the years are in the marker's name, not its content, so the check reads them from the releases listing it already fetched (GitHub allows 60 requests an hour; a content read would cost one per release). The marker is no .zip, so older Cores' bundle and unrecognised-zip rules pass over it. Standard, two tasks: (1) CoreBundleAssetName.YearsMarkerName/TryParseYearsMarker + GitHubReleasesSource reads it, TDD in CoreBundleAssetNameTests and GitHubReleasesSourceTests; (2) pack-bundle.ps1 writes it, release.yml uploads and publishes it (pinned by a text test), compatibility.md's frozen asset-name table. Verify R25/R26/R27, format, docs; bundle tier (pack-bundle.ps1). Inline review against updater-sources.md, updater-core.md, build-release.md.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: headless R25/R26/R27 2219/2219 before the rebase onto #92, zero warnings; format and docs clean; after the rebase R26 2222/2222 (floor 2222, both PRs' tests). Bundle tier: tools/pack-bundle.ps1 passed every payload check and wrote RADkit.bundle-0.9.1-revit2025-2026-2027.years (content: the years) beside RADkit.bundle-0.9.1.zip. release.yml cannot run here (disabled; decision-021); its change is pinned by a text test. Inline review against updater-sources.md (one request per check, a malformed marker skipped without failing the listing), updater-core.md, build-release.md (order: guard, CI, pack, tag+release at the checked SHA, NuGet last). Accepted edge: a marker that wrongly claims the running year is refused at staging but, its years being known, not dropped by core.unsupported-versions; only a broken pack makes one, and known years overriding the record is deliberate (a corrected bundle of the same version is offered). Found while waiting on PR #92: TASK-377 (flaky download-timing test, Bug Fixes Low), filed on this branch. Learning capture: nothing to record (compatibility.md's frozen table and the tests carry the rule).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A Core bundle's name carries no Revit years. A GitHub check therefore offered every newer bundle. A user whose year a release dropped downloaded the whole bundle, only to have staging refuse it, and saw one Failed Core row. After that the refusal was remembered. Releases now publish a years marker beside the bundle, and the check reads the years from its name.

## Change
- **The marker name:** `RADkit.bundle-{version}-revit{year}-{year}….years`, years ascending.
  - `CoreBundleAssetName.YearsMarkerName`/`TryParseYearsMarker` build and parse it.
  - It rejects a name with no year, with a year that isn't four digits, or with any other extension.
  - The years are in the name, not the content. The check reads them from the releases listing it already fetches, with no extra request, out of GitHub's 60 an hour.
- **`GitHubReleasesSource`** gives a bundle the years of the marker of the same version in its own release. A release with no marker leaves the years unknown, as before: the bundle is offered, then refused at staging and remembered.
- **Older Cores ignore the marker.** It is no `.zip`, so it matches neither their bundle rule nor their unrecognised-zip log line. This is pinned by a test.
- **`pack-bundle.ps1`** writes the marker beside the zip, for the years it packed.
- **`release.yml`** uploads it with the bundle, and `gh release create` publishes both together. If the marker for the version is missing, nothing is tagged or published.
- **`compatibility.md`:** the frozen asset-name table gains the marker.

## Tests
Red first; +15 tests.
- `CoreBundleAssetNameTests`:
  - valid and invalid marker names, and a round trip;
  - the marker is no bundle, no module asset and no unrecognised zip;
  - a text test that `pack-bundle.ps1` writes the marker and `release.yml` publishes it.
- `GitHubReleasesSourceTests`:
  - a marker gives its bundle's years;
  - no marker, or a marker for another version, leaves them unknown;
  - a check running on a year the marker lacks offers no Core, with one request.
<!-- SECTION:FINAL_SUMMARY:END -->
