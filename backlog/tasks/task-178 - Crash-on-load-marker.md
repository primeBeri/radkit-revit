---
id: TASK-178
title: Crash-on-load marker
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:14Z'
updated_date: '2026-12-10T17:06:41Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-162
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: bug
ordinal: 32800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A module that crashes Revit in `OnLoad` or `OnRevitStartup` is loaded again at the next start, and a crash between the in-session swap and Commit keeps the new version (`UpdateStaging.cs:176-178, 630-636`) (V1-06, V1-11, V1-31).

- **Tier (after decisions):** should-v1 (bug) · V1-06, V1-11, V1-31 · Size M · Phase P2 · Owner legs: none
- **Depends on:** N-07 (AC#3 uses its transaction)
- **Decisions applied:** none
- **Source:** 06 §3 N-22 (03 CQ-13)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A per-module `{year}\Loading\{guid}` marker is written before `OnLoad` and `OnRevitStartup` and removed after they return (headless)
- [x] #2 At the next start, a module whose marker survived is put into Error, naming the crash marker, and the user is told once in the Output window (headless)
- [x] #3 A crash between the in-session swap and Commit restores the previous version instead of keeping the new one (`UpdateStaging.cs:176-178, 630-636`), through N-07's transaction (headless)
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
> Execution: Radberi-PlanExecute.

**Task 1:** Load markers around OnLoad and OnRevitStartup (AC#1)
**Complexity:** Complex (loader surface)
**Skills:** Radberi-TDD
**Description:** New Core/Loader `ModuleLoadMarkers` (seam `IModuleLoadMarkers`): `{year}\Loading\{guid:N}` (RadKitPaths.Loading),
a small text file holding the phase (OnLoad / OnRevitStartup), module id and version, and the writer's process id and
start time. Written before each OnLoad (LoadModule step 5) and each OnRevitStartup (DispatchRevitStartup,
FinishReload, EnableModule), removed after the call returns or throws (a throw is handled already; only a process that
died leaves one). Best effort: a marker that cannot be written or removed logs a warning and never fails the load.
ModuleLoader ctor seam like IDisabledModulesStore: the year's folder, none for a null year (a test's bare loader).
Rules: loader.md (year-scoped state, test seams).
**Acceptance Criteria:**
- Headless: the marker exists during OnLoad and during OnRevitStartup (a fake module reads it), and is gone after each returns or throws
- No year, no markers; an unwritable marker folder does not fail the load

**Task 2:** A surviving marker puts the module in Error at the next start, once told (AC#2)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** The first scan of a loader (startup) reads the survivors: markers whose writer process has ended (pid not
running, or running with another start time). Another live Revit of the same year writing a marker is not a crash
(markers are per year, shared by same-year sessions). In LoadModule, a survivor's module goes to Error before its
assembly loads: "Revit stopped while its {phase} was running (crash marker {path}), so it was not loaded. Use Reload
Modules or Enable to try it again." The marker stays until a retry's call returns, so every start keeps it out until
then. Later scans (Reload Modules, Enable) do not read survivors: they are the explicit retry. App writes one Output
block at start listing them (UI thread, inside the LoadModules step), and logs each at Warning.
**Acceptance Criteria:**
- Headless: survivor from a dead process -> Error naming the marker, no activator call; from a live process -> loaded normally
- Headless: ReloadAll after that loads it and, when OnLoad returns, removes the marker
- The notice text is a pure function, tested; one block per start

**Task 3:** AC#3: pin that an in-session apply interrupted before Commit restores the previous version at the next
start (the TASK-162/163 journal already does it: swap-done -> RollBackApply). Headless test through
BeginApplyStagedNow, then a new UpdateStaging's Reconcile. **Complexity:** Standard.

**Task 4:** Validation: standard verification; a Revit leg on every year: plant a marker from a dead pid for AlphaModule,
start, expect Error + Output block, then a marker from the live... (only the dead-pid leg; the live-pid case is headless).
**Task 5:** End-of-plan review: Pass 1 agent. **Task 6:** Learning capture: loader.md year-scoped state line for Loading\.
Minor calls (Claude): keep the marker until a retry (a crash at every start would otherwise alternate crash/skip);
told at every start the module is kept out (one block), not just the first.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Deviation from AC#1's wording (minor call): one marker per process, {guid:N}-{pid}, under %LOCALAPPDATA%\RadKit\Revit\{year}\Loading, not {year}\Loading\{guid} under roaming AppData. Two same-year Revits load the same modules at once and must not delete each other's marker; a PID means nothing on another machine. AC#3 was already met by TASK-162/163's journal; pinned by UpdateStagingTests.BeginApplyStagedNow_RevitStopsBeforeCommit_TheNextStartRestoresThePreviousVersion.
Review: Pass 1 (2 Important, 9 Minor) fixed in ef153a2; two re-check gaps (per-version sweep, EndStartup) fixed in db95894; second re-check confirmed. Pass 2 skipped (minor call): loader-critical code fresh from three review rounds. Deferred: M-8 orphan sweep (tiny, bounded). Drafts: TASK-290 (Bug Fixes, should-v1), TASK-291 (Ideas, post-v1).
Revit smoke (unattended, scratch leg 178-a, 2025/2026/2027 PASS, 12 checks each, at db95894): a dead-PID marker for AlphaModule 1.0.0 keeps it out, logged once, marker kept; the session leaves no marker of its own; without the marker it loads and a clean start leaves none. Owed in the next smoke window (TASK-146): a real crash (a throwaway module calling Environment.FailFast in OnRevitStartup), then Reload Modules after a kept-out start.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module that was running when Revit stopped is kept out at the next start, instead of crashing Revit again at every start.

- While a module's OnLoad or OnRevitStartup runs (every call site: the scan, DispatchRevitStartup, FinishReload, EnableModule), a marker %LOCALAPPDATA%\RadKit\Revit\{year}\Loading\{guid:N}-{pid} names the phase, module and version. It goes when the call ends.
- The first scan of a start reads markers whose process has ended. A module whose installed version one names (or an unreadable one) is put in Error before its assembly loads, naming the phase and the marker. The start's rollbacks consult the same markers until start-up ends (ModuleLoader.EndStartup). A new ReportKeptOutModules step writes one Output block for those still out.
- The module stays out at every start until Reload Modules retries it. A call that returns clears only the ended markers of its own version, so a rollback to a version that crashed still finds its evidence.
- Per process (two same-year Revits never delete each other's marker; a live process's marker is not a crash, using the TASK-172 liveness rule), machine-local (a PID means nothing on another machine), best effort (never fails a load).
- AC#3 (a crash between the in-session swap and Commit) was already met by the TASK-162/163 journal; now pinned by a test through BeginApplyStagedNow.
- Docs: loader.md (every OnLoad/OnRevitStartup call runs inside its marker; condensed to stay in budget), core-config.md, history.
- Tests: 24 new (1356 to 1380 per year).
<!-- SECTION:FINAL_SUMMARY:END -->
