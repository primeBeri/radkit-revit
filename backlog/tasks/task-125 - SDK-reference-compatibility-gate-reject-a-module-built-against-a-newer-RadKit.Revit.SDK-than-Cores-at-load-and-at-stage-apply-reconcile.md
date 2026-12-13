---
id: TASK-125
title: >-
  SDK-reference compatibility gate: reject a module built against a newer
  RadKit.Revit.SDK than Core's, at load and at stage/apply/reconcile
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-10T03:06:26Z'
labels:
  - route-to-v1
  - loader
  - updater
  - must-v1
milestone: m-4
dependencies:
  - TASK-162
references:
  - docs/conventions/versioning.md
  - src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets
priority: high
type: feature
ordinal: 31000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-05 (Must-v1). Modules bind RadKit.Revit.SDK through Core's Default ALC (ModuleLoadContext.cs:16-24), which refuses a reference to a higher version than the copy Core loaded. Since TASK-121 the SDK AssemblyVersion is {major}.{minor}.0.0 (versioning.md:18-25). ModuleCompatibilityGate checks only the manifest and the RevitAPI reference (ModuleCompatibilityGate.cs:33, 78), so a module built against a newer SDK minor fails late and opaquely. Add a metadata-only CheckSdkReference(assemblyPath, coreSdkVersion) beside CheckRevitApiReference (System.Reflection.Metadata; no load, nothing locked). Call it in ModuleLoader before activation and in UpdateStaging.CheckInstallable, which covers stage, in-session apply and startup reconcile. As a backstop, report a FileLoadException binding RadKit.Revit.SDK during activation as a named Error. The RADKIT004 build check (original AC#1) moves to TASK-188 (Should-v1, RV1-G, V1-25). Coordinate with TASK-142, which uses the same choke point.

The apply and reconcile calls go into the single apply transaction (TASK-162), and the payload version cross-check (TASK-166) extends the same gate (06 D-17).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module whose RadKit.Revit.SDK AssemblyRef is higher than Core's loaded SDK AssemblyVersion lands in Error at load with a message naming both versions (headless test, seen failing first).
- [x] #2 The same package offered as an update is rejected at stage, at in-session apply and at startup reconcile, before any unload, and the installed module is left untouched (UpdateStagingTests).
- [x] #3 An equal or lower SDK reference, and an assembly with no SDK reference, are still accepted.
- [x] #4 A FileLoadException binding RadKit.Revit.SDK during activation is reported as an Error naming the SDK assembly and both versions where known.
- [x] #5 versioning.md and the manifest reference page document the gate.
- [x] #6 Smoke-window leg, listed in TASK-146's checklist (decision-018), on every supported Revit year (V1-05, 00:79): a wrong-year and a too-new module go to Error naming both versions; a module built on a newer SDK minor is rejected at load and at stage; a wrong-year update is rejected before any unload.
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`.

# TASK-125: SDK-reference compatibility gate (with TASK-142's remaining tests)

Worktree from master after PR #97 (TASK-168) merges, because it builds on TASK-168's `CheckInstallable`.
Self-approved under the owner's standing delegation.

**Minor call:** TASK-168 already put `CheckRevitApiReference` into `UpdateStaging.CheckInstallable`. That
covers stage, in-session apply and reconcile, with the loader's message, and so meets TASK-142 AC#1 and AC#2.
This plan adds 142's missing tests beside 125's (the same three choke points) and closes TASK-142 in the same PR.

**Task 1:** `ModuleCompatibilityGate.CheckSdkReference(assemblyPath, Version coreSdk)`
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** A metadata-only read like `CheckRevitApiReference`. Find the `RadKit.Revit.SDK` AssemblyRef. If its
version is above `coreSdk` (Core's loaded SDK `AssemblyVersion`, `typeof(ModuleManifest).Assembly.GetName().Version`,
`{major}.{minor}.0.0`), return an error naming the module DLL and both versions, worded as an action: "Install a
build of the module for RAD·kit {coreSdk major.minor}, or update RAD·kit". When the reference is equal, lower or
missing, or the file is unreadable, return null.
Tests use `FakeCoreAssembly`, generalised to take extra assembly references (name and version), and
`SdkAssemblyVersionTests`' rule for the core version. Rules: loader-gate.md, testing.md (keep the gate Revit-free).
**Acceptance Criteria:**
- Headless, seen failing first: higher → an error naming both versions; equal, lower and no reference → null; a
  missing or non-PE file → null

**Task 2:** Call it at load, before shadow copy (AC#1, AC#3)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** In `ModuleLoader.LoadModule`, beside the TASK-127 RevitAPI check (same `ResolveContained` path, the
same "Incompatible module: …" Error). Headless loader test: a module folder whose assembly is a fake DLL
referencing SDK major.(minor+1) ends in Error before activation (the FakeModuleActivator is never called).
Rules: loader.md, loader-gate.md.
**Acceptance Criteria:**
- Headless: a too-new SDK reference → Error naming both versions, activation not reached; equal and lower → Active

**Task 3:** Stage, in-session apply and reconcile (AC#2; TASK-142 AC#3 and AC#4)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `UpdateStaging.CheckInstallable` also calls `CheckSdkReference` (the resolved assembly path is
already there). UpdateStagingTests, for both gates (too-new SDK and wrong RevitAPI year):
- refused at `StageFromZip`;
- refused at `ApplyStagedInSession`, or whatever the in-session apply entry is, with the installed module untouched;
- quarantined at `Reconcile` (a staged copy written past the gate), with the installed module untouched.

A Revit-free assembly, and a null running year, are accepted. Rules: updater.md.
**Acceptance Criteria:**
- Headless for both gates at all three points; the installed folder byte-identical after each refusal

**Task 4:** Activation backstop (AC#4)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** In `LoadModule`'s activation catch, find a `FileLoadException` (or `FileNotFoundException`), either
directly or as an inner exception, whose `FileName` names `RadKit.Revit.SDK`. Report it as "Module needs
RadKit.Revit.SDK {referenced}; this RAD·kit has {loaded} …", parsing the version from the FileName's AssemblyName
where present. Test it with a FakeModuleActivator that throws that exception. Rules: loader.md.
**Acceptance Criteria:**
- Headless: the Error names the SDK assembly and both versions; other activation failures keep today's message

**Task 5:** Docs (AC#5)
**Complexity:** Trivial
**Description:** versioning.md (the gate, under the SDK AssemblyVersion paragraph), compatibility.md (the
manifest/compatibility reference), and the RC checklist leg (AC#6) in `docs/release/rc-checklist.md`.

**Task 6:** Validation
Run the standard verification on R25, R26 and R27, then deploy. Revit legs, run by me on every year:
- **Arrange:** copy Beta's DLL and patch its RadKit.Revit.SDK AssemblyRef minor to +1 (a byte patch at the
  AssemblyRef row found via System.Reflection.Metadata).
- **Load:** the patched module copied into Modules goes to Error naming both versions.
- **Stage:** Install from file of its zip is refused, and so is a wrong-year zip (already in TASK-168's leg; repeat).
- **Untouched:** the installed Beta stays Active and untouched.

Human-only checks: none.

**Task 7:** End-of-plan review. Pass 1 by the Radberi-ProductionReadiness agent (more than three tasks). Pass 2
only above about 200 lines.

**Task 8:** Learning capture (may be empty). Finish: drafts, the floor, the summary, the PR, and close TASK-142 with a
note.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#6 / RC-20 steps 3-4, run by me on 2025, 2026 and 2027 with this branch deployed (scratch leg125.ps1 + in-process calls via rvt-mcp). A copy of Beta under a new GUID and id, its RadKit.Revit.SDK AssemblyRef byte-patched from 0.9.0.0 to 0.10.0.0: hand-copied into Modules it is in Error with 'Incompatible module: Module assembly 'BetaModule.dll' is built against RadKit.Revit.SDK 0.10; this RAD·kit has SDK 0.9. Install a build of the module for RAD·kit 0.9, or update RAD·kit.' (also in the log); its zip through Install from file is refused at stage ('… Nothing was installed.'). Another year's Beta zip takes the update path and is refused naming RevitAPI {ver} (Revit {other}) and the running year, before any unload; Beta stays Active and its folder byte-identical; nothing staged; the flag released. No other log errors (2025's GammaModule gate refusal is the known fixture). TASK-142: its year-gate tests at stage, in-session apply and reconcile, and the Revit-free and unknown-year accepts, are in UpdateStagingTests (the year cases passed before the SDK change, confirming TASK-168 had done 142's code).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:53Z

---

P0b backlog rewrite (2026-12 audit): rescope to the SDK-reference gate (RADKIT004 split off; 06 AC#6), m-13 -> m-4. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

**A module built on a newer RadKit.Revit.SDK than Core's is refused, with a message naming both versions, before it can fail late.** Modules bind the SDK through Core's Default ALC, which refuses a higher version. The SDK's AssemblyVersion is `{major}.{minor}.0.0`, so the check compares minors.

- **Gate (`ModuleCompatibilityGate`):**
  - `CheckSdkReference` is metadata-only: no load, nothing locked. It refuses a `RadKit.Revit.SDK` AssemblyRef above Core's (`LoadedSdkVersion`).
  - `CheckAssemblyReferences` runs the RevitAPI check first, then the SDK check. It is the one call that load and stage share, so they cannot drift apart.
  - It accepts an equal or older SDK, older majors included. This is a minor call: TASK-131 AC#5 (Must-v1) needs 0.9.1-built modules to load on 1.0, and older-major compatibility is the API freeze's job. It is pinned by a test and written into versioning.md and loader-gate.md.
- **At load (AC#1, AC#3):** `ModuleLoader.LoadModule` gives "Incompatible module: Module assembly '{file}' is built against RadKit.Revit.SDK 0.10; this RAD·kit has SDK 0.9. Install a build of the module for RAD·kit 0.9, or update RAD·kit." This happens before shadow copy and activation.
- **At stage, in-session apply and start-up reconcile (AC#2):** `UpdateStaging.CheckInstallable` runs the same checks. It covers updates from sources and Install from file, and the installed module is left untouched.
- **Backstop (AC#4):** `DescribeSdkBindFailure` turns a `FileLoadException`/`FileNotFoundException` naming the SDK, at any depth, into an Error naming the SDK and both versions.
  - The update advice appears only for a newer or unstated version; the same version failing to load is reported as a load failure.
  - A test drives the runtime's own refusal through a real `ModuleLoadContext`.
- **Docs (AC#5):** versioning.md (Module manifests and the SDK AssemblyVersion paragraph), RC-20 steps 3–4 with their texts, and loader-gate.md and updater.md naming the check.
- **TASK-142 closed here.** TASK-168 had already put the RevitAPI check into `CheckInstallable`. Its tests at stage, in-session apply and reconcile, plus the Revit-free and unknown-year accepts, are now in UpdateStagingTests.

## Verification

- **Standard verification on R25, R26 and R27:** 1054/1054 each, 0 warnings, format clean. The coverage ratchet passes locally, and the test-count floor is 1054.
- **Revit legs (AC#6, RC-20 steps 3–4), run by Claude on 2025, 2026 and 2027.** The test module was a copy of Beta whose SDK AssemblyRef was byte-patched from 0.9 to 0.10:
  - hand-copied into Modules, it lands in Error with the message, also in the log;
  - its zip via Install from file is refused at stage;
  - another year's Beta zip takes the update path and is refused before any unload;
  - Beta stays Active, byte-identical; nothing is staged; no other log errors.
- Nothing needs the owner's eyes.

## Review

- **Pass 1:** no Critical findings.
  - The Important finding (older major) was decided and pinned.
  - Fixed: the backstop's advice, a real-runtime test, a consistent prefix, and the rule files.
- **Pass 2:** one shared reference-check call, `ToString(2)`, an SDK-name constant, temp-folder clean-up in the gate tests, and a plainer loader theory.

## Drafts triaged

- **TASK-267** (a collectible ALC leaks when the entry type fails): should-v1 bug, Low, ordinal 33600.
- The isolation note (contracts must delegate to Core's own context) is recorded on TASK-218.
<!-- SECTION:FINAL_SUMMARY:END -->
