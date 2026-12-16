---
id: TASK-281
title: >-
  Dev deploy list: trailing-dot alias and same-name collisions in
  RemoveStaleAddinFiles
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T13:27:28Z'
updated_date: '2026-12-16T15:29:50Z'
labels:
  - bug
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: bug
ordinal: 94400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-117 (Pass 1, out of scope). (1) RemoveStaleAddinFiles' bare-name test ('%(Identity)' == '%(Filename)%(Extension)', Core csproj) may accept a trailing-dot or space alias as TASK-117's Bootstrap filter did (Windows resolves 'RadKit.addin.' to RadKit.addin); unverified, depends on MSBuild's Extension split. (2) The dev deploy may overwrite another add-in's same-named dependency in the shared Addins\{year}, then list it, so a later delete (dev deploy, or since TASK-117 the Bootstrap on a dev-deploy install) removes it. Dev installs only: the bundle's install folder is RAD·kit's alone.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RemoveStaleAddinFiles never deletes through a trailing-dot, trailing-space or 8.3 alias (tested)
- [x] #2 A file the dev deploy overwrote that it did not place first is not listed as RAD·kit's, or the hazard is documented in module-csproj/installation docs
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
Task 1 (Standard, TDD): move RemoveStaleAddinFiles unchanged into RadKit.Revit.Core.DeployList.targets (RadKitAddinsDir property, same default); DeployListTests runs it via dotnet msbuild on a scratch folder, red first on an alias; then a plain-name regex. Task 2 (Trivial): document the same-name clash in docs/installation.md (AC#2's documentation route). Task 3: validation, R25/R26/R27, format, docs; the real dev deploy lists unchanged. Review: inline against build.md and build-release.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red: the old condition deleted RadKit.addin through its 8.3 name RADKIT~1.ADD (this volume makes 8.3 names). My first alias list included a trailing space, which ReadLinesFromFile trims to the real name; I removed it and re-ran red against the old condition. Verified: R25/R26/R27 0 warnings, 2145/2145; format 0; docs no issues; the dev deploy lists for 2025-2027 are byte-identical before and after (15 names). Inline review: Core csproj only imports the moved target; the bundle (pack-bundle.ps1) does not use it; no PackageReference or SDK build file touched. Found: TASK-374. Learning capture: nothing to record (the target's comment and the test's message carry it).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-10T13:33:35Z

---

Triage (TASK-117 wrap-up, Claude): dev installs only (the bundle's folder is RAD·kit's alone, and the Bootstrap now matches real entries), so post-v1 in Mop-up; ordinal in the 1.1 band.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The dev deploy's stale-file sweep (`RemoveStaleAddinFiles`, TASK-112) no longer deletes through an alias, and the same-name clash it cannot see is documented.

## The hazard, shown
The sweep deletes names from `RadKit.deployed-files.txt` that Core no longer produces, in the Addins folder every add-in shares. It took a listed name as a bare file name when `'%(Identity)' == '%(Filename)%(Extension)'`. An 8.3 short name passes that test.

On this machine's volume, which makes 8.3 names, a list holding `RADKIT~1.ADD` deleted `RadKit.addin`. Windows resolved the alias to the real file.

A trailing space is not an alias: `ReadLinesFromFile` trims each line, so `RadKit.addin ` is read as the name itself.

## Change
- The target moves, unchanged, from Core's csproj to `src/RadKit.Revit.Core/RadKit.Revit.Core.DeployList.targets`, imported by Core. The Addins folder is the `RadKitAddinsDir` property, which defaults to the same path as before. A test can then run the target against a scratch folder.
- A listed name is deleted only if it is a plain name of a kind the deploy places: `^[A-Za-z0-9][A-Za-z0-9._+-]*\.(dll|json|addin)\z`, case-insensitive. That rules out `~`, a trailing dot and any path.
- `docs/installation.md`:
  - states the rule;
  - states the clash it cannot see: another add-in's file directly in `Addins\{year}` with the same name as one of Core's is overwritten, listed, and later deleted. This affects dev deploys only, and the remedy is a subfolder (AC#2's documentation route).

## Tests
- `DeployListTests` runs the target through `dotnet msbuild` on a scratch project:
  - `TheSweep_DeletesAFileTheDeployNoLongerPlaces`: the sweep still works, and other add-ins' files are untouched.
  - `TheSweep_NeverDeletesThroughAnAlias`: red with the old condition, which deleted `RadKit.addin` through its 8.3 name; green with the new one.
- R25, R26 and R27: 0 warnings, 2145/2145. Format and docs strict build pass.
- The real dev deploys in that verification left each year's `Addins\{year}\RadKit.deployed-files.txt` byte-identical (15 names).

## Found and filed
- TASK-374 (Bug Fixes, must-v1, high): parallel module loads in the headless suite corrupt `CommandRegistry`'s process-wide dictionaries. Seen in PR #77's CI.
<!-- SECTION:FINAL_SUMMARY:END -->
