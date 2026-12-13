---
id: TASK-185
title: SDK author ergonomics before the freeze
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:27Z'
updated_date: '2026-12-10T05:29:34Z'
labels:
  - should-v1
milestone: m-13
dependencies:
  - TASK-150
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 31600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25 and V1-21: every module implements lifecycle hooks it may not need, writes its own `OnRevitStartup` type switch, and can meet a null `GetService` before Core services register at cold start (03 CQ-23, CQ-24, CQ-41). These add SDK surface, so they land before TASK-131's baseline or wait for 1.1.

- **Tier (after decisions):** should-v1 · V1-25, V1-21 · Size L · Phase P2, before the freeze gate · Owner legs: none
- **Depends on:** N-34. On the freeze-gate list (SDK surface)
- **Decisions applied:** decision-015 (the helper itself moved to N-34 AC#1, a Must task; AC#2 keeps the lifecycle table and has the samples use the helper)
- **Source:** 06 §3 N-35 (03 CQ-23, CQ-24, CQ-41)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Three lifecycle hooks (`OnRevitStartup`, `OnRevitShutdown` and `OnUnload`; `OnLoad` stays required) become default interface methods and `entry-type` becomes optional, or a decision not to is recorded (CQ-23)
- [x] #2 A lifecycle-order table (startup, reload, shutdown, unload) is added to the SDK's XML docs, and the samples use N-34's dual-host event helper (decision-015)
- [x] #3 `RadKitCommandBase.Services` becomes a null object and a `protected IRadKitUiService Ui` property is added; the contradiction at `command-authoring.md:28` vs `:34` is fixed (CQ-24)
- [x] #4 Core services are registered before module `OnLoad`, documented, and covered by a headless loader test (CQ-41)
- [x] #5 It lands before TASK-131's 1.0.0 baseline, or moves to 1.1 by owner decision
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
> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-185: SDK author ergonomics before the freeze

**Constraints.**
- The 0.9.1 API baseline is committed (TASK-131 AC#2). Version equals the baseline, so additions and changes pass the policy now. 1.0.0 is a new major.
- Every change must keep modules built against 0.9.1 binding (TASK-131 AC#5): no member removed, and no IL signature changed.
- Rules: `commands.md`, `loader.md`, `testing.md`, `ui-service.md`; `docs/conventions/compatibility.md` (the interface-growth rule).

**Task 1:** `IRadKitModule`: three default hooks and the lifecycle table (AC#1, AC#2's table)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- **Default hooks.** `OnRevitStartup`, `OnRevitShutdown` and `OnUnload` get empty default bodies. `OnLoad` stays required.
- **Binary compatibility.** Existing implementers keep their methods, so nothing changes for a 0.9.1-built module.
- **Lifecycle table.** The interface's XML docs gain a lifecycle-order table: start-up, reload (ReloadAll, ReloadModule, update, enable), shutdown and unload, showing which hooks run, in what order, and with which host type.
- **PublicAPI.** Record whatever the analyzer asks for.
- **Decision (minor call), recorded as a backlog decision:** `entry-type` stays required for 1.0.
  - The install-time gate reads the entry type from metadata without loading it (`EntryTypeProblem`). Scanning instead adds an ambiguity rule for two implementers and a second code path in the loader, staging and the template, for little gain: the template writes `entry-type`.
  - It can be made optional in 1.x without breaking anyone.
- **Headless test:** a module implementing only `OnLoad` goes through load, `OnRevitStartup` dispatch, reload and unload in `ModuleLoader` with the fakes. It ends Active, then unloaded, with nothing thrown.

**Task 2:** Command base: `Services` as a null object, and `Ui` (AC#3)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- **New public types:**
  - `NullRadKitServiceProvider.Instance`: `NullLogger`, an empty manifest, an empty data directory, `NullOutputChannel`, and `GetService` returning null.
  - `NullRadKitUiService.Instance`: every prompt answered as cancelled (`Confirm` false, `Ask*` and `Select*` null, `Alert` no-op, `BeginProgress` a no-op scope).
  Both are Revit-free: the Revit-typed members are default interface members, as `FakeRadKitUiService` already relies on.
- **`RadKitCommandBase`:**
  - `Services` becomes non-null (`IRadKitServiceProvider`), defaulting to the null provider. This is an annotation-only change, so it is binary-compatible.
  - `protected IRadKitUiService Ui => Services.GetService<IRadKitUiService>() ?? NullRadKitUiService.Instance`.
- **Docs.** `command-authoring.md`: the members table and the `:28` vs `:34` contradiction.
- **Tests:**
  - headless, for the two null objects;
  - in-Revit (NUnit), for a derived command's defaults before `Initialize`, because `RadKitCommandBase` sits behind the load wall.

**Task 3:** Core services before module `OnLoad` (AC#4)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- Move `StartupStep.RegisterUiServices` before `LoadModules`. The enum order is the run order. `RadKitUiService` is stateless, so nothing it needs comes later.
- Document it on `IRadKitServiceProvider.GetService`.
- Headless `CoreStartupTests`: `RegisterUiServices` runs before `LoadModules`, and a failure in it skips nothing that loads modules.

**Task 4:** Samples (AC#2's samples)
**Complexity:** Trivial
**Description:**
- BetaModule uses `RevitHost.WhenReady` (decision-015).
- The template's entry drops any hook it leaves empty, relying on the defaults. AlphaModule keeps every hook: it is also built against the 0.9.1 package (TASK-131 AC#5), which has no defaults.

**Task 5:** Validation
- Standard verification on all three years.
- The in-Revit tier on 2026 (`run-integration-tests.ps1`), because the SDK lifecycle contract changed.
- The encoded smoke legs on every installed year (`Invoke-RadKitSmoke.ps1`).
- CI's consumer-module and template jobs cover the packed SDK.

**Task 6:** End-of-plan review. Complex tasks, so Pass 1 by the agent; Pass 2 if the diff is over 200 lines.

**Task 7:** Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
- AC#1: OnRevitStartup, OnRevitShutdown and OnUnload are default interface members with empty bodies; OnLoad stays required. entry-type stays required (decision-027, minor call: a scanning path adds a second loader and staging route for little gain, and can come in 1.x). InterfaceGrowthTests unpinned the three.
- AC#2: the lifecycle-order table is in IRadKitModule's remarks: start-up, reload or update (with the failed-update restore), enable, disable, shutdown, and Error instances; host types per row. Checked against ModuleLoader and App by a Direction Check and the end-of-plan review. Samples: AlphaModule and the template already use RevitHost.WhenReady; BetaModule and the template now rely on the default hooks. AlphaModule keeps all four (it is AC#5 of TASK-131's 0.9.1 binary-compatibility module).
- AC#3: RadKitCommandBase.Services is non-null (NullRadKitServiceProvider.Instance by default; annotation-only, binary-identical); protected Ui resolves IRadKitUiService or NullRadKitUiService.Instance (every prompt answered as cancelled). command-authoring.md's table fixed (the :28 vs :34 contradiction). The template's HelloCommand uses Ui.
- AC#4: StartupStep.RegisterUiServices moved before LoadModules. CoreStartupTests pins the order and that its failure skips nothing; ModuleLifecycleTests pins that OnLoad's provider resolves a registered Core service. Documented on IRadKitServiceProvider.GetService.
- AC#5: landed before TASK-131's 1.0.0 baseline. The *REMOVED* line for Services.get (nullable) means the next release from master must be 1.0.0 (or an rc of it): any 0.x build now fails RadKitCheckApiVersionPolicy.
- Binary compatibility, proven headless: a module compiled against the nuget.org 2026.0.9.1 SDK (abstract hooks; implicit and explicit implementations) loaded by a host on this branch's SDK dispatched all eight hook calls to its own methods. The in-Revit leg stays with TASK-131 AC#5.
- Verification: standard on 2025/2026/2027, 1097 headless each (floor 1097); in-Revit suite 39/39 on 2026 (new: Execute_WithoutTheProxy_ServicesAndUiAreTheNullObjects, Run_WithAUiServiceRegistered_UiIsThatService); smoke legs 162-1..5 PASS on 2025, 2026, 2027; start-up log shows no failed step.
- Review: Direction Check (Task 1) found 4 table wording gaps, fixed. Production readiness Pass 1: 0 Critical, 1 Important (start-up dialog advice; fixed), M2-M4/M6-M8 fixed, M5 declined (a getter log fires on every access; a missing service is already in the start-up report). Drafts: DRAFT-002 (Error instance never gets OnUnload), DRAFT-003 (DIM-ifying needs a minor).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
SDK author ergonomics, landed before the 1.0.0 API baseline (TASK-131).

**What changed**
- **`IRadKitModule` needs only `OnLoad`.** `OnRevitStartup`, `OnRevitShutdown` and `OnUnload` are default interface members with empty bodies. The interface's remarks carry the lifecycle-order table, covering start-up, reload or update (including the failed-update restore), enable, disable, shutdown and Error instances, with the host type for each. `entry-type` stays required (decision-027).
- **`RadKitCommandBase.Services` is never null.** It defaults to the new `NullRadKitServiceProvider.Instance`.
- **New protected `Ui`.** It resolves `IRadKitUiService`, falling back to the new `NullRadKitUiService.Instance`, which shows nothing and answers every prompt as cancelled. `command-authoring.md`'s members table no longer contradicts its null-object promise. The template's Hello command uses `Ui`.
- **The cold-start null `GetService` is fixed.** `StartupStep.RegisterUiServices` runs before `LoadModules`, so a module's `OnLoad` resolves Core's services.
- **Samples.** BetaModule and the template rely on the default hooks. AlphaModule keeps all four hooks, because it is the 0.9.1 binary-compatibility module for TASK-131 AC#5.
- **Docs.** The design spec, `compatibility.md` (including the `Ui` name clash on recompile) and `ui-service.md` are updated.

**Compatibility**
- **Modules built against 0.9.1 bind unchanged.** Proven headless: a module compiled against the nuget.org 2026.0.9.1 SDK, where the hooks are abstract, with both implicit and explicit implementations, ran on this branch's SDK. All eight hook calls reached the module's own methods. The `Services` change is annotation-only.
- **The next release from master must be 1.0.0, or an rc of it.** The `*REMOVED*` line for the nullable `Services.get` makes `RadKitCheckApiVersionPolicy` fail any 0.x build. That was already true of 0.9.2 because of `RevitHost`, so no 0.x hotfix from master.
- **Recompile note.** A command that declares its own `Ui` member gets CS0108 against the new SDK. This is recorded in `compatibility.md` for the 1.0 release notes.

**Verification**
- **Standard verification on 2025, 2026 and 2027:** 1097 headless tests each, 0 failed; format clean. The test-count floor is raised to 1097.
- **In-Revit suite on 2026:** 39/39. New tests: `Execute_WithoutTheProxy_ServicesAndUiAreTheNullObjects`, `Run_WithAUiServiceRegistered_UiIsThatService`.
- **Smoke legs 162-1..5:** PASS on 2025, 2026 and 2027. The start-up log shows no failed step, and AlphaModule's `WhenReady` subscription fires.
- **Manual checks:** none owed.

**Review**
- **Direction Check (Task 1):** found 4 wording gaps in the lifecycle table; all fixed.
- **Production readiness, Pass 1:** 0 Critical, 1 Important (the start-up dialog advice), fixed. Minor items M2–M4 and M6–M8 are fixed. M5, a log call in the `Ui` getter, was declined: it would fire on every access, and a missing service already shows in the start-up report.
- **Pass 2:** no changes.

**Drafts from this task, triaged**
- **TASK-271** (bug, should-v1, m-4, ordinal 32860, beside TASK-207): an instance in Error never gets `OnUnload`.
- **TASK-272** (chore, should-v1, m-18, ordinal 59510, beside TASK-270): turning an abstract member into a default needs a minor version.
<!-- SECTION:FINAL_SUMMARY:END -->
