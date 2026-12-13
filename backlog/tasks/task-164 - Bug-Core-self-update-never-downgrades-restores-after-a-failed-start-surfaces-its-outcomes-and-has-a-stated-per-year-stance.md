---
id: TASK-164
title: >-
  Bug: Core self-update never downgrades, restores after a failed start,
  surfaces its outcomes and has a stated per-year stance
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:47Z'
updated_date: '2026-12-09T22:32:47Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-165
  - TASK-145
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 30800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Core self-update accepts a bundle that is not newer than the running Core, does not keep `core.apply\backup` until the new Core has started, reports its outcomes only in `bootstrap.log`, and has no stated stance on which years a bundle updates (V1-10, V1-11).

- **Tier (after decisions):** must-v1 (bug) · V1-10, V1-11 · Size L · Phase P2 · Owner legs: AC#3's manual leg and AC#6
- **Depends on:** N-10, N-24 (AC#4 lands on N-24 AC#3's `CoreStartup`, D-16). OD-11 is decided (decision-012). AC#6's GitHub leg needs the public test repository (an owner step)
- **Decisions applied:** decision-001 (AC#6's 0.9.1 → RC leg and the self-updated-from-0.9.1 variant dropped; AC#4's 0.9.1-bootstrap note generalised); decision-004 (three years); decision-012 (AC#6's GitHub leg runs on the public test repository)
- **Source:** 06 §3 N-09 (04 T-09, UL-15, UL-16, DS-07, R6; 02 G-03, G-04; 03 CQ-03, CQ-07; 01 P-E04, G-5)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `CoreUpdateStager` rejects a bundle whose Core version differs from the name, or is not newer than the running Core; the version is read through metadata as `AssemblyInformationalVersion` without the `+sha` suffix, and 1.0.0-rc.1 < 1.0.0-rc.2 < 1.0.0 orders correctly (headless)
- [x] #2 The bootstrap quarantines a staged Core that is not newer than the installed one, without loading it, and logs the reason (headless)
- [x] #3 The bootstrap keeps `core.apply\backup` until Core's `OnStartup` returns Succeeded; a failed load or start is journalled, and the backup is restored at the next start before Core loads; tested headless through N-10's `CoreHandOff` (the manual run with a deliberately throwing Core is smoke-window leg (a) below)
- [x] #4 Core shows each bootstrap outcome since the last start, once, in the Output window, read from a small status file rather than `bootstrap.log` (headless parser); a missing status file shows nothing and raises no error
- [ ] #5 A recorded owner decision either stages every year in the bundle, or makes the documents (N-48) say that only the running year updates
- [ ] #6 Smoke-window leg, listed in N-26's checklist (decision-018), on 2025, 2026 and 2027, in two legs: (a) on an RC installed from the bundle, a downgrade is refused and a deliberately throwing Core is restored at the next start, with the outcomes shown once; (b) rc.1 → rc.2 from a path source and from a GitHub source on the public test repository, where About shows the new version and `bootstrap.log` records the apply
- [x] #7 CoreUpdateStager refuses a bundle whose Core declares a RadKit.MinBootstrapVersion above the running Bootstrap's (read by name from the loaded assemblies, no AssemblyRef; BootstrapFloor's reader and comparison move to src/Shared), with a message telling the user to install the new release; otherwise a 1.0 user offered a floor-raising Core loops stage, quarantine, re-offer, and quarantine\ grows (found by TASK-165's review, I-1)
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
> **Execution:** via `Radberi-PlanExecute`. Worktree `RadKit-s35`, branch `fix/task-164-core-update` (from origin/master).
> Approved under the owner's delegation (2026-12-08).

**Task 1:** Shared readers. Move `SemVersion` and `BootstrapFloor` to `src/Shared` (linked into both, namespace by `RADKIT_BOOTSTRAP`); add `AssemblyMetadataText.ReadInformationalVersion(path)` (metadata only, `+sha` stripped by SemVersion).
**Complexity:** Complex (Bootstrap contract, linked source) · **Skills:** Radberi-TDD
**Rules:** `updater-core.md`, `testing.md` (load wall), `compatibility.md` › Bootstrap to Core.
**AC:** both assemblies compile one copy each; `SemVersionTests`/`BootstrapContractTests` unchanged and green; reader test: the real Core's informational version equals `CoreVersionInfo.Current`; no Core AssemblyRef to Bootstrap.

**Task 2 (AC#1, AC#7):** `CoreUpdateStager.StageFromBundleZip(zip, root, year, expectedVersion, runningCore, runningBootstrap?)` refuses: version ≠ the name's, not newer than running Core, Core floor above the running Bootstrap (found by name among loaded assemblies; none found → not checked, the Bootstrap re-checks). `ReadStagedVersion` reads metadata. `UpdateModulesCommand` passes `coreUpdate.Version`, `CoreVersionInfo.Current`, the Bootstrap version.
**Complexity:** Standard · **Skills:** Radberi-TDD
**AC:** headless tests red first for each refusal, with the message; rc.1 < rc.2 < 1.0.0 test; nothing staged on refusal.

**Task 3 (AC#2, AC#3):** Bootstrap. Validation adds "not newer than the installed Core" (installed Core missing/unreadable → no comparison) → quarantine. Apply keeps `core.apply\backup` after `copy-done`; `CoreStagedUpdate.ConfirmStart(stagingRoot, started, log)` deletes it on success, journals `start-failed` otherwise; called only when this start applied. Recovery: `copy-done` (unconfirmed) or `start-failed` → restore the backup before Core loads. `Bootstrap.OnStartup` wires it (hand-off failure and a non-Succeeded result both count).
**Complexity:** Complex · **Skills:** Radberi-TDD
**AC:** headless: downgrade/equal quarantined without loading; failed load through `CoreHandOff` (missing entry type) → next Apply restores; confirmed start cleans up; crash before confirm restores; `copy-done`-unconfirmed test rewritten (behaviour change named).

**Task 4 (AC#4):** `src/Shared/BootstrapStatus.cs`: append `{ISO time}\t{info|warning}\t{text}` lines to `Staging\bootstrap.status`; `Claim(stagingRoot)` renames to a per-process name, reads, deletes (one reader wins); `Parse` tolerant (bad line → warning, whole text). Bootstrap writes one outcome per apply/refusal/restore/deferral. Core: `StartupStep.ReportBootstrapOutcomes` (needs none) writes one Output block and logs each.
**Complexity:** Complex · **Skills:** Radberi-TDD
**AC:** headless parser/claim tests; missing file → nothing, no error; second claim → nothing; CoreStartupTests updated; format pinned in BootstrapContractTests.

**Task 5 (AC#5, AC#6, docs):** AC#5 split to a new must-v1 task (owner decision; recommendation: only the running year updates, documented), decision 3 in MANUAL-CHECKS. RC-34/RC-35 get the exact texts. `compatibility.md` (status file, journal steps), `updater-core.md` (protocol), history entry.
**Complexity:** Standard

**Task 6:** Validation. Standard verification ×3; Revit legs (I run them): ordinary start on 2025/2026/2027 through the new Bootstrap; staged downgrade quarantined + shown once (2nd start shows nothing); a newer Core (`-p:Version=0.99.0`) applied + shown + About; a Core with no entry type → load fails → next start restored + shown. Dev install backed up first and checked after.

**Task 7:** Pass 1 (ProductionReadiness), Pass 2 if >200 lines; learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-165's end-of-plan review (I-1): the new AC must ship in 1.0's Core, because the Core that stages is the old one; compatibility.md states this as the precondition for any floor raise.

AC#5 needs the owner's decision; split to TASK-253 (must-v1, same milestone, TASK-195 depends on it) under the precedent of TASK-182's AC#5 to TASK-249. Recommendation recorded there: B, only the running year updates, documented. Asked as decision 3 in MANUAL-CHECKS.

Direction Check (Sonnet), Tasks 3-4, 2026-12-09:
- Found 1: a confirmed start whose backup clean-up failed would be rolled back. Fixed: 'confirmed' is journalled before the delete. Test, red first: the journal held open.
- Found 2: the 'installed at this start' wording was misleading when shown a start later. Fixed: 'was installed, replacing Y'.
- Found 3: a doc comment split from its method. Fixed.
- Found 4: a claim left by a crashed process. Fixed: read by the next claim. Test, red first.
- Accepted residuals, all needing a crash plus something else, none losing an outcome: a reused pid leaves a dead claim unread; two simultaneous starts over the same leftover could show it twice; a failed delete stops the claim until the next start.

Revit legs, 2026-12-09 evening (scratchpad leg164.ps1; build 92a3739, before Pass 1). All checks PASS on 2026, 2027 and 2025:
- A: an ordinary start shows no Core block.
- B: an equal Core is staged and quarantined, with one warning naming both versions; the next start shows nothing.
- C: a Core the runtime cannot load brings up the Bootstrap's dialog in 10-12 s and journals start-failed with the backup kept. The next start restores the old Core before Core loads and shows 'installed, replacing' and then 'did not start, so 0.9.1 was restored', once each.
- D: a real 0.99.0 is installed and confirmed, the backup removed, and one info line shown.
Pass 1 (ProductionReadiness): 3 Important and 2 Minor findings, all fixed with tests seen failing first. The reviewer re-checked and confirmed all five (936c5a4). Pass 2 is applied (195be72), and the rest is drafted: DRAFT-002 (don't offer again a Core that failed to start) and DRAFT-003 (SemVersion hash vs leading zeros, decide before 1.0). The 2026 leg is being rerun on the final build.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T17:01:26Z

---

Paused at the owner's request (2026-12-09, ~17:00), after Tasks 1-5 and the Direction Check. Resume from Task 6:
- Run scratchpad\chain164.ps1, the Revit legs A-D on 2026, 2027 and 2025 against the final build. The harness is fixed after the first 2026 run.
- Then: standard verification on 3 years; raise the floor (905 + PR #83's 3); Pass 1 (ProductionReadiness); Pass 2; learning capture; PR.
- The 0.99.0 Cores for leg D are built in the detached worktree RadKit-s35v. Remove it after the legs.

---

created: 2026-12-09T22:15:52Z

---

Resumed (2026-12-09 evening) from Task 6, the three-year legs, after rebasing onto master 4100997.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Core self-update can no longer install an older Core, keeps the old Core until the new one has started, and tells the user what happened, once.

**What changed**
- **Never a downgrade, on both sides.**
  - CoreUpdateStager refuses a bundle in three cases: its Core is not the version its name says; it is not newer than the running Core; or it needs a newer Bootstrap (RadKit.MinBootstrapVersion; BootstrapFloor moved to src/Shared).
  - The Bootstrap quarantines a staged Core that is not newer than the installed one, without loading it.
  - Versions are read from metadata only (src/Shared/AssemblyMetadataText), because a Core that fails to load holds its file for the life of the process.
- **The backup is kept until the new Core has started.** The apply journal gains start-failed and confirmed.
  - Bootstrap.cs confirms once Core's OnStartup returns; confirmed is journalled before the backup is deleted.
  - A start that ended unconfirmed, or that failed, is restored at the next start, before Core loads.
  - A leftover staged payload is quarantined, so it is not retried at every start.
  - An unreadable journal leaves everything for the next start.
- **Outcomes shown once.** The Bootstrap appends to bootstrap.status (time, info or warning, text). At start-up Core claims the file: it renames it per process, reads it, then deletes it, and also reads claims left by processes that have ended. It writes one 'RAD·kit Core update' block in Output, and each line goes to the log.
- **Contract.** compatibility.md gains rows for the apply journal (with what confirmed means), the status file and the version order. Each is pinned by BootstrapContractTests. rc-checklist has RC-34 and RC-35.

**Verification**
- Standard verification on 2025, 2026 and 2027: 925 tests each, 0 failed, 0 skipped; 0 warnings; format clean. Test floor 925.
- Revit legs A-D (ordinary start, equal Core refused, unloadable Core restored, newer Core installed) PASS on 2026, 2027 and 2025; 2026 was rerun on the final build.

**Reviews**
- Direction Check: 4 issues, fixed.
- Pass 1: 3 Important and 2 Minor findings, fixed, each with a test seen failing first, and re-checked.
- Pass 2: simplifications applied.

**Not done here**
- AC#5, which years a Core update covers: owner decision 3, TASK-253.
- AC#6, the legs on an installed RC and rc.1 to rc.2 through a path source and the public GitHub test repository: RC-34/35 in TASK-146's RC record. The repository does not exist yet.
- Follow-ups: TASK-255 (don't offer again a Core that failed to start); TASK-256 (SemVersion hash against leading zeros, decide before 1.0).
- Outside the plan: one line in the finishing skill, to retarget a stacked PR before merging its base (learned when #84 closed).
<!-- SECTION:FINAL_SUMMARY:END -->
