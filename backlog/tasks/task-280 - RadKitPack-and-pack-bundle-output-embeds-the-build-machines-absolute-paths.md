---
id: TASK-280
title: RadKitPack and pack-bundle output embeds the build machine's absolute paths
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T12:33:32Z'
updated_date: '2026-12-11T14:20:39Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
ordinal: 33490
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-123. A module zip from -t:RadKitPack (and the Core bundle from tools/pack-bundle.ps1) carries the author's absolute build paths: the DLL's debug directory names the obj\...\{name}.pdb path, and the PDB's SourceLink map keys the local source root (C:\Users\<user>\...) and names the source repository and commit. Anyone who publishes a module release built on their own machine, or on a self-hosted runner under a user profile, publishes their user name and folder layout. -p:ContinuousIntegrationBuild=true on the outer build does not help, because RadKitPack runs each year's build as its own dotnet process, so global properties stop at the outer build; and an incremental build keeps a DLL compiled with the old path. For TASK-123's public test assets the workaround was DebugType=none and DebugSymbols=false as environment variables after a clean. Fix to consider: deterministic source paths (PathMap / DeterministicSourcePaths) set inside the SDK's build props for Release packs, forwarded into the per-year builds, plus a pack-time scan that fails on an absolute path under a user profile. Check the template's release.yml too.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module zip from -t:RadKitPack (every year) and the Core bundle from tools/pack-bundle.ps1 contain no absolute path of the build machine: no user-profile path in any DLL, PDB or JSON (checked by a test or a pack-time scan that fails the pack and names the file)
- [x] #2 The fix reaches RadKitPack's per-year child builds (they run as separate dotnet processes, so outer -p: globals do not) and an incremental build cannot keep a DLL compiled before it; the template's release.yml output is covered too
- [x] #3 Debugging still works for an author: their own Debug/deploy builds keep usable PDBs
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
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s103, branch fix/task-280-deterministic-packs.

**Measured at planning:**
- AlphaModule's 2026 zip held the user-profile path in `AlphaModule.dll` (the CodeView PDB path) and in `AlphaModule.pdb` (the SourceLink map's key).
- `-p:ContinuousIntegrationBuild=true` cleans both inside git.
- Outside git, a library still names its PDB at the local `obj` path, because there is no source root to map.

**Task 1:** Deterministic module packs in the SDK targets
**Complexity:** Complex
**Skills:** None (MSBuild)
**Description:**
- **`RadKit.Revit.SDK.targets`, when `RadKitModule` and `RadKitPackModule` are both true:**
  - `ContinuousIntegrationBuild` and `DeterministicSourcePaths`;
  - a `PathMap` entry for the project folder (`/_/{project}/`), appended so a git source root still wins.
  - These sit in the targets, not the props: `RadKitPackModule` may come from the csproj.
- **`RadKitPack`'s child builds** get `--no-incremental`.
- **A new inline task, `RadKitFindMachinePaths`, gives RADKIT011:** it fails the pack, naming every file that holds the project folder or `%USERPROFILE%` (as written, with forward slashes, JSON-escaped, or as UTF-16).
- **Rules:** build-release.md (module build plumbing; prove the deploy is byte-identical on every year).
**Acceptance Criteria:**
- `RadKitPack` zips carry mapped (`/_/`) PDB paths and PDB documents, in git and outside it (the template harness).
- A forced non-deterministic pack fails with RADKIT011, naming the files.
- Deploy output is byte-identical to master's on every year.

**Task 2:** The bundle
**Complexity:** Standard
**Description:**
- `pack-bundle.ps1` builds with `-p:ContinuousIntegrationBuild=true --no-incremental`.
- It checks that each `RadKit.*.dll`'s CodeView path starts with `/_/`, and that no payload file holds the repository folder or `%USERPROFILE%`.
**Acceptance Criteria:**
- The bundle passes on every year.
- `-SkipBuild` over an ordinary build fails, naming the files.

**Task 3:** Exact checks in the harnesses
**Complexity:** Standard
**Description:**
- `tools/ci/MachinePaths.ps1` reads each zip's DLL CodeView paths and PDB documents. A portable PDB stores document names split, so a text scan cannot prove a PDB clean.
- **`Test-ModulePack.ps1`:** every year's zip, a RADKIT011 case, and a pack after a leaky build.
- **`Test-ModuleTemplate.ps1`:** the generated repositories' `ci.yml` and `release.yml` zips, built outside git.

**Task 4:** Docs and the rule
**Complexity:** Trivial
**Description:**
- `compatibility.md` (the RADKIT011 row, the CI paragraph) and `module-csproj.md` (the RADKIT011 bullet).
- `build-release.md`: two bullets.
- History: one entry.

**Task 5:** Validation
- Standard verification on every year.
- The bundle on every year.
- `Test-ModulePack.ps1` and `Test-ModuleTemplate.ps1` (every year).
- No Revit smoke: build output only, and the deploy is byte-identical.

**Task 6:** End-of-plan review. The plan has a Complex task, so Pass 1 is the `Radberi-ProductionReadiness` agent.

**Task 7:** Learning capture: the rule bullets and the history entry above.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

A module zip from `RadKitPack` and the Core bundle from `pack-bundle.ps1` no longer carry the build machine's paths.

Before this change, AlphaModule's 2026 zip held the user-profile path in two places:
- the DLL's CodeView entry (`obj\…\AlphaModule.pdb`);
- the PDB's SourceLink map, keyed by the local git root.

Publishing a module built on an author's machine therefore published their user name and folder layout.

## Changes

- **`RadKit.Revit.SDK.targets` (packs only):**
  - When `RadKitPackModule` is true, `ContinuousIntegrationBuild` and `DeterministicSourcePaths` are switched on. The git root maps to `/_/`.
  - The project folder also gets its own `PathMap` entry, which covers a module outside git. It is appended, so inside git the source root still wins. `,` and `=` in it are doubled, as `/pathmap` requires; without that the build fails with CS8101.
  - This is set in the targets because `RadKitPackModule` may come from the csproj.
- **`RadKitPack`:** each year's child build runs `--no-incremental -p:ContinuousIntegrationBuild=true`. The flag is a global property, so it also reaches the module's helper ProjectReferences.
- **RADKIT011:** a new inline task, `RadKitFindMachinePaths`, fails the pack and names every payload file that holds one of these roots:
  - the project folder or its `obj` folder;
  - `%USERPROFILE%` or `$HOME`.

  A root only counts when a separator follows it. It is matched as written, with forward slashes, and JSON-escaped, in UTF-8 and in UTF-16, ignoring ASCII case.
- **`pack-bundle.ps1`:** builds with the same deterministic switches. It checks that each `RadKit.*.dll` names its PDB under `/_/`, and that no payload file holds the repository folder or the user profile.
- **`tools/ci/MachinePaths.ps1` (new):** reads each zip's metadata exactly. That means the CodeView path of each DLL the zip ships a PDB for, and every document name in each portable PDB. A portable PDB stores document names split into parts, so a text scan cannot prove it clean.
- **`Test-ModulePack.ps1`:** checks every year's zip, plus three new legs:
  - a RADKIT011 case;
  - a pack after a leaky build;
  - a module in a folder named with `,` and `=` that has a helper project.

  It fails if either of the first two review fixes is taken out.
- **`Test-ModuleTemplate.ps1`:** checks the generated repositories' `ci.yml` and `release.yml` zips, which are built outside git.
- **Docs:** RADKIT011 in `compatibility.md` and `module-csproj.md`; two bullets in `build-release.md`; an entry in the build-release history.
- **`.gitignore`:** ignores a leftover copy from the harness.

Debug and deploy builds are unchanged: AlphaModule's deploy output is byte-identical with master's targets on 2025, 2026 and 2027. The exception is a project file that itself sets `RadKitPackModule=true`; `module-csproj.md` says so.

## Review

**Production Readiness Pass 1** found three Important issues, all fixed:
- a `,` or `=` in the folder broke every pack;
- helper projects were not made deterministic;
- a root matched as a bare prefix (`Admin` against `Administrator`).

It also raised minor points, which were fixed: `/_N/` NuGet roots, Windows PDBs, UTF-8 copies of non-ASCII roots, the `obj` and `HOME` roots, and some wording. The re-review confirmed every fix.

**Pass 2** applied:
- one build helper in the harness;
- local functions in the inline task;
- "edit both together" cross-references between the two scans;
- a dead `catch` removed.

## Found by CI

The first CI run (PR #155) failed three ways. Each is fixed or filed:

- **Personal-data scan:** it flagged my comment examples written as real-looking profile paths. They now use the stand-ins the scan exempts (`user` against `username`). The branch is one squashed commit, because the scan reads every commit in the range.
- **`Test-ConsumerModule.ps1`, all three years:** it builds outside git with `BaseIntermediateOutputPath` elsewhere, so the module's own PDB path was not mapped, and RADKIT011's `obj` root caught it.
  - The pack now also maps the `obj` base folder.
  - The harness's prebuilt helper is built with `-p:ContinuousIntegrationBuild=true` and a `PathMap`, which is what `module-csproj.md` now asks of a dependency built outside git.
  - `build-release.md` now names this harness, since the standard verification doesn't run it.
- **2027 headless:** two unrelated failures in tests this branch does not touch.
  - `StagingLockTests` is the known flake, TASK-266.
  - `ModuleLoaderTests.LoadAll_DisabledGuidOnScan_…` is new: filed as TASK-320, in Bug Fixes beside TASK-266.

## Drafts

- **DRAFT-002 → TASK-318:** an opt-out for RADKIT011 when a third-party file holds a path under a profile with the same name. This is new public surface, so it is the owner's call. Promoted to Ideas (post-v1, 93400).
- **DRAFT-002 (second) → TASK-320:** the 2027 flake above. Promoted to Bug Fixes (should-v1, bug, 33596).
- **DRAFT-003 → TASK-319:** RadKitPack's Exec passes the project path through cmd, so a `%` in it is expanded. This was there before this change. Promoted to Mop-up (should-v1 bug, 33575).

## Tests

- **Standard verification, every year:** 0 warnings, 1705/1705 headless tests, format check clean.
- **Bundle, every year:** passes, including "no file names this machine's folders". `-SkipBuild` over an ordinary build fails and names the files.
- **`Test-ModulePack.ps1`:** every leg passes.
- **`Test-ConsumerModule.ps1`:** every case passes on 2025, 2026 and 2027, including a private dependency.
- **`Test-ModuleTemplate.ps1`:** run on every year. It packs the SDK from this commit at a unique prerelease into a private feed and NUGET_PACKAGES, so it covers the PackageReference consumer.
- **Revit smoke:** not needed. Only build output changes, and the deploy output is byte-identical.
<!-- SECTION:FINAL_SUMMARY:END -->
