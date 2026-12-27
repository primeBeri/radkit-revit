---
id: TASK-091
title: >-
  IModuleSource + GitHubReleasesSource + FileSystemSource with per-year
  catalogue filtering (UP-02)
status: Done
assignee: []
created_date: 2026-07-02 21:25
updated_date: '2026-11-08T13:17:00Z'
labels:
  - route-to-v1
milestone: m-4
dependencies:
  - TASK-083
  - TASK-078
  - TASK-079
references:
  - plans/route-to-v1/04-update-mechanism.md
  - docs/decisions/2026-07-05-update-sources-model.md
priority: high
ordinal: 89000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The entire download/source layer is 0% built (no HttpClient anywhere in the repo). Implement the seam per the TASK-083 design: IModuleSource (ListAvailableAsync → catalogue entries {guid, id, version, revitYear, notes, assetRef}; DownloadAsync → Stream), with GitHubReleasesSource (releases API, asset selection by {id}-{version}-revit{year}.zip naming, notes from release body, cached checks for rate limits) and FileSystemSource (local/UNC dir of HUML sidecar + ZIP pairs per the design spec). Catalogue filtering: running Revit year, min/max-revit-version, min-core-version (uses TASK-078's compare helper). Keep parsing/filtering/version-compare logic Revit-free and headless-tested per the house wall pattern; network failures must never break Revit startup.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IModuleSource is implemented with the two sources; the sources:: config schema from the design spike is parsed and validated
- [x] #2 Catalogue entries are filtered by running year and compatibility fields before being surfaced
- [x] #3 Asset-name parsing, version comparison and filtering are Revit-free with headless tests (malformed names, missing years, pre-release tags)
- [x] #4 All network/IO failures degrade to a logged warning — never a startup failure or UI block
- [x] #5 A FileSystemSource against a local folder enumerates and downloads in a manual end-to-end check (GitHub live leg split to TASK-123 — repo private, user decision 2026-11-08)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Delivered: Updates/ layer (IModuleSource, GitHubReleasesSource with ETag/304 cache + HttpMessageHandler test seam, FileSystemSource with optional HUML sidecar, UpdateAssetName right-anchored parser, CatalogueFilter pure reduction, UpdateCatalogue aggregator with per-source failure isolation); config surface sources:: + check-for-updates + store-url deprecation (UpdateSourceConfig soft-skip validation, env expansion for path locations, new generated defaults); 38 new headless tests, suite 407/407. Rules: updater.md source-layer section, huml.md RV1-F HUML surfaces section; docs/conventions/core-config.md schema updated. AC#5 half-done: FileSystemSource E2E genuinely covered by tests against a real local folder; the GitHub half is blocked on a public radkit release existing (repo is private; unauth API = 404) — queued as doc-006 item N1 for the batched manual session. AC#5 stays unchecked until then.

2026-11-08: file-source leg verified live in doc-006 S1/S3/S4 (2026-07-15) and R1/R2 (2026-11-08) against C:\Temp\RadKitStore. GitHub live E2E split to TASK-123 (blocked: primeBeri/radkit-revit is private → 404 unauthenticated); GitHubReleasesSource remains pinned headless (canned responses incl. ETag/304).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: RV1-C delivery
created: 2026-07-04 16:41
---
RV1-C landed the version primitives this task needs: `RadKit.Revit.Core.Versioning.SemVersion` (full SemVer 2.0 precedence incl. prerelease tags, build metadata ignored, lenient short forms) and `CoreVersionInfo.Current` (installed Core version). Use SemVersion for catalogue/module version comparisons ("is remote newer?") — do not reach for System.Version (cannot rank prerelease tags) and do not add a second parser. Note ModuleManifest.Version is still a raw string today; parse it with SemVersion.TryParse at the comparison site.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
IModuleSource layer (UP-02): GitHubReleasesSource (asset-filename versioning, ETag/304 cache against the 60/h limit) and FileSystemSource (optional sidecars), a sources:: config schema with soft-skip validation, CatalogueFilter.Reduce (year → compatibility → highest SemVer per id, pure) and UpdateCatalogue.GatherAsync as the single failure-isolation point. All Revit-free and headless-tested. File source verified live through the RV1-F smoke rounds; the live GitHub check is deferred to TASK-123 until a public release exists.
<!-- SECTION:FINAL_SUMMARY:END -->
