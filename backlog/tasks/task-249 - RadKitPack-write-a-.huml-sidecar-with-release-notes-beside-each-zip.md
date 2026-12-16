---
id: TASK-249
title: 'RadKitPack: write a .huml sidecar with release-notes beside each zip'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T14:11:14Z'
updated_date: '2026-12-16T18:02:51Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 92300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deferred from TASK-182 AC#5 (optional). RadKitPack writes {id}-{version}-revit{year}.zip; sources read release notes from a sidecar (see UpdateCheckText.NotesBlock and the path/GitHub source readers). Add an optional knob (e.g. RadKitPackReleaseNotes or a notes file) so the target writes the matching .huml beside each zip. Not needed for v1: authors can write the sidecar by hand.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 With RadKitPackReleaseNotes naming a text file, each year's pack writes {id}-{version}-revit{year}.huml beside its zip, holding release-notes and module.huml's guid, id, version, min-core-version and min-/max-revit-version
- [x] #2 The path source reads the sidecar back: the catalogue entry has the notes (quotes, backslashes, tabs, new lines and non-ASCII kept) and the GUID (headless test over the real target and FileSystemSource)
- [x] #3 Without the knob nothing is written and no existing sidecar is touched; a knob naming a missing file fails the pack with RADKIT013
- [x] #4 The knob reaches each year's build when passed to RadKitPack with -p: (Test-ModulePack.ps1)
- [x] #5 Deploy output is byte-identical to master's on every year, and Test-ConsumerModule.ps1 passes on every year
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
Task 1 (Complex): RadKitReadModuleManifest also outputs guid and min-core-version; new inline task RadKitWritePackSidecar writes the sidecar (one escaped double-quoted release-notes string, avoiding HUML multi-line pitfalls); _RadKitWritePackSidecar runs after RadKitPackModuleZip when the knob is set; RadKitPack hands the knob to each year via EnvironmentVariables; RADKIT013 for a missing notes file. Tests: headless PackSidecarTests (dotnet msbuild on a bare project, read back through FileSystemSource), red first; Test-ModulePack.ps1 end-to-end check. Docs: targets header, module-csproj.md, module-publishing.md, build-release.md code list. Task 2: verification on three years, byte-identical deploy proof and consumer test per year. Review: ProductionReadiness Pass 1 (Complex). Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: headless R25/R26/R27 2181/2181, zero warnings; format and docs clean. Test-ModulePack.ps1 13/13 PASS. Deploy output (AlphaModule, RadKitModulesDir) byte-identical to master's targets on 2025/2026/2027 at one commit. Test-ConsumerModule.ps1 20/20 PASS per year against locally packed SDKs. Review: ProductionReadiness Pass 1 - two Important (zip left without sidecar on a failed pack; a folder as the knob crashed the task) and four Minor (csproj value beating -p: in the year builds; docs said 'copied as they are'; quote the -p: example; tests named beyond what they proved) all fixed. Not done: naming the SDK release in the docs (not numbered yet). Out of scope: DRAFT-2 (manifest regex ignores HUML escapes) archived: every field it reads is a file-name-safe id, a SemVer, a GUID or digits in any manifest Core accepts, so no escape can occur. Learning capture: nothing beyond the build-release.md code list.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
`RadKitPack` can write the release-notes sidecar a `path` source reads, so authors no longer write it by hand.

## Change
- **New optional knob `RadKitPackReleaseNotes`**: a UTF-8 text file, relative to the project folder.
  - When it's set, each year's pack writes `{id}-{version}-revit{year}.huml` beside its zip.
  - The sidecar holds the notes plus `module.huml`'s `guid`, `id`, `version`, `min-core-version` and `min-/max-revit-version`.
  - `RadKitReadModuleManifest` now also outputs the guid and min-core-version.
- **New inline task `RadKitWritePackSidecar`** writes the notes as one double-quoted HUML string with escapes, not a `"""` block, so no tab, trailing space or `"""` in them can break the file.
  - Line endings become `\n`, and trailing white space is trimmed.
  - A control character HUML can't escape is dropped.
- **RADKIT013**: the knob names no file (nothing there, or a folder). It's checked before `RadKitPack` starts any year and before each year's zip, so a failed pack never leaves a zip without its sidecar. An unreadable file is the same error, not a task crash.
- **Each year gets `RadKitPack`'s resolved path** through the environment, under an internal name that wins over the project's own value. So a `-p:` given to `RadKitPack` reaches the years even when the csproj sets the knob too.
- Without the knob nothing is written, and a hand-written sidecar is never touched.
- **Docs:** `compatibility.md` (the knob, RADKIT013, `RadKitPack`'s row and the test note), `module-csproj.md`, `module-publishing.md`, the targets' header and `build-release.md`'s code list.

## Tests
- **New `PackSidecarTests` (headless, 6).** Each runs the real target with `dotnet msbuild` on a bare project that imports only the SDK's targets.
  - The sidecar reads back through `FileSystemSource` with the notes intact: quotes, backslashes, tab, `\b\f\v`, non-ASCII, and a dropped control character. The GUID and compatibility fields come through, or are absent when `module.huml` has none.
  - Without the knob, nothing is written.
  - A missing file is RADKIT013, and it stops a year's pack before its zip.
  - A folder is RADKIT013, not a crash.
  - The first four tests failed before the target existed. The folder and zip-order tests came with the review fixes.
- **`Test-ModulePack.ps1`:** the knob passed with `-p:` to `RadKitPack`, from a folder with a comma and an ampersand, reaches the year's build.
<!-- SECTION:FINAL_SUMMARY:END -->
