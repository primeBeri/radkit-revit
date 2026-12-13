---
id: TASK-126
title: >-
  Module deploy and packaging include the module's private dependencies (runtime
  closure minus what the Default ALC serves)
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-08T18:35:47Z'
labels:
  - route-to-v1
  - dx
  - sdk
  - must-v1
milestone: m-13
dependencies: []
references:
  - src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets
  - docs/conventions/module-csproj.md
priority: high
type: bug
ordinal: 20400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-18 (Must-v1); a shipped bug under V1-31. RadKitDeployModule (RadKit.Revit.SDK.targets:59-73) copies only the module dll/pdb, module.huml and icons. A module with a private PackageReference deploys without it and fails at runtime, although ModuleLoadContext resolves module-local assemblies with AssemblyDependencyResolver (ModuleLoadContext.cs:50). Documenting the limitation no longer meets v1: the per-year zip must carry private dependencies.

Define one item set: the module's runtime copy-local closure, plus the .deps.json if the resolver needs it (verify), minus the names the Default ALC actually serves after TASK-181 (decision-014): the contract assemblies (RadKit.Revit.SDK, RevitAPI, RevitAPIUI, AdWindows, Nice3point.Revit, Wpf.Ui, WPF assemblies, netstandard, mscorlib; ModuleLoadContext.cs:16-24) always, and System.* and Microsoft.* names only when the Default ALC can serve them (on the TPA list or already loaded). Any other System.* or Microsoft.* package is private to the module. Use the same set in the deploy target and the packaging target (TASK-182). Ship the fix in the next SDK minor, with TASK-181.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A fixture module with a private NuGet dependency deploys it, loads Active and calls into it, on every supported Revit year.
- [x] #2 The payload target packaging consumes (RadKitResolveModulePayload; the zips themselves are TASK-182) holds the same dependency set as the deploy folder, and a module installed from a zip of it via a path source resolves the dependency.
- [x] #3 The contract assemblies (RadKit.Revit.SDK, Revit API, AdWindows, Nice3point.Revit*, Wpf.Ui, WPF) never land in a module folder or zip, and a System.* or Microsoft.* package the target framework includes is not shipped; a copy of a name only the Revit runtime serves may ship and is never loaded while Default serves it (TASK-181).
- [x] #4 module-csproj.md documents the rule (the packaging guide is TASK-182's, noted there): the contract assemblies always resolve from Core's Default ALC; a System.* or Microsoft.* package resolves from it only when the Default ALC can serve it, and is otherwise private to the module (decision-014).
- [x] #5 Per build.md, deploy output for a module without private dependencies is shown to be byte-identical before and after, for every supported Revit year.
- [x] #6 A sample module with a pure-managed NuGet dependency loads Active from the deploy folder and from an installed zip on every supported Revit year (04 E-02).
- [x] #7 A build-time check fails when a payload file other than a dropped copy-local contract assembly carries a contract-assembly name (RADKIT005), so no such file lands in a module folder or zip (04 E-02).
- [x] #8 In Revit, the module and its dependency still unload on reload, with no unload-timeout warning (04 E-02).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
With TASK-181 (one PR). 1) SDK props/targets: one RadKitResolveModulePayload target = module dll/pdb, module.huml, icons + private runtime copy-local closure minus contract names (+ .deps.json only if AssemblyDependencyResolver needs it, verified first); RadKitDeployModule deploys it; TASK-182 packs it. 2) RADKIT005 fails a build that leaves a shared assembly in a module folder (RADKIT004 is reserved for TASK-125). 3) PrivateDepFixtureModule (Microsoft.Extensions.ObjectPool, central pin + lockfiles). 4) Byte-identical deploy for Alpha/Beta on 2025/2026 (hash before/after). 5) In-Revit: fixture Active + calls dep, reload collects, install from a zip of the deploy folder; 2025 and 2026 (2027 joins with TASK-155/154). 6) module-csproj.md packaging rule, freeze-gate list (RADKIT005, payload target), TASK-182 note.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Evidence (2026-12-08): headless suite 610/610 (Debug R26), new DefaultContextPolicyTests + ModuleLoadContextTests seen red first. In-Revit suite 16/16 on Revit 2025 and 2026, incl. PrivateDependencyIntegrationTests (load from folder with the dependency in the module ALC from the shadow copy; reload collects the old ALC within the loader's own wait; install from a zip via StageFromZip + Reconcile). Production-startup smoke PASS on 2025 and 2026 (TASK-146 record). Finding: Revit's TPA list includes the ASP.NET Core shared framework, so Default served Microsoft.Extensions.ObjectPool 10.0 and the policy delegated it, correctly; the fixtures use Microsoft.IO.RecyclableMemoryStream instead. 2027 leg owed with TASK-154/155. Deploy for Alpha/Beta byte-identical before/after on R25 and R26 (18 files each, 0 hash differences). RADKIT005 proven on a scratch module referencing WPF-UI with its runtime asset, with deploy on and with RadKitDeployModule=false (Direction Check finding, fixed with RadKitCheckModulePayload). AC#2: the packaging target is TASK-182's; this task gives it the payload target, and the in-Revit zip test installs a zip of that payload. AC#4: no packaging guide exists yet; module-csproj.md (Dependencies) holds the rule, and TASK-182 is noted to document packaging beside it.

AC#3 and AC#7 amended 2026-12-08 (Pass 1 review): the build cannot know what Revit's Default ALC serves at run time (its TPA list adds the ASP.NET Core shared framework to the target framework's), so the build guarantees the contract assemblies and the .NET SDK drops framework-included packages; any other framework copy is inert while Default serves it. The first design failed RADKIT005 on copy-local contract assemblies, which broke every external module that references the SDK package (and Toolkit/WPF-UI) plainly. The payload now drops them, because the loader never loads a module's copy, and RADKIT005 guards the rest. Verified on a package-consumer scratch module: its deploy holds only its own dll, pdb and module.huml, as before.

AC#2 and AC#4 amended 2026-12-08: the packaging target and the packaging guide are TASK-182's deliverables (that task's AC#2 and AC#6). This task provides the payload target TASK-182 must zip (a note is on TASK-182) and proves a zip of it installs through a path source on 2025 and 2026. Supported years are 2025 and 2026 (CLAUDE.md); the 2027 legs ride TASK-154 AC#3. Final in-Revit run at b7ccf88: 16/16 on 2025 and 2026.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:53Z

---

P0b backlog rewrite (2026-12 audit): update (deploy and pack the runtime closure, V1-18; 06 AC#6-8). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-014, decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module folders now carry their private dependencies. RadKitResolveModulePayload is the one item set (module dll/pdb, module.huml, icons, copy-local private dependencies, .deps.json when there are any); deploy copies it and TASK-182 will zip it. Modules copy NuGet dependencies locally; files from packages Core ships (SDK, Nice3point.Revit.*, WPF-UI) are dropped, so existing external modules deploy the same files as before; RADKIT005 fails a build whose payload carries any other contract-named file, on every module build. Verified: Alpha/Beta deploy byte-identical with master's plumbing at one commit on 2025 and 2026; scratch modules (package consumer with plain SDK/Toolkit/WPF-UI deploys dll+pdb+huml only; RevitAPIHelpers helper and WPF-UI.Tray fail RADKIT005); in-Revit 16/16 on 2025 and 2026 (fixture loads from its folder and from a zip installed via StageFromZip + Reconcile, reload collects); production-startup smoke on both years; standard verification green. Docs: module-csproj.md Dependencies, loader.md, wpf.md, build.md (+history). Follow-ups: DRAFT-004 (native dependencies), DRAFT-005 (watcher prefix match), DRAFT-002 (ribbon test ERR), TASK-182/131/154 notes.
<!-- SECTION:FINAL_SUMMARY:END -->
