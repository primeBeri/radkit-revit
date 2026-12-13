---
id: TASK-162
title: >-
  Bug: restart-path module rollback, with one apply transaction and the backup
  kept until Active
status: Done
assignee:
  - '@claude-S1'
created_date: '2026-12-07T09:10:43Z'
updated_date: '2026-12-08T14:34:55Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-161
  - TASK-145
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 30100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A staged module update applied at start-up drops its backup at swap-done (`UpdateStaging.cs:503-504`), so an update whose `OnLoad` or `OnRevitStartup` throws leaves the module broken with no rollback (‘no rollback at startup’, `UpdateStaging.cs:465-467`). V1-11 requires a failed update to roll back.

- **Tier (after decisions):** must-v1 (bug) · V1-11, V1-06 · Size L · Phase P2 (on the r0 critical path) · Owner legs: AC#4's in-Revit leg
- **Depends on:** N-06, N-24 (AC#2 lands on N-24 AC#3's `CoreStartup`, D-16). AC#1 lands first: TASK-125, N-11 and N-04 build on its transaction (D-17)
- **Decisions applied:** decision-004 (AC#4's in-Revit test on 2025, 2026 and 2027)
- **Source:** 06 §3 N-07 (04 T-07, UL-06, R2; 02 G-03; 03 CQ-03)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The in-session and reconcile appliers share one `ApplyTransaction` (journal, backup, swap) with Commit and Rollback, and the duplicated sequence (`UpdateStaging.cs:240-248` vs `:489-501`) is removed
- [x] #2 Reconcile keeps the backup and the journal past swap-done (`:503-504`) until the module is Active and `OnRevitStartup` has returned; App then commits
- [x] #3 When a staged update's `OnLoad` throws, the update is restored in the same start-up: the module is Active at the old version and the staged content is quarantined (headless)
- [x] #4 A throw in `OnRevitStartup` gives the same result: headless through `DispatchRevitStartup`, plus an in-Revit test on 2025, 2026 and 2027
- [x] #5 A crash between swap and load is recovered at the next start with no data loss (headless)
- [x] #6 Each applied, quarantined or restored outcome appears once in a start-up Output block, with the module, the versions and the reason
- [x] #7 ‘No rollback at startup’ (`UpdateStaging.cs:465-467`; `rules/updater.md:33-34`) is replaced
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
Approach: one ApplyTransaction for both appliers; the reconciler stops committing at swap-done; Core commits or rolls back each startup update only once the module is Active and OnRevitStartup has returned. Modules load from a shadow copy, so a module's directory can be swapped back while the failed version's ALC is still loaded.

1. AC#1 (Complex): Updates/ApplyTransaction.cs (Revit-free): Begin(root, guid, manifest, target, staged) = journal, backup move, swap (journal begin, backup-done, swap-done); Commit() drops the backup and journal; Rollback(reason) restores the backup and QUARANTINES the failed new content (never deletes the evidence; this also changes the in-session rollback, which deletes today). BeginApplyStagedNow and ApplyStaged both use it; InSessionApply and the duplicated sequence (UpdateStaging.cs:240-248 vs 489-501) go. Tests: UpdateStagingTests.
2. AC#2 + AC#5 (Complex): ApplyStaged no longer deletes the backup or journal at swap-done; an Applied result carries its uncommitted transaction plus the module id and the from/to versions. Recovery of a journal left at swap-done at the next start (nobody committed: Revit stopped between swap and load) = restore the previous version and quarantine the new content, reported RolledBack. DECISION FOR THE OWNER: today swap-done means keep the new version; the plan changes that to roll back, because an unconfirmed version may be what crashed Revit (TASK-178 adds the crash marker). Alternative: keep the new version and rely on TASK-178.
3. AC#3 + AC#4 (Complex): ModuleLoader.ResolveStartupUpdates(pending, app): for each pending transaction whose module is not Active (OnLoad threw, or OnRevitStartup threw after DispatchRevitStartup), unload the failed ALC if one is live (TASK-207 overlap: an Error record can still hold its ALC), Rollback, LoadModule the previous version, and (after-dispatch only) sync the ribbon and call OnRevitStartup via the shared FinishReload tail; Active ones are committed only in the after-dispatch pass. Two new CoreStartup steps: ResolveStartupUpdates after LoadModules (before BuildModuleRibbon, so a restored version gets its ribbon normally) and CommitStartupUpdates after DispatchModuleStartup; both require ReconcileStagedUpdates. A failure in either leaves the journal, which the next start rolls back. Headless: fake activator that throws in OnLoad / OnRevitStartup for the new version only; DispatchRevitStartup path for AC#4. In-Revit: a LoaderIntegrationTests case for the OnRevitStartup throw (2026 here; 2025 if installed; 2027 owner leg in TASK-146).
4. AC#6 (Standard): a pure StartupUpdateReport.ComposeLines (module, from/to versions, outcome, reason; each outcome once) plus one start-up Output block written by CommitStartupUpdates. Tests pin the lines.
5. AC#7 (Trivial): replace "no rollback at startup" (UpdateStaging.cs:465-467) and the updater.md lines (reconciler has no rollback; journal swap-done recovery); sweep loader.md, history, docs.
6. Validation: standard verification, in-Revit tier, bundle not needed. 7. End-of-plan review: Pass 1 + Pass 2 (Complex, >200 lines). 8. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Step 1 done (AC#1): ApplyTransaction (nested in partial UpdateStaging) shared by both appliers; InSessionApply and the duplicated sequence removed. Additions beyond the plan text, for crash safety: journal header had-previous/from-version/to-version; steps committed (written before the backup is deleted), rolling-back and new-quarantined (rollback = quarantine new, then restore). In scope, found by the Direction Check (pre-existing data-loss hazard in the apply sequence): a cross-volume backup move was copy+delete before backup-done, so a crash mid-delete left a half-deleted target journalled begin, and recovery discarded the complete backup; Begin now copies, journals backup-done, then deletes the source. No headless test for the cross-volume path (needs two volumes); the recovery states it lands in are tested.

Step 2 done (AC#2, AC#5): Reconcile returns Applied with Pending (uncommitted ApplyTransaction); a new-format journal at swap-done rolls back (owner decision 2026-12-08), a legacy journal (no had-previous) keeps the old meaning. backup-done/begin with staged present = undo through RollBackApply (half-written target quarantined, previous restored, an undo already done is recognised) then re-apply as pending; Direction Check found the first undo (delete-then-restore, unjournalled) could delete a restored previous version after a second crash; fixed and pinned. Reconcile guard: a guid whose journal survived recovery is not re-applied (would overwrite the backup record). App commits each pending result at once until step 3.

Step 3 (44a3081, review fixes c208276): ModuleLoader.ResolveStartupUpdates settles each pending start-up apply. AfterLoad (new step ResolveStartupUpdates, before the ribbon) rolls back any module not Active and reloads the previous version in the same start. AfterStartup (new step CommitStartupUpdates, requires ResolveStartupUpdates + DispatchModuleStartup) commits Active ones, or hides panels, releases the ALC, rolls back and FinishReloads the previous version. ResolveStartupUpdates deliberately does not require LoadModules (a failed scan skips nothing; CoreStartupTests pins it). DECISION: a Disabled module's start-up update is committed: it does not run, so there is nothing to confirm, and rolling back an update that never ran would be worse. A rollback that cannot finish (Skipped) reloads and removes nothing; the journal stays for the next start. If the restored version fails too, the result says so. HappyFixtureModule throws in OnRevitStartup when a throw-on-startup file sits beside it (inert otherwise). Startup now has 18 steps (the smoke log line "16 steps succeeded" becomes 18).
Step 4 (5108f66): StartupUpdateReport.ComposeLines/Summary (pure, headless-tested) plus one Output block "Module updates at start-up", written by CommitStartupUpdates when anything settled. Every reconcile result message now names the module and its versions.
Step 5 (a5b4969): updater.md rewritten for the transaction, recovery and start-up pending rules. It was over its 8 KB budget, so the core self-update and bootstrap section is split out to updater-core.md; CLAUDE.md, build.md and the PR agent references swept; history entry added.
Step 6: standard verification: R25 and R26 builds 0 warnings, headless 574/574 each, format clean; in-Revit 2026 13/13, including StartupUpdate_ThrowsInOnRevitStartup_PreviousVersionIsRestoredInTheSameStartup.

Correction to the step 3 note: start-up now has 19 steps, not 18 (ReportStartupUpdates was added in the Pass 1 fixes, 1258e39). The smoke log line 'N steps succeeded' should read 19.

Pass 1 (Radberi-ProductionReadiness): no CRITICAL. Fixed: IMPORTANT 1 (root cause measured in Revit: UIFramework.ExceptionLogger holds a thrown module exception, so a failed load's ALC cannot be relied on to unload; Core drops its own reference and waits 3 GC passes), IMPORTANT 2 (per-update isolation plus the ReportStartupUpdates step), and MINOR 1-7. Deferred: IMPORTANT 3 to TASK-172 (evidence added; owner raised it to High and ordered it next, ordinal 30110), IMPORTANT 4 to DRAFT-007, quarantine and backup pruning to DRAFT-008, and the Commit/Rollback results in UpdateModule as a comment on TASK-163. Re-check follow-ups A1-A3 fixed (e489ebe). Pass 2 S1-S4 applied with owner approval (1bbe345). Final verification on 1bbe345: R25 and R26 builds 0 warnings; headless 587/587 each; format clean; in-Revit 2026 13/13 and in-Revit 2025 13/13. AC#4 still owes the 2027 in-Revit leg (after TASK-154/155). Smoke legs are on TASK-146.

Closed per decision-018, like TASK-145: AC#4's in-Revit runs passed on 2025 and 2026 (13/13 each). The 2027 leg is a smoke-window leg on TASK-146 (comment #4), owed after TASK-154/155. Deferred scope is placed: TASK-172 (High, ordinal 30110), TASK-163 (comment), TASK-211 (m-4, ex-DRAFT-007), TASK-212 (Mop-up, ex-DRAFT-008).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T23:34:04Z

---

Paused at plan approval (S1, overnight 2026-12-07): plan recorded; it changes the journal's swap-done recovery (decision for the owner, step 2) and adds two startup steps. Resume from step 1 once approved.

---

created: 2026-12-08T12:13:47Z

---

Resumed from step 1 (2026-12-08). Plan approved by the owner. Decision (step 2): a journal left at swap-done (nobody committed) is recovered at the next start by ROLLING BACK to the previous version and quarantining the new content; the alternative (keep the new version, rely on TASK-178) was rejected.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Restart-path module rollback (V1-11). Until now, the startup reconciler deleted the previous version's backup as soon as it had swapped an update in. A new version that threw in OnLoad or OnRevitStartup therefore left the module broken, with nothing to restore.

What changed:
- One journalled UpdateStaging.ApplyTransaction (Begin, then Commit or Rollback) is shared by the startup reconciler and the in-session updater. The duplicated apply sequence is gone.
- New journal steps: committed, rolling-back and new-quarantined, plus a had-previous header. Intent steps are written before their action and completion steps after it, so recovery can tell from the disk what finished. Writes flush to disk, and torn step lines are ignored.
- Recovery rolls back an apply that was never confirmed (owner decision). Journals written before TASK-162 keep their old meaning.
- A start-up apply stays pending until its module is Active and its OnRevitStartup has returned:
  - ResolveStartupUpdates runs after the scan and before the ribbon. It rolls back a module whose OnLoad threw and reloads the previous version in the same start.
  - CommitStartupUpdates requires DispatchModuleStartup. It commits each started module, or hides its panels, releases it, rolls back, and restores and starts the previous version.
  - Each update is settled in isolation, and anything left pending rolls back at the next start.
  - A Disabled module's update is committed, because it doesn't run.
- ReportStartupUpdates, a new step that needs no other step, writes one Output block, "Module updates at start-up". It has one line per update (applied, rolled back, quarantined, or not finished) naming the module, its versions and the reason. Start-up now has 19 steps.
- Hardening:
  - Copy-and-delete is used only when the move crosses volumes, so a locked file can no longer half-delete the installed module.
  - The in-session updater refuses to run while an earlier journal is open, and checks this before unloading the module.
  - OnUnload is no longer called on a module whose OnLoad threw.
  - The result names any part of the restored version's ribbon that needs a restart.
- Finding: Revit's own first-chance exception logger keeps an exception a module threw, so a failed load's ALC can't be relied on to unload. Core drops its own reference and waits briefly. The restored version runs in a fresh ALC.

Rules: updater.md is rewritten for the transaction, the recovery and the start-up pending rule. Two files were over budget and were split: updater-core.md (core self-update and the bootstrap) and loader-gate.md (the compatibility gate and path containment). All references were swept, and the history is recorded.

Verification:
- Revit 2025 and 2026 builds: 0 warnings.
- Headless suite: 587/587 on each year.
- Format: clean.
- In-Revit tier: 13/13 on 2026 and on 2025, including a real OnRevitStartup throw restored in the same start-up.

Owed:
- The 2027 in-Revit leg, after TASK-154/155.
- The manual smoke legs on TASK-146.

Follow-ups and risks:
- TASK-172 (High, next): two same-year Revits starting together. TASK-162 widens that window.
- TASK-163: the in-session updater should report the outcomes of Commit and Rollback.
- DRAFT-007: a crash while deleting during a cross-volume apply.
- DRAFT-008: the quarantine and orphaned backups are never pruned.
<!-- SECTION:FINAL_SUMMARY:END -->
