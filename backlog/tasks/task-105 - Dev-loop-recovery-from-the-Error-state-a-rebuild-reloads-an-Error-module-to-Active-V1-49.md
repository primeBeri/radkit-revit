---
id: TASK-105
title: >-
  Dev-loop recovery from the Error state: a rebuild reloads an Error module to
  Active (V1-49)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-04T11:56:00Z'
updated_date: '2026-12-11T04:23:44Z'
labels:
  - dx
  - loader
  - dev-mode
  - route-to-v1
  - should-v1
milestone: m-13
dependencies:
  - TASK-161
  - TASK-168
  - TASK-191
references:
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs
  - >-
    backlog/docs/testing/rv1-b-manual-log/doc-002 -
    RV1-B-Manual-Tests-Actions-Log.md
priority: medium
ordinal: 33200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
When a module lands in Error, the developer loop dead-ends. ReloadModule accepts only Active records (ModuleLoader.cs:196-200). The dev watcher ignores non-Active modules (DeveloperModeWatcher.cs:173, :231), and so does DevReloadHandler (:77). Module Management cannot reload or disable an Error module (ModuleManagementDialog.cs:307, :321). Today the only ways out are Reload Modules (a full rescan) or a restart (doc-002:43). The desired flow, as in pyRevit: fix module.huml or the code, rebuild, accept the prompt, and the module is Active again.

Design constraint: an Error has three causes that need different handling. (a) The module failed before an ALC existed (manifest, compatibility gate, shadow copy, activator). (b) It failed after the ALC was created: OnLoad or OnRevitStartup threw, and SetError leaves LoadContext and Module live (ModuleLoader.cs:128-131, :590-599, :705-711); for an OnRevitStartup Error the ALC is registered and the ribbon is built. (c) Its Error came from an unload timeout (:635-639), so a previous ALC may still be alive. UnloadModule keeps the WeakReference local (:630-631) and clears LoadContext before the wait (:681), and ModuleRecordState.LoadContextWeakRef (:56) is never assigned, so today a timed-out record looks the same as one that never loaded; the loader must record the timeout. A module that errored before building its ribbon gets a fresh build rather than a diff.

Related: V1-46 (remove or re-install an Error module), V1-08 (Error modules are updatable). Replaces TASK-101's open concern (AC#6).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ReloadModule, and the watcher and Module Management paths, accept an Error module and act by cause: (a) failed before an ALC existed: load fresh; (b) failed after the ALC was created: unregister it, run OnUnload, unload and wait as a normal reload, then load; (c) Error from an unload timeout: refuse with a "restart Revit" message. UnloadModule records the timeout on the record (assign LoadContextWeakRef or set a flag).
- [x] #2 In developer mode, rebuilding a module in Error raises the usual reload prompt; accepting it brings the module to Active without a restart. Its ribbon is built (first load) or diffed (previous build). Disabled modules are still never prompted (INT-02).
- [x] #3 Module Management offers Reload/Retry for an Error module, under the same rule as AC#1.
- [x] #4 The rule for which Error records can be reloaded is a Revit-free helper with headless tests covering all three causes, and the Error-to-Active load leg is covered headless with the fake activator.
- [x] #5 An in-Revit test (LoaderIntegrationTests) drives Error, fix, ReloadModule, Active.
- [x] #6 Smoke-window leg, listed in TASK-146's checklist (decision-018), on every supported Revit year: break module.huml (Error), fix it and rebuild, accept the prompt. The module is Active with no restart, its buttons run, and pulldown icons still switch with the theme (the TASK-101 concern).
- [x] #7 Once Install from file (TASK-168) lands, a parse-error module (no manifest) can be replaced through it, matched by folder name, after an explicit confirmation (04 E-08).
- [x] #8 A reload after an unload timeout flags the module as leaked, with an Output warning, and never deletes the live copy (03 CQ-14).
- [x] #9 Retry and the failure reason are shown through the WPF-free ModuleRowModel (TASK-168 AC#7) (03 CQ-28).
- [x] #10 Module state changes go through a TransitionTo helper with an allowed-transition table, and the dead loader state is deleted (03 CQ-40).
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
# TASK-105 plan: recovering a module from Error without restarting Revit

> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

**Scope calls (minor, recorded on the task):**
- **AC#10 is split out** as its own task: the TransitionTo helper with an allowed-transition table, plus deleting dead
  loader state. It is a refactor of about 30 state writes across the loader, orthogonal to recovery, and bundling it
  would put most of the review diff outside this task's risk. It goes to the same milestone (m-13) at the next
  ordinal, 33210. TASK-105 AC#10 is ticked with a pointer to it.
- **A record with no GUID** (its `module.huml` was broken since start-up, so it has no manifest) is recovered by Reload
  Modules or by Install from file (AC#7). The watcher and the dialog act by GUID, and that record has none.
  Re-keying the dev loop by folder is a draft, not this task.
- The description's "LoadContextWeakRef is never assigned" is out of date. TASK-207 assigns it when an unload or
  release misses the wait, so cause (c) is a plain read of the record.

**Task 1: the recovery rule (Revit-free) and `ReloadModule` for Error records.**
**Complexity:** Complex · **Skills:** Radberi-TDD · Rules: loader.md (the pinning rules), testing.md
- New `ErrorRecovery.Classify(record)` in `Loader/`, which must not inline (it reads `LoadContext`). It returns
  `NotError`, `LoadFresh`, `ReleaseThenLoad` or `Leaked`:
  - (a) no ALC is held and no weak reference is alive: `LoadFresh`;
  - (b) the record holds its ALC or module (`OnRevitStartup` threw, TASK-271): `ReleaseThenLoad`;
  - (c) `LoadContextWeakRef` is alive: `Leaked`.
- `ReloadModule(guid)` finds the GUID's record when it is Active, or when it is Error, owns the GUID and is not
  disabled. For Error it acts by cause:
  - `Leaked`: refuse. The `ErrorMessage` names the leak and says "restart Revit", the live copy is never touched, and
    the return says so.
  - `ReleaseThenLoad`: `ReleaseErrorInstance` (hide panels, unregister commands, `OnUnload`, unload and wait), then
    load.
  - `LoadFresh`: load.
- The ribbon then goes through Enable's tail (`RestorePanels`):
  - with panels, it diffs against the ribbon they were built from;
  - with none, it builds now;
  - then `OnRevitStartup` runs.
- A failed Active reload keeps the panels' source: `RibbonBeforeUpdate ??= oldRibbon`. That way a retry after an
  in-session failure diffs correctly even when the failed load had already replaced the manifest.
- A reload result type tells the caller what happened (reloaded, refused as leaked, or failed), for the Output warning
  and the row.
- **AC (headless, fake activator and ribbon sync):**
  - `Classify` covers all three causes, plus not-Error.
  - Error (a), fixed on disk, then reload: Active, `RestorePanels` called, `OnRevitStartup` run once.
  - Error (b): `OnUnload` runs once, the old ALC is collected (the weak-ref helper pattern), and the module is Active.
  - Error (c): refused, still Error, the folder and the shadow copy untouched.
  - A failed Active reload, fixed and retried: it diffs against the original ribbon.
  - A disabled Error record is never reloaded.
  - A duplicate's record (it does not own the GUID) is not the one reloaded.

**Task 2: the dev loop and Module Management.**
**Complexity:** Standard · **Skills:** Radberi-TDD · Rules: icons.md (the dev-loop types), wpf.md, output-window.md
- `PendingReloadQueue.Drain` and `ModuleChangeRouter.Route` accept an Error record that `ErrorRecovery` would reload.
  The DLL pipeline only: an icon refresh stays Active-only. The watcher's two re-checks (`DeveloperModeWatcher` :223,
  :295) follow the same rule. Disabled is never prompted (INT-02).
- `ModuleRowModel`: `CanReload` covers Error with a GUID that is not `Leaked`. `ReloadLabel` reads "Retry" for Error;
  `FailureReason` stays. The dialog binds the label and calls the same `App.ReloadModule`.
- `App.ReloadModule` writes an Output warning when the reload is refused as leaked, naming the module and "restart
  Revit".
- **AC (headless):**
  - Drain returns a queued Error module and skips a Disabled one.
  - Route sends an Error module's DLL change, and its icon change goes nowhere.
  - The row model for Error offers Retry, Leaked offers none, and no-GUID offers none.

**Task 3: Install from file confirms a repair (AC#7).**
**Complexity:** Standard · Rules: updater-sources.md, ui-service.md
- `ModuleIdentity.ClassifyInstall` returns a new `InstallKind.Repair`, not `New`, when the zip's folder holds a record
  that has no manifest.
- The flow asks first: "'{folder}' holds a module whose module.huml does not parse. Replace it with '{id}' {version}?"
  It goes ahead only on Yes.
- **AC:** a headless classification test, and the confirmation text pinned in a test.

**Task 4: in-Revit test (AC#5).** `LoaderIntegrationTests`: the Happy fixture with `throw-on-startup` reaches Error; the
marker is removed; `ReloadModule` brings it to Active. Then the module's command is registered and the old ALC is
collected where Revit allows it. Per `loader.md`, a module that threw may stay pinned by Revit's exception logger, so
collection is not asserted.

**Task 5: validation.**
- Standard verification on every year, and the in-Revit tier on 2026.
- Smoke leg (AC#6) on 2025, 2026 and 2027 with UIA:
  - `developer-mode: true`;
  - the Happy fixture, its `module.huml` broken after start-up, then Reload in Management gives Error;
  - fix it and rewrite the DLL; the "Developer Reload" prompt appears; accept it;
  - the module is Active, its ribbon button runs, and Retry is gone.
- Theme-switching pulldown icons (the TASK-101 concern): Claude reads `ThemeManager`'s tracked items through rvt-mcp
  after the reload. A script in that session is fine, since no unload is measured after it. Failing that, it goes to
  the owner.
- RC-50/RC-52 checklist steps and the leg index.

**Task 6: end-of-plan review.** It has a Complex task, so Pass 1 by `Radberi-ProductionReadiness`; Pass 2 above 200
lines. **Task 7: learning capture.**
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#10 was split out to TASK-302 at planning (recorded in the plan comment); ticked here as moved, not done.
Review decisions: M3, a module that once threw in Revit keeps HoldsLoadedCode for the session after a retry (its pinned ALC stays tracked), so its updates wait for a restart and Remove says its code stays loaded. That is intended and conservative. The real-ALC headless test of ReleaseThenLoad was rejected with evidence (LogCapture retains the exception; loader.md/testing.md widened). Install from file's repair is staged before it is asked; the cheap fix (verify the discard) was taken, and the window while the question is open (Revit dying, a second same-year Revit) is accepted.
Scope: InstallFromFileStage.cs was the only text file with CR CR LF endings (git saw it as -text); it is normalised to CRLF in the AC#7 commit. HappyEntry was left unchanged.
Evidence at 36f3c4f: 1533 headless tests on 2025/2026/2027 with 0 warnings and format clean; in-Revit 47/47 on all three years; leg105 (RC-51) 11/11 and leg105b (review checks 2 and 4) 14/14 on all three years; the theme switch after a retry changed all 20 of Alpha's tracked buttons on 2025.5, 2026.5 and 2027.3.
Drafts: DRAFT-002 became TASK-303 (Bug Fixes, should-v1, 33370) and DRAFT-003 became TASK-304 (Ideas, post-v1, 92100). Notes were added to TASK-300 (RefreshRow by GUID) and TASK-302 (single-slot weak ref).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:47Z

---

P0b backlog rewrite (2026-12 audit): update (ACs added, recovery by cause; 06 AC#7-10; H-02, H-03), archived m-16 -> m-13. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---

created: 2026-12-11T03:09:57Z

---

Scope call: AC#10 (TransitionTo table, dead state) split to TASK-302, which depends on this task; AC#10 will be ticked with that pointer. A record with no GUID (module.huml broken since start-up) is recovered by Reload Modules or Install from file (AC#7), not the GUID-keyed dev loop; re-keying by folder becomes a draft.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
TASK-105 (V1-49): a module in Error can now be brought back without restarting Revit, from Module Management or the developer reload prompt. Each retry acts on the cause of the Error.

- **The rule** (`Loader/ErrorRecovery.cs`, Revit-free): `Classify` sorts each Error into one of three kinds.
  - **LoadFresh:** the module failed before its ALC existed, or its failed load was already released (TASK-207). A fresh copy is loaded.
  - **ReleaseThenLoad:** its `OnRevitStartup` threw and it still holds its instance (TASK-271). The instance gets `OnUnload`, then unload and wait, then a load.
  - **RestartRequired:** retrying is refused with its reason. This covers an unload that timed out (`UnloadTimedOut`, set in `UnloadModule`'s timeout branch), and an update whose swap or rollback did not finish (`RestartRequiredReason`), whose folder may hold the version being thrown away.
  - An explicit flag decides this, not a weak-reference check, because an exception can pin a failed load's ALC without anything having leaked.
- **The loader:**
  - `ReloadModule` finds the Active record, or else the Error record that owns the GUID and is not disabled.
  - Retry and Enable share one load-and-restore tail (`LoadAndRestore`). The ribbon is diffed against what its panels were built from (`RibbonBeforeUpdate ?? Manifest.Ribbon`), or built when the module has no panels yet.
  - A failed reload keeps the ribbon its panels were built from, and Reload Modules carries it to the new record.
  - A retry deletes the last Active run's shadow copy, unless an older ALC still runs from it.
- **Developer mode:** rebuilding a module in Error raises the usual reload prompt. Accepting it retries the module (`ModuleChangeRouter.RouteRebuild`, `PendingReloadQueue.Drain`). Icon refresh stays Active-only, and disabled modules are never prompted.
- **Module Management:**
  - An Error row's button reads **Retry** under the same rule. It offers none for a duplicate copy or for a module that needs a restart.
  - A row that needs a restart says why, next to its error. Messages that sent you to Reload Modules now say "press Retry".
- **Leaks (AC#8):** a reload whose unload times out still loads the new copy. Its row notes the leak, the Output window warns, and the old copy's files are kept.
- **Install from file (AC#7):** a zip whose folder holds a module that never parsed is a Repair. Install from file asks first (Yes/No, **No** by default). No discards the staged copy. If the staged copy cannot be removed, it says so and names the folder, because the next start would install it.
- **AC#10** (a transition table, and deleting dead loader state) was split out to TASK-302.
- **Also fixed:** `InstallFromFileStage.cs` had doubled carriage returns (CR CR LF, which git treated as binary). It is normalised to CRLF like the files next to it.
<!-- SECTION:FINAL_SUMMARY:END -->
