---
id: TASK-182
title: '`RadKitPackModule`: one command produces per-year module zips'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:21Z'
updated_date: '2026-12-09T15:25:22Z'
labels:
  - must-v1
milestone: m-13
dependencies:
  - TASK-181
  - TASK-126
  - TASK-155
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: feature
ordinal: 30400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-18 and V1-21: an author has no single command that produces the per-year zips that path and GitHub sources install, named from `module.huml` and holding the module's private dependencies.

- **Tier (after decisions):** must-v1 · V1-18, V1-21 · Size M · Phase P1-P2 · Owner legs: AC#4's manual leg
- **Depends on:** N-25, TASK-126; TASK-112 if it has landed (D-21); N-63, the 2027 build axis that the revit2027 zip needs
- **Decisions applied:** decision-004 (a revit2027 zip; AC#4 on three years)
- **Source:** 06 §3 N-37 (04 T-13, DS-11, R9; 02 G-14; 05 P-01, A-03)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One command (an SDK-package MSBuild target, or a template script) produces `{id}-{version}-revit2025.zip`, `{id}-{version}-revit2026.zip` and `{id}-{version}-revit2027.zip`, reading `{id}` and `{version}` from `module.huml`, not from the AssemblyName
- [x] #2 Each zip holds `module.huml`, the assembly, the icons, `.deps.json` and the private dependencies (TASK-126), and none of the assemblies the ALC delegates to Core
- [x] #3 Packing fails if the assembly references a RevitAPI major other than the year minus 2000, the same check as `pack-bundle.ps1:89-107`
- [x] #4 The zips parse with `UpdateAssetName` and install through a path source on 2025, 2026 and 2027
- [ ] #5 Optional: a `.huml` sidecar carrying `release-notes` is written beside each zip
- [x] #6 New MSBuild properties are documented in `module-csproj.md` and listed in TASK-131's document
- [ ] #7 AlphaModule is packed with it, and those per-year zips are the default GitHub-channel RC module in the public test repository (D-15)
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
TASK-182 plan (Radberi-PlanWrite; approved under the owner's overnight delegation, 2026-12-09)

> Execution: Radberi-PlanExecute. Worktree RadKit-s31, branch feat/task-182-pack-module.

Design: the zip comes from the same item set deploy mirrors, @(RadKitModulePayload), so the two cannot disagree (TASK-126). Two SDK targets:
- RadKitPackModuleZip (one year): runs after Build when RadKitPackModule=true. Reads id, version from module.huml (top-level scalars; an inline RoslynCodeTaskFactory task, no new package). Copies the payload into obj\{year}\radkit-pack\, checks every payload DLL's RevitAPI AssemblyRef major == year - 2000 (RADKIT006, the pack-bundle.ps1:89-107 check; inline task over System.Reflection.Metadata), then ZipDirectory to $(RadKitPackageOutputPath){id}-{version}-revit{year}.zip.
- RadKitPack (the one command, AC#1): `dotnet build MyModule.csproj -t:RadKitPack`. For each year in RadKitPackYears (default 2025;2026;2027, minus years below the manifest's min-revit-version), Exec a separate `dotnet build -restore -c $(RadKitPackConfiguration) -p:RevitYear=Y -p:RadKitPackModule=true -p:RadKitDeployModule=false`. A separate process per year gives each year its own clean restore and evaluation (an in-proc MSBuild-task restore can read a stale nuget.g.props).
Rejected: a template script (the template is TASK-035, not built; the target ships to every module now), an in-proc <MSBuild Targets="Restore"> loop (stale import cache), a compiled task assembly (a new shipped DLL for two small tasks).

**Task 1:** SDK targets: RadKitPackModuleZip + RadKitPack, the two inline tasks, RADKIT006
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets. Knobs: RadKitPackModule, RadKitPackYears, RadKitPackConfiguration (default Release), RadKitPackageOutputPath (default $(MSBuildProjectDirectory)\bin\RadKitPackages\). Rules: build-release.md (keep RadKitDeployModule's name; prove the deploy byte-identical; build a PackageReference consumer), build.md.
**Acceptance Criteria:**
- `-t:RadKitPack` on AlphaModule writes the three zips named from module.huml, not the AssemblyName
- each zip = exactly the payload (module.huml, dll, pdb, icons, .deps.json + private deps when there are any; no Core-delegated assembly)
- a payload DLL that references another year's RevitAPI fails with RADKIT006 naming the file and both majors
- the deploy output is byte-identical to master's (build-release.md method)

**Task 2:** Tests: Test-ConsumerModule.ps1 (CI, every year) packs the consumer module and checks name, entries and UpdateAssetName parse (via a tiny pwsh regex mirror? no: a headless test parses the names from a checked fixture list); a RADKIT006 negative (a helper ProjectReference pinned to another year's RevitAPI)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Acceptance Criteria:** red first (the target absent → the script fails), then green on 2025/2026/2027 locally

**Task 3:** Docs: module-csproj.md (Packaging section, the knobs), compatibility.md (the new targets/properties are public MSBuild surface, frozen), RADKIT006 listed with 000-005
**Complexity:** Trivial

**Task 4:** AC#4 leg in Revit (Claude): pack AlphaModule at a bumped version into a path source; Update Modules installs it; the module loads at the new version. 2025 + 2026; 2027 owed (TASK-146).
**Task 5:** Validation: standard verification; bundle not affected; commit
**Task 6:** End-of-plan review: Complex task → Radberi-ProductionReadiness Pass 1 (Pass 2 if > 200 lines)
**Task 7:** Learning capture (may be empty)

Out of scope / deferred: AC#5 (optional sidecar) not done; AC#7's "default GitHub-channel RC module in the public test repository" waits for roadmap owner item #12 (the repository does not exist): AlphaModule is packed with it here, publishing it is a TASK-146 RC step.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-126 (2026-12-08): zip @(RadKitModulePayload) from the SDK target RadKitResolveModulePayload, placing each item under %(RadKitPayloadPath); do not rebuild the file list. The payload carries .deps.json only when the module has private dependencies (that keeps a dependency-free module's deploy byte-identical), so read AC#2's '.deps.json' as 'when there are private dependencies'. RADKIT005 already fails a payload with a contract assembly, which covers AC#2's 'none of the assemblies the ALC delegates to Core'. The in-Revit PrivateDependencyIntegrationTests.InstallFromZip test is the path-source pattern for AC#4. Document the packaging rule beside module-csproj.md's Dependencies section.

Direction Check (TASK-126): call RadKitResolveModulePayload after Build (DependsOnTargets=Build or AfterTargets=Build). The .deps.json item is guarded by Exists, so a pack target that runs without a build silently omits it.

2026-12-09 (Claude), implementation:
- RadKitPack (Exec one dotnet build per year) + RadKitPackModuleZip (zips @(RadKitModulePayload)); RADKIT008 (another year's RevitAPI, via an inline task reading AssemblyRefs; System.Reflection.Metadata through reflection because inline tasks compile against netstandard), RADKIT009 (no id/version), RADKIT010 (no year left). 006/007 were taken by SDK.Testing, hence 008-010.
- Tests: Test-ConsumerModule.ps1 (every CI year, packed SDK): zip name from module.huml, entries == deploy payload, a private dependency + .deps.json, RADKIT008, RADKIT009; seen red first. Test-ModulePack.ps1 (bundle job): RadKitPack on AlphaModule, 3 zips, RevitAPI 25/26/27; CI uploads them (module-packages artifact).
- Deploy output byte-identical to master's on 2025/2026/2027 (build-release.md method).
- AC#4 leg in Revit (Claude): AlphaModule 1.0.0 deployed; RadKitPack packs 1.0.1 for the year into a path source; Update Modules offers 1.0.0 → 1.0.1, installs in session, loads at 1.0.1. 2026: 5/5 PASS; 2025: 5/5 PASS (first 2025 run missed the ribbon button because the RAD·kit tab was not selected: harness, fixed; the ERR line is the owner's GammaModule, needs 2026). 2027 owed (owner's Revit 2027 open).

2026-12-09 (Claude), review:
- Production Readiness Pass 1: 0 critical, 4 important, 9 minor. Fixed: I1 output folder with , ; & ^ % (now passed through Exec's environment; a first fix with inner \" quotes broke &, caught on re-review), I2 max-revit-version honoured, I3 fixed staging folder + RADKIT009 for names UpdateAssetName would not read back (1.0.0.0, 1.0.0-rc-1, id '..'), I4 docs: each year's build receives only RevitYear. Minors M1-M6, M8 fixed; M7 (CI through the package) -> TASK-246; M9 no action. Re-review: Pass 1 closed.
- Out of scope, promoted: TASK-247 (id '..' passes ModuleManifest.Validate), TASK-248 (UpdateAssetName mis-parses '-rc-1'), both Bug Fixes, should-v1.
- Pass 2 (diff ~600 lines): all six suggestions applied (one manifest-read target, reflection resolved once, RadKitPack ordering, RevitAPIUI in the Test-ModulePack oracle, a stale comment, a rewrap). Minor call, mine: all low-risk and internal (no frozen name changed).
- Deferred: AC#5 -> TASK-249 (Ideas, post-v1). AC#7 RC publishing + the 2027 AC#4 leg logged on TASK-146.
- Learning: build-release.md gains one line (paths to an Exec'd child build go through EnvironmentVariables; Test-ModulePack's odd folder enforces it), history entry added.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T15:25:22Z

---

AC#4's 2027 leg PASSED on Revit 2027.3 (5/5): packed AlphaModule 1.0.1 offered by Update Modules from a path source, installed in session, loaded at 1.0.1 (2026-12-09).

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
One command packs a module's per-year zips: `dotnet build MyModule.csproj -t:RadKitPack` (SDK package targets) writes `{id}-{version}-revit{year}.zip` for each supported year within module.huml's min-/max-revit-version, named from module.huml, each zipped from the same @(RadKitModulePayload) the deploy mirrors (module.huml, assembly, pdb, icons, private dependencies + .deps.json; RADKIT005 still refuses contract assemblies).

- Each year is its own `dotnet build` receiving only RevitYear (plus a locked restore when asked); the output folder goes through Exec's environment so , ; & ^ % in a path survive.
- New codes: RADKIT008 (a packed DLL references another year's RevitAPI/RevitAPIUI), RADKIT009 (module.huml missing, or id/version that would not parse back through UpdateAssetName, e.g. 1.0.0.0, 1.0.0-rc-1, id '..'), RADKIT010 (not a module, or no year left).
- Knobs: RadKitPackModule, RadKitPackageOutputPath, RadKitPackYears, RadKitPackConfiguration; documented in module-csproj.md and on compatibility.md's frozen MSBuild surface; RC-63/P-5 in rc-checklist.md.
- Tests: Test-ConsumerModule.ps1 (every CI year, against the packed SDK) packs the consumer module, checks the zip equals the deploy payload, a private dependency, RADKIT008 and four RADKIT009 cases; Test-ModulePack.ps1 (bundle job) runs RadKitPack on AlphaModule for 2025/2026/2027, checks names, entries, RevitAPI/RevitAPIUI majors, a folder with a comma, space and ampersand, and RADKIT010; CI uploads the zips (module-packages). Each new case seen failing first.
- Verification: standard verification on all three years (880 tests each), CI guards, format; deploy output byte-identical to master's on 2025/2026/2027.
- Revit (AC#4): packed AlphaModule 1.0.1 installs through a path source with Update Modules and loads at 1.0.1 on 2026 (5/5) and 2025 (5/5); 2027 owed (owner's Revit 2027 open), logged on TASK-146.
- Review: Production Readiness Pass 1 (4 important, all fixed; re-review closed) and Pass 2 (6 suggestions applied).
- Not done: AC#5 optional sidecar -> TASK-249 (Ideas). AC#7: AlphaModule is packed with it (CI artifact); publishing those zips as the default GitHub-channel RC module waits for the public test repository (owner roadmap item #12), logged on TASK-146.
- Follow-ups: TASK-246 (CI through the package, Mop-up), TASK-247 and TASK-248 (Bug Fixes).
<!-- SECTION:FINAL_SUMMARY:END -->
