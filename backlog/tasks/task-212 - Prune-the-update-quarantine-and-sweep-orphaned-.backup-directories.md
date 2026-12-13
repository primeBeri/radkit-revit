---
id: TASK-212
title: Prune the update quarantine and sweep orphaned *.backup-* directories
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T13:03:04Z'
updated_date: '2026-12-10T15:56:22Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 32420
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-162 (Pass 1 review, out of scope).
- Staging\quarantine\ is never pruned. Since TASK-162, every rollback, in session and at start-up, moves a full copy of the failed module there; before, the in-session path deleted the failed version.
- Orphaned {guid:N}.backup-* directories in the staging root are never removed (for example after a journal was lost or deleted by hand).
Proposal: keep the newest N quarantined copies per GUID (or remove copies older than X days) at Reconcile, and sweep backups that no journal references. Never touch a backup an open journal still names (see TASK-172 for other instances).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Reconcile deletes a {guid:N}.backup-* folder whose GUID has no journal, and keeps one whose GUID has a journal; headless tests
- [x] #2 Reconcile keeps the 3 newest quarantine entries per key (module GUID or core) and leaves names it cannot parse; headless tests
- [x] #3 An entry that cannot be deleted is logged and skipped: the sweep and the prune never fail Reconcile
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
Plan (self-approved, scratchpad plan212.md):
1 (Complex): at the end of Reconcile (after recovery and the apply loop), sweep {32hex}.backup-{digits} folders whose GUID has no journal, and prune quarantine\ to the 3 newest entries per key ({guid:N} or core); unparseable names are left alone; neither can fail Reconcile.
2: standard verification; Revit smoke: TASK-162 legs on every year plus a planted prune and sweep.
3: Pass 1 review.
4: learning capture (updater.md; the compatibility.md staging-layout row; history).
Minor calls (Claude): keep 3 per key, no age limit.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-255: the staging root now also holds Core's core.staged-version and core.failed-versions (CoreUpdateHistory). The prune must leave both.

TASK-211 (Pass 1 review, 2026-12-10): two concrete ways an orphaned backup appears today. When TryDeleteDirectory(journal.Backup) fails in FinishCommit (ApplyTransaction.cs ~148) or in RollBackApply (~188), the journal is deleted anyway, and the backup name is neither .tmp-* nor a Guid, so nothing sweeps it. Cheap fix for those two: delete them through UpdateStaging.DeleteConsumed (rename to .tmp-consumed-*, which SweepLeftovers removes, read-only files included).

TASK-284 (Pass 1 review, 2026-12-10): one more way an orphaned backup appears. When a cross-volume Begin cannot rename the installed folder, it deletes the journal and then the backup; a crash between them, or a failed backup delete, leaves a full {guid:N}.backup-* with no journal. Sweep backups that no journal names.

Verification at 21fc2fc: standard R25/R26/R27 1356/1356 each, 0 warnings, samples, format. Revit smoke (Claude), 2025/2026/2027: planted 5 quarantine entries for a made-up GUID, 5 core-* entries and an orphaned backup (scratchpad smoke212.ps1). One start left the 3 newest of each by number and swept the orphan ('Removed ... no apply journal named it'); planted items removed. TASK-162 legs 162-1..5 PASS on every year with clean year rows, at cd7e361 and again at 21fc2fc. Pass 1 (review212): (1) \d matched Unicode digits that long.Parse refuses, so it could throw out of Reconcile after its applies; fixed with [0-9] and catch-all tidy-up catches. (2) docs fixed. (3) a one-day age floor for orphans (an unreadable journal is deleted, its backup is the rescue copy). (4) a quarantine snapshot before recovery: entries this start made always stay and count. (5) and (6) applied. (7) four tests added, red at cd7e361 where they pin a fix. (8) keys never retired: accepted for v1. Re-check leftovers accepted (Claude's call): with a clock set back, a Bootstrap core-* entry from the same start is ranked by number (bootstrap.log keeps the reason); future-dated entries hold the top places until the clock passes them. Out-of-scope '.tmp-core-* race' withdrawn: CoreUpdateStager takes the staging lock before creating it. Pass 2 skipped (Claude's call): production diff 111 lines.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Every rollback since TASK-162 moves a full module copy into Staging\quarantine\, and nothing pruned it. A module backup whose journal was lost, through a failed delete at commit or rollback, a crash in Begin's undo, or a journal removed by hand, stayed for ever.

Reconcile's last step, after recovery and the apply loop so a pending start-up apply's journal still names its backup, now does two things:
- It deletes {guid:N}.backup-{ms} folders whose GUID has no journal, once they are a day old. The day keeps a rescue copy when recovery deleted a journal it could not read.
- It keeps the 3 newest quarantine\{key}-{ms} entries per key (a module GUID, or core for the Bootstrap's), compared by number. Entries made in this pass always stay and count towards the 3, because a clock set back would otherwise prune the failure the start-up report has just named.

Names are matched with [0-9]: \d would admit Unicode digits that long.Parse refuses. Names that do not parse are left alone, and the tidy-up never fails Reconcile.

Docs: updater.md, the compatibility staging row (a Bootstrap must keep the core-{ms} name and never rely on an older entry), the class layout and the Bootstrap's comment.

Tested headless (red first) and in Revit on all three years: a planted prune and sweep, plus TASK-162's update legs.
<!-- SECTION:FINAL_SUMMARY:END -->
