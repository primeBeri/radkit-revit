---
id: TASK-262
title: >-
  Bootstrap restores an old backup over a Core installed by hand while a
  start-failed or copy-done journal is pending
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T01:53:10Z'
updated_date: '2026-12-11T15:07:37Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33570
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-255 (Pass 1 review, out of scope, pre-existing). If the user reinstalls RAD·kit by hand while Staging\core.apply holds a start-failed or copy-done journal, the next start restores the backup over the hand-installed Core, and the status line names the wrong versions ('Core {hand-installed} did not start, so {old} was restored'), because RecoverInterruptedApply reads failed = VersionOf(install) (CoreStagedUpdate.cs:376-389). The Bootstrap is frozen for 1.x, so this is likely a documentation fix (RC-11, installation.md: remove Staging\core.apply before a hand install), or a 1.x-compatible Core-side guard.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** via `Radberi-PlanExecute`. Worktree RadKit-s110, branch fix/task-262-hand-install-after-apply.
> Self-approved under the owner's standing delegation.

**Finding at planning:**
- `RecoverInterruptedApply` restores the backup for a `copy-done` or `start-failed` journal, whatever is installed now.
  Its status reads `failed` from the install folder.
- So a hand reinstall made after a failed or unconfirmed update is overwritten by the old backup, and the message
  names the hand-installed version as the one that "did not start".
- The Bootstrap is frozen for 1.x **from 1.0**. This is P2, before the freeze, so the Bootstrap can still change; a
  docs-only fix is not forced.

**Minor call:** a code fix, not a docs workaround, because a hand reinstall is the documented way to repair an install.
- The apply journals the version it installs, as an `applied={version}` line after `step=begin`, beside the
  `delete=` lines (step readers already skip other lines).
- Recovery of `copy-done` or `start-failed`: when that line names a version and the installed Core reads as a
  different one, RAD·kit was reinstalled since. Keep the install, discard the old backup, and log it.
- Otherwise restore, as today: an old journal without the line, an unreadable or missing install Core, or the same
  version. A same-version reinstall is indistinguishable from the failed copy, and restoring is today's designed
  recovery for that.

**Task 1:** The applied-version marker and the hand-install check
**Complexity:** Complex (the Bootstrap; a frozen-for-1.x contract)
**Skills:** Radberi-TDD
**Description:**
- `CoreStagingLayout.JournalAppliedPrefix = "applied="` (src/Shared).
- `CoreStagedUpdate.Apply` writes it after `step=begin` when the staged version reads.
- `RecoverInterruptedApply`: the copy-done and start-failed case reads it, and compares it with
  `VersionOf(install)`.
- Tests in CoreUpdateTests (CoreStagedUpdateTests), with FakeCoreAssembly Cores:
  - the journal line is written;
  - a hand install of another version after copy-done or start-failed (theory) is kept, the backup and apply folder
    are discarded, the log says so, and no "did not start" status is shown;
  - the same version is restored, with the versioned message;
  - an old journal (no line) is restored, which existing tests already cover.
- Update the exact-journal assertion at line ~457.
- Contract: `BootstrapContractTests` freezes the prefix; `compatibility.md`'s Apply journal row.
- Rules: `updater-core.md` (its recovery line), `loader-gate.md` (not touched).
**Acceptance Criteria:**
- The hand-install tests fail before the fix and pass after.
- The existing recovery tests are unchanged and pass.
- `compatibility.md` and `updater-core.md` describe the new line and the new recovery case.

**Task 2:** Validation
- The standard verification.
- A Revit smoke on 2026: stage a fake failure state with a hand-installed Core of a different version (the
  deployed dev Core), start Revit, check `bootstrap.log` and that the install is untouched.

**Task 3:** End-of-plan review: Pass 1 by the `Radberi-ProductionReadiness` agent (a Complex task).
**Task 4:** Learning capture: expected empty.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-255 finishing): m-19, should-v1, Low. Pre-existing and Bootstrap-frozen; likely closed by a line in installation.md and RC-11 (clear Staging\core.apply before a hand install).

Smoke 2026-12-11, Revit 2025, 2026 and 2027, a build of this branch: in each year's Staging, a core.apply with the journal begin, applied=0.0.1, backup-done, copy-done and a backup holding only a marker file. Each Bootstrap logged 'Core 0.9.1 was installed since the update to 0.0.1; that update's backup was discarded.' Nothing was restored (no marker in Addins), no core.apply was left, and Core started (21 steps). PASS on every year.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

**The bug:**
- After a Core self-update, the Bootstrap keeps a backup until the new Core confirms its start (TASK-164). A journal ending `copy-done` (never confirmed) or `start-failed` restores that backup at the next start.
- If the user reinstalled RAD·kit by hand in between, which is the documented repair after a failed update, that restore overwrote the reinstall with the old backup.
- The status line then blamed the reinstalled version: "Core {reinstalled} did not start, so {old} was restored".

**The fix (Bootstrap; the journal format is frozen for 1.x from 1.0):**
- The apply journals two more lines after `step=begin`, which older step readers skip:
  - `applied={version}`: the Core version installed;
  - `bootstrap={module version id}`: the Bootstrap that wrote the journal.
- Recovery skips the restore when `ReinstalledSince` proves a reinstall, in either of two ways:
  - Another Bootstrap reads the journal. An update never replaces the Bootstrap, and a hand install always does, so this catches a same-version reinstall too.
  - The installed Core reads as a version the apply could not have left. After `copy-done` that is anything other than `applied=`. After a crash mid-overlay (`backup-done`) it is neither `applied=` nor the backup's version.
- Without that proof the restore runs as before: a journal from before this change, or a Core that cannot be read.
- On a keep, the Bootstrap:
  - discards the backup;
  - quarantines a staged payload left behind (otherwise it would be applied over the reinstall);
  - appends an info status, which the Output block shows after any stale line: "The update to RAD·kit Core {applied} did not finish, and RAD·kit was reinstalled since: Core {installed} was kept."

**Minor call:** a code fix, not the docs workaround the task suggested. We are pre-1.0, so the Bootstrap can still change, and a hand reinstall is the documented repair.

**Docs:** `compatibility.md` (the Apply journal row) and `updater-core.md` (recovery). `CoreUpdateHistory`'s comment now covers a kept older reinstall, which is counted as a failure of the applied version.

## Review

**Pass 1 (Production Readiness):** four Important findings, all fixed.
- The keep path showed no status, and left a staged payload to be applied again.
- An old journal with a readable Core was untested.
- A same-version reinstall was still overwritten. This was fixed with the `bootstrap=` line.

Also fixed: the mid-overlay case (M-4), stale docs, and more cases: an older reinstall, a reinstall at the backup's version, a prerelease with build metadata, and a writer-to-reader round trip.

The reviewer's later "no restore test with this Bootstrap's identity" was already covered by `Apply_ANewCoreThatDidNotStart_IsRolledBack_WithItsDeletedFilesRestored`. Mutation checks prove it: with the check forced off, 8 tests fail; with any `bootstrap=` line counted as proof, 5 fail.

**Pass 2:** applied, except `Contains`, which binds to the span overload on C# 14 and does not compile for `SemVersion?` (CS8631), so `Any` stays.

**Drafts:** DRAFT-002 (the journal does not record the install folder) was archived. The `bootstrap=` line covers every release case. What remains is a developer switching between a Release dev deploy and a bundle from the same commit mid-failure, which is not worth another frozen line.

## Verification

- Standard verification on 2025, 2026 and 2027: 1748/1748 each, 0 warnings, format clean.
- **Revit smoke on 2025, 2026 and 2027, before and after Pass 2:**
  - Leg A: `applied=0.0.1` and a stale "was installed" status line.
  - Leg B: the same version, written by another Bootstrap, ending `start-failed`.
  - Both legs PASS on every year: the install was kept and byte-identical, nothing was restored, no `core.apply` was left, and Core started all 21 steps.
  - The Output block showed the kept-Core line after the stale one.
  - The 2025 close timeout was Enscape's `OnShutdown` dialog (TASK-165).
<!-- SECTION:FINAL_SUMMARY:END -->
