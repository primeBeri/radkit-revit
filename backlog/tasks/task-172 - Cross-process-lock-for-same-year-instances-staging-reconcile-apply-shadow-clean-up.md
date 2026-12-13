---
id: TASK-172
title: >-
  Cross-process lock for same-year instances (staging, reconcile, apply, shadow
  clean-up)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:02Z'
updated_date: '2026-12-10T10:54:37Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-145
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: task
ordinal: 30110
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Two Revit instances of the same year share the staging root, the journal and the shadow copies with no lock, so an update in one while the other starts may leave a module missing or half-applied (V1-47). If the scenario loses data on the current code, this becomes a must-v1 bug (N-29 AC#5).

- **Tier (after decisions):** should-v1 (bug if reproduced) · V1-47, V1-31 · Size M · Phase P2 · Owner legs: AC#4
- **Depends on:** N-24 (AC#1 lands on N-24 AC#3's `CoreStartup`, D-16). AC#3 is Bootstrap work on the freeze-gate list
- **Decisions applied:** none
- **Source:** 06 §3 N-16 (04 T-18, UL-19; 02 G-21; 03 CQ-17)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A per-year named mutex guards `Reconcile`, the stage-to-commit window and Core staging; a second instance waits a bounded time, or skips with a log line (headless, with two threads or processes)
- [x] #2 Shadow copies are per process (`ShadowCopy\{year}\{pid}\…`); `CleanStale` deletes only folders whose process has exited, and an age gate applies (headless)
- [x] #3 While another same-year Revit runs, the Bootstrap neither applies nor quarantines a staged Core and logs why; a `FileShare.None` pre-flight defers the apply
- [x] #4 Smoke-window leg, listed in N-26's checklist (decision-018): with two Revit 2026 instances, update in one while the other starts; there is no journal error and no missing shadow file, and both instances load their modules
- [x] #5 AC#4's scenario is run on the current code first; if it loses data (a missing or half-applied module), the task is retyped as a must-v1 bug (N-29 AC#5)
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
Complex; Direction Check subagent per Complex task, then Pass 1 by Radberi-ProductionReadiness.
0. (Trivial) HappyFixture gets a slow-startup marker (OnRevitStartup sleeps the seconds the file holds, default 90), so a leg can hold one instance's start-up window open on purpose.
1. (AC#5 first) Two-instance leg on the CURRENT code, Revit 2026: install HappyFixture 1.0.0, stage 1.1.0 with slow-startup; start A; once A's log shows the pending staged update (A is inside Reconcile→Commit), start B. Record: the installed version, quarantine, journal, both instances' reports. Data loss (missing or half-applied module) → retype as a must-v1 bug.
2. (Complex, AC#1) src/Shared/StagingLock: a per-user, per-year named mutex (Local\RadKit.Revit.{year}.Staging), linked into Core and the Bootstrap. Core holds it from ReconcileStagedUpdates to ReportStartupUpdates (the one step that always runs; main thread, so thread affinity holds), around the in-session apply, and around module and Core staging. A second instance waits a bounded time, then skips with a log line (staged updates stay staged for the next start). An abandoned mutex counts as acquired, and journal recovery then runs as after a crash. Headless tests with two threads.
3. (Complex, AC#2) Shadow copies under ShadowCopy\{year}\{pid}\. CleanStale deletes a pid folder only when that process has exited, or when the pid now belongs to a process started after the folder (pid reuse). Pre-TASK-172 folders directly under {year} are deleted only when older than a day (the age gate). Headless.
4. (Complex, AC#3) Bootstrap: before recovery or apply, take the staging lock (no wait) and check for another Revit with the same Revit.exe path. If either says another same-year instance is running, or a FileShare.None pre-flight on the installed Core dll fails, neither apply nor quarantine: log why and start on the existing Core. Headless (CoreStagedUpdateTests).
5. Validation: standard verification, the in-Revit tier on 2026, the bundle check (Bootstrap change), then AC#4's leg (step 1's scenario) on the new code. Add the leg to the RC checklist (rc-checklist.md, N-26).
6. Pass 1 review; learning capture; PR; merge on green.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude), AC#5 on the current code (master ff98167 plus only the new slow-startup fixture marker), Revit 2026 26.5.0.55:
- HappyFixture 1.0.0 was installed, with 1.1.0 staged carrying slow-startup (150 s). A started; 12 s later its log showed the fixture waiting inside OnRevitStartup, so A was between Reconcile and Commit, with the journal present. B was started then and was ready 16 s later.
- B read A's live journal as 'Revit stopped before the update was confirmed', quarantined 1.1.0 and restored 1.0.0. A then reported 'was applied' (kept). Both instances loaded the fixture (A v1.1.0 from its shadow copy, B v1.0.0), and there were no ERR lines.
- After both closed: 1.0.0 installed and whole (DLL and module.huml), one quarantine folder, no journal, backup or staging leftovers.
- Verdict: the reviewer's benign interleaving, reproduced on demand: the update is silently lost and A's report is false. No module was missing or half-applied, so by AC#5's test this is not data loss and the task is not retyped. It keeps High priority. The data-loss interleaving (FinishCommit against RollBackApply on the backup) needs sub-second timing and was not attempted.
- Leg script: the session scratchpad's legs172.ps1. Step 5 encodes it as AC#4's leg.

2026-12-09 (Claude), implementation:
- AC#1: src/Shared/StagingLock is a per-user named mutex, linked into Core and the Bootstrap. Its name hashes the staging root's path, which is per-year in production; that is a deliberate refinement of 'per-year', so test roots get their own lock. The name is frozen and pinned by StagingLockTests.
  - Core holds it from ReconcileStagedUpdates until the start-up updates settle (until shutdown while one is pending). A second instance waits 15 s, then leaves staged updates for its next start, with a log line.
  - Module staging, Core staging and the in-session apply wait 10 s, then refuse without touching anything.
  - An abandoned lock is taken, and recovery runs as after a crash. UnauthorizedAccess (another instance is elevated) counts as busy.
  - Accepted: staging and the in-session apply are separate critical sections. Between them another instance may reconcile the staged update, and UpdateModule then reports NotApplied (Direction Check minor 4).
- AC#2: copies go under ShadowCopy\{year}\{pid}\ (no year: unknown-year\{pid}\).
  - CleanStale deletes a pid folder only when its process has ended, or when its id was reused by a process started after the folder. 'The age gate' is read as: old-layout folders, straight under the year, are deleted once a day old.
  - Copy claims a stale same-id folder (Direction Check IMPORTANT 2).
- AC#3: the Bootstrap defers, without recovering, applying or quarantining, while the lock is held, another Revit.exe with this path runs, or a FileShare.None pre-flight hits a sharing violation. Access denied does not defer. With nothing staged and no apply journal it checks nothing.
- AC#4 (Revit 2026 26.5.0.55, the session scratchpad's legs172.ps1 -Fixed): A sat in its start-up window, then B started. B logged 'Another Revit 2026 is applying or confirming updates' and loaded 1.1.0 from disk. No rollback, no quarantine, no ERR. 1.1.0 was installed and whole, with no leftovers.
  - Phase 2: a staged Core with another Revit 2026 running. bootstrap.log said 'left for a later start: another Revit of this year is running (pid …)'; the Core stayed staged and nothing was quarantined. The next start with no other Revit 2026 logged 'Core update applied' and got ready.
- Found by the standard verification: under --hangdump, the test platform's controller shares the test host's executable, so the real process scan deferred 10 Bootstrap tests. The tests now pass a stand-in; the scan's decision is pure (OtherWithExecutable) and tested, which keeps Bootstrap coverage above its ratchet.
- Tiers: standard verification 809/809 on R25, R26 and R27 (format, guards and ratchet OK); in-Revit tier on 2026 32/32; bundle check OK (Bootstrap on System.Runtime 8.0.0.0 for 2025/2026, 10.0.0.0 for 2027).
- Direction Check (Sonnet): AC#1 compliant, with 3 minors fixed and 1 accepted. AC#2/#3 compliant, with 2 IMPORTANT fixed (the updater.md budget, the same-id folder claim). Minor 4 (year check before the lock) was declined: it changes how a year-less start recovers an interrupted apply, which is frozen behaviour.

2026-12-09 (Claude), Pass 1 (Radberi-ProductionReadiness): ready with fixes, 3 IMPORTANT and 9 minor findings.
- Fixed:
  - I1: the start-up lock is released as soon as no update is pending (after Reconcile, after Commit, and in a finally at Report). In Revit 2026 (scratchpad legI1.ps1), A was held in OnRevitStartup with nothing staged from 11:44:51 to 11:47:21. B loaded its modules at 11:45:01 with no lock warning; before the fix it would have waited 15 s and skipped Reconcile.
  - I2: Update Modules checks the lock once before any download and stops the batch at the first StagingBusyException, instead of waiting 10 s per item.
  - I3 (frozen surface): the Bootstrap waits up to 5 s for the lock, so a start that overlaps another Bootstrap's apply loads a whole Core. The test was seen red with a zero wait.
  - M1: the shadow folder is claimed once per root. M2: the lock is taken before CheckStaged. M4: the stand-in throws when it did not get the lock. M5: the test sweep deletes empty process folders. M7: compatibility.md now says 'from this release's Bootstrap on', and a draft task covers telling the user a Core update is waiting.
- Accepted:
  - M3: a B that times out may shadow-copy a module that A is rolling back. This is transient, B's session only, and nothing persists. Hot reload and the module scan are in the same class.
  - M8: the old-layout age gate uses LastWriteTime; it is transitional, and two Cores of one year cannot run together.
  - M6: loader.md is 8,078 bytes as committed (the reviewer counted the CRLF working copy).
  - M9: cosmetic.
- Not run: the elevated plus normal two-instance check needs UAC, so it is in MANUAL-CHECKS. The staged-Core two-instance leg ran on 2026 only, because 2027 is the owner's open session; the 2025 Bootstrap shares its source and net8 build with 2026's, which the leg covered.

2026-12-09 (Claude), Pass 1 re-review: passes. I1, I2, I3 and the minors were checked as fixed; the reviewer agreed with releasing the Update Modules probe at once (holding it across downloads would bring back I1's cost). Optional nits:
- 1–3 done: a busy in-session apply now throws StagingBusyException, so the batch stops there; the busy paths log; a double blank line removed.
- 4 accepted: with a staged Core and another instance keeping the lock until shutdown, a start waits 5 s in the Bootstrap plus 15 s in Core. Both conditions are needed and the wait is bounded.

Owner manual check, 2026-12-10 (MANUAL-CHECKS §3 item 2): Pass. An elevated and a normal Revit 2026 side by side both started normally, and neither log had [ERR] or [FTL] or mentioned a rollback or quarantine.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-08T13:02:57Z

---

Evidence from TASK-162's Pass 1 review (2026-12-08). This raises the stakes; it does not change the design.
- TASK-162 widens the window. A start-up update's journal now stays open from ReconcileStagedUpdates until CommitStartupUpdates: the whole module load, ribbon build and every OnRevitStartup. If CommitStartupUpdates is skipped, it stays open for the whole session.
- Benign interleaving: a second same-year instance B reconciles during that window, reads A's swap-done journal as "never confirmed", quarantines the new version and restores the old one. A then commits against a missing journal: AppendStep creates a journal containing only "committed", and A reports Applied. The update silently disappears into quarantine.
- Data-loss interleaving: A's FinishCommit deletes the backup while B's RollBackApply renames that same backup into the target. The installed module becomes a half-deleted previous version.
- SweepLeftovers likewise deletes another instance's .tmp-* and .radkit-incoming-* directories while that instance is still using them.
- Fix options from the reviewer: (a) hold a lock file on the staging root from Reconcile until CommitStartupUpdates, and around an in-session apply; an instance that can't take it skips recovery and apply for that start. (b) Write owner-pid and process start time in the journal header, and have RecoverJournal leave a journal alone while its owner is alive.

---

created: 2026-12-08T13:46:24Z

---

Owner decision 2026-12-08: raised to High and ordered straight after TASK-162 (ordinal 30110), because TASK-162 widens the same-year two-instance window (evidence in the comment above). Tier label left at should-v1; changing it is a roadmap decision.

---

created: 2026-12-08T16:25:49Z

---

2026-12-08 owner run of two same-year Revits ~2 s apart with an update staged (2025 and 2026): one applied it cleanly, no corruption. The race window was not hit; this does not lower TASK-172's priority (a single clean run is not evidence the lock is unneeded).

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Two Revit instances of the same year shared the staging root, its journals and the shadow copies with no lock. Reproduced on the old code (AC#5): a second Revit 2026 started while the first was confirming a start-up update read the live journal as a crash. It quarantined the update and restored the old version, while the first reported it applied.

**What changed**
- **A staging lock** (`src/Shared/StagingLock.cs`, linked into Core and the Bootstrap): a per-user named mutex whose name hashes the staging root's path. The name is frozen and pinned by a test.
  - Core holds it from Reconcile only while a start-up update is pending (until shutdown if one stays unsettled). A second instance waits 15 s, then leaves staged updates for its next start and logs why.
  - Module and Core staging, and the in-session apply, wait 10 s, then refuse with `StagingBusyException` before touching anything.
  - Update Modules checks the lock once before any download and stops its batch at the first refusal.
- **Per-process shadow copies** (`ShadowCopy\{year}\{pid}\`): clean-up deletes only folders whose process has ended (pid reuse is checked against start times). Old-layout folders go after a day, and a stale folder with the same pid is claimed.
- **The Bootstrap** (frozen for 1.x) waits up to 5 s for the lock, then defers a staged Core, with no recovery, apply or quarantine, while:
  - the lock is held;
  - another Revit.exe with its path runs;
  - the installed Core is open elsewhere (a `FileShare.None` pre-flight).

  It logs why in bootstrap.log. With nothing staged it checks nothing.
- Docs: compatibility.md (frozen lock row), core-config.md, rc-checklist.md RC-82 and RC-11, and the updater, updater-core, loader and testing rules.

**Verification**
- Standard verification on R25, R26 and R27: 811/811 headless, format, CI guards, the coverage ratchet and the TRX gate (floors raised to 811).
- In-Revit tier on 2026: 32/32.
- Bundle check: OK.
- Two-instance legs in Revit **2026 and 2025**:
  - B started inside A's start-up window: it left the staged update alone and said why. There was no rollback, no quarantine and no ERR; 1.1.0 was installed whole.
  - A staged Core with another same-year Revit running: the Bootstrap deferred and logged why, and the next lone start applied it.
- With nothing staged, B passed Reconcile while A was still in `OnRevitStartup`, with no lock wait.
- 2027 was not run, because the owner's session was open; it builds from the same source and bundle-checks OK.

**Reviews**
- Direction Check on AC#1–#3: all findings fixed except two accepted minors (separate stage and apply critical sections; the year check stays after the lock).
- Pass 1: three IMPORTANT findings (I1 lock held through start-up, I2 a per-item wait, I3 the Bootstrap's zero wait) and the minors were fixed; the re-review passes.

**Risks and follow-ups**
- Accepted: a timed-out B may shadow-copy a module that A is rolling back (transient, B's session only); a 5 s + 15 s start in a rare double condition.
- Bootstraps from 0.9.x kept by self-updated installs do not defer; Core does not rely on it.
- TASK-241 (should-v1): tell the user when a staged Core is waiting for another Revit to close.
- Owner check: an elevated and a normal Revit 2026 side by side (UAC).
<!-- SECTION:FINAL_SUMMARY:END -->
