---
id: TASK-112
title: >-
  Dev deploy leaves orphaned files: mirror the module deploy folder; clean or
  document Core's Addins\{year} deploy
status: Done
assignee:
  - '@claude'
created_date: '2026-07-04T21:27:00Z'
updated_date: '2026-12-09T07:44:35Z'
labels:
  - dx
  - build
  - route-to-v1
  - should-v1
milestone: m-13
dependencies:
  - TASK-126
priority: medium
type: bug
ordinal: 22500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: both deploy targets only ever add files: RadKitDeployModule (src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets:59-76) and DeployAddin (src/RadKit.Revit.Core/RadKit.Revit.Core.csproj:120-133). A stale DLL keeps resolving after its dependency is removed, which is how the missing-Wpf.Ui bug stayed hidden (TASK-093). Once TASK-126 deploys private dependencies, a removed or renamed dependency will linger in the module folder and hide a missing-runtime bug that a fresh machine would hit, which the template's inner loop (V1-21, V1-24) must not do. Mirroring the module folder is safe: it belongs to the module, it is unlocked during a session (modules load from shadow copies) and by convention it holds no data (module data lives under %APPDATA%\RadKit\Revit\Data\{module-id}, docs/conventions/core-config.md:44-46). Core's Addins\{year} folder is shared with other add-ins and locked while Revit runs, so it needs an owned-file list, a clean script or a documented manual step.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 After RadKitDeployModule, the module deploy folder holds exactly the module assembly, its pdb, module.huml, icons and (with TASK-126) its private dependencies; files from earlier builds that are no longer produced are deleted.
- [x] #2 A Core dev deploy cannot leave a no-longer-produced RAD·kit file in Addins\{year}: the mechanism (owned-file list, tools/clean-deploy.ps1 or a documented manual step) is chosen and recorded, and other add-ins' files are never touched.
- [x] #3 For an unchanged module, deploy output is byte-identical before and after the change on every supported Revit year (.claude/rules/build.md, "Changing these files").
- [x] #4 No new MSBuild property is added, or any that is added lands before 1.0.0 and is listed in the V1-27 frozen-surface document.
- [x] #5 docs/conventions/module-csproj.md states that a module must not write files beside its DLL (use the data directory), because the deploy mirror deletes files it did not produce.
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
1. RadKitDeployModule mirrors the module folder: after the copy, delete files under Modules\{AssemblyName} that are not in @(RadKitModulePayload). Guarded against an empty AssemblyName. Private items only, no new property (AC#4).
2. Core DeployAddin keeps an owned-file list, Addins\{year}\RadKit.deployed-files.txt (minor call, recorded). Each deploy deletes only listed names it no longer produces, so other add-ins' files are never touched. A delete that fails (Revit running) stays listed and is retried.
3. Docs: module-csproj.md (don't write beside the DLL; data dir) and installation.md (the owned list).
4. Proof: deploy output byte-identical to master's targets for an unchanged module on 2025/2026/2027; stale files removed (module and Core); standard verification.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude).

Pre-check: no Core code writes inside a module folder at run time (grep of every write in Core: updates move whole folders, data lives in Data\{id}). So mirroring is safe.

AC#1: RadKitDeployModule deletes every file under Modules\{AssemblyName} that is not in @(RadKitModulePayload), logging each, guarded against an empty AssemblyName.
- Planted stale files (root, icons, runtimes) were removed; a sibling module's folder and the modules root were untouched.
- A throwaway module with Microsoft.Data.Sqlite (nested runtimes\{rid}\native assets plus deps.json): a rebuild removes nothing; dropping the package removes all 9 dependency files.
- Empty runtimes\ folders remain: they hold nothing to resolve, and MSBuild has no simple empty-folder test. Documented.

AC#2 (minor call: an owned-file list): DeployAddin's new follow-on target RemoveStaleAddinFiles keeps Addins\{year}\RadKit.deployed-files.txt.
- Only listed names that Core no longer produces are deleted; a listed name that is not a bare file name (..\x) is ignored.
- A failed delete (file locked) warns and stays listed, so the next deploy retries it.
- Scenarios run against a fake AppData: another add-in's files untouched; listed dropped file removed; ..\ path ignored; missing name dropped quietly; locked file kept, then removed after release.

AC#3: deploy output byte-identical to master's targets for Alpha and Beta on 2025, 2026 and 2027, same HEAD (SHA-256 manifests, 18 files per year). Package-consumer check: SDK packed as 2026.9.9.9-t112.1 with an isolated NUGET_PACKAGES; a module taking it as a PackageReference deploys its private dependency, keeps it on rebuild, and loses it when dropped.

AC#4: no new MSBuild property (only _-prefixed private items and properties).

AC#5: module-csproj.md (deploy mirrors; never write beside your DLL; use the data directory); installation.md explains the owned list.

Learning capture: one clause in loader.md (never write into a module folder at run time), with history. Verification: standard R25/R26/R27 759/759, 0 warnings, format clean; the bundle tier passed. On this machine the real dev folders had nothing to remove; the real Addins lists started with 15 names per year.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:49Z

---

P0b backlog rewrite (2026-12 audit): update (typed bug; freeze-gate item via AC#4), m-7 -> m-13. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The dev deploy can no longer leave a dropped file behind to hide a missing-runtime bug.
- **Modules:** RadKitDeployModule mirrors the payload, deleting any other file in Modules\{AssemblyName} and logging each one.
- **Core:** Addins\{year} is shared with other add-ins, so it keeps an owned-file list (RadKit.deployed-files.txt). It deletes only listed files Core no longer produces, never another add-in's, and retries a file Revit holds on the next deploy.
- Deploy output is byte-identical to master's for unchanged modules on all three years, and the package-consumer path was checked.
- No new MSBuild property. Docs: module-csproj.md (never write beside your DLL) and installation.md.
<!-- SECTION:FINAL_SUMMARY:END -->
