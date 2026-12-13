---
id: TASK-211
title: >-
  Cross-volume apply: a crash while deleting the consumed staged directory can
  re-apply an incomplete copy
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T13:03:04Z'
updated_date: '2026-12-10T15:18:57Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: medium
ordinal: 32410
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-162 (Pass 1 review, IMPORTANT 4; this behaviour existed before TASK-162). Where: UpdateStaging.MoveIntoModulesDirectory, cross-volume branch (copy to .radkit-incoming, rename to the target, then Directory.Delete(stagedDir)), together with RecoverAfterBackup.
Scenario (the modules directory on a different volume from %APPDATA%):
1. Revit dies during Directory.Delete(stagedDir).
2. Next start: the journal says backup-done and the staged directory still exists. The undo quarantines the complete new target and restores v1, which is correct.
3. The apply loop then re-applies the half-deleted staged directory. ReadValidManifest checks only module.huml, the main assembly and the entry type, so a deleted dependency DLL passes.
4. If that dependency is first touched after OnRevitStartup, the commit deletes v1's backup and the installed module is incomplete.
Fix: before deleting a consumed source, rename it to .tmp-consumed-{guid} inside the staging root (an atomic rename on the same volume). SweepLeftovers then removes it, and a half-deleted directory never looks like staged content.
Not reproducible on a single-volume test machine: it needs a seam over the volume check (UpdateStaging.AcrossVolumes) or a second volume in CI.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A consumed cross-volume source is renamed to a swept .tmp-consumed-* name before any file in it is deleted; a delete that stops partway leaves no folder under a staged name
- [x] #2 Reconcile never re-applies a partly deleted source: with the journal at backup-done and only a consumed leftover, v1 is restored, nothing is applied, and the leftover is swept
- [x] #3 Headless tests cover both, through a cross-volume seam that needs no second volume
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
**Problem.** When the modules folder is on another volume from `%APPDATA%`, `MoveIntoModulesDirectory` (UpdateStaging)
copies the staged `{guid}` folder through `.radkit-incoming-*` into the target and then runs
`Directory.Delete(stagedDir)`. If Revit dies during that delete, the next start finds the journal at `backup-done` and
a half-deleted `Staging\{guid}`. The undo correctly restores v1, but the apply loop then re-applies the half-deleted
folder. `ReadValidManifest` checks only module.huml, the main assembly and the entry type, so a missing dependency
passes, and the commit later drops v1's backup.

**Fix.** After the copy reaches the target, rename the consumed source to `.tmp-consumed-{guid:N}` beside it. That's
an atomic rename on its own volume, and the name is one `SweepLeftovers` already removes from the staging root. Then
delete that folder best-effort.
- A partly deleted source then never carries a staged name, and its leftovers are swept.
- The same helper serves the backup restore (also in the staging root). Its recovery already tolerates a leftover,
  and now never sees one.
- If the rename itself fails (a file in it is held open), the source is still whole. Throw as today: the caller's
  undo runs, and no file has been deleted.

**Task 1:** Rename, then delete, the consumed cross-volume source
**Complexity:** Complex (updater apply path)
**Skills:** Radberi-TDD
**Description:**
- `UpdateStaging.cs`: split the cross-volume branch of `MoveIntoModulesDirectory` into an internal
  `CopyIntoModulesDirectory(source, target, guid)`, the test seam (no volume flag, no static state). It ends with
  `DeleteConsumed(source)`: rename to a `.tmp-consumed-*` sibling, then `TryDeleteDirectory`.
- Headless tests in `UpdateStagingTests`. A read-only file makes the delete fail partway, deterministically:
  - Red first: today the delete throws and leaves a half-deleted `{guid}` folder.
  - After the fix: the target is complete, `{guid}` is gone, and the leftovers sit only under `.tmp-consumed-*`.
  - A state test: journal `backup-done`, a `.tmp-consumed-*` leftover with module content, and no staged folder.
    Reconcile restores v1, applies nothing and sweeps the leftover.
  - A rename that fails (a file opened without delete sharing) throws, and the source stays whole.

Rules: `updater.md`, `loader.md` (test seams).
**Acceptance Criteria (added to the task):**
- #1 A consumed cross-volume source is renamed to a swept `.tmp-consumed-*` name before any file in it is deleted;
  a delete that stops partway leaves no folder under a staged name.
- #2 Reconcile never re-applies a partly deleted source: with the journal at `backup-done` and only a consumed
  leftover, v1 is restored, nothing is applied, and the leftover is swept.
- #3 Headless tests cover both, through a cross-volume seam that needs no second volume.

**Task 2:** Validation
- Standard verification on R25/R26/R27.
- No Revit leg. The only local volume is C:, the cross-volume branch is unreachable here, and the same-volume path
  is unchanged. Recorded on the task; the owner's clean VM can add a second-volume leg at an RC if wanted.
- `updater.md`'s staging layout line names `.tmp-consumed-*`.

**Task 3:** End-of-plan review: it has a Complex task, so Pass 1 by the `Radberi-ProductionReadiness` agent.
**Task 4:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification at fab6cc1 (merged with master 7fc633f): standard R25/R26/R27 1333/1333 each, 0 warnings, samples, format. Tests (UpdateStagingTests, TASK-211 region): a partial delete (read-only file) leaves no staged name, red before; a failed rename (held file) throws and deletes nothing, red before; the restore leg through the seam; backup-done with only a consumed leftover restores v1, applies nothing, sweeps it; the sweep removes read-only leftovers, red before. AC#3 caveat (review M3): the seam is the cross-volume branch called directly; the AcrossVolumes -> CopyIntoModulesDirectory dispatch in Begin and RollBackApply is read, not run, as no static volume flag was added. No Revit leg (Claude's call): the PC's only local volume is C: (H: and Z: are network drives, not used for a smoke), so the branch is unreachable; the same-volume path is unchanged. Optional for an RC on the owner's clean VM: modules folder on a second volume, update in session and at start-up, check no Staging\{guid} or .tmp-consumed-* remains after the next start. Pass 1 (review211): I1 rule text fixed; M1 read-only sweep, M2 rename retry, M3 restore-leg test, M4 separator trim, re-check N1 applied; N2/N3 noted. Drafts: UpdateInactiveModule recovery -> TASK-283 (m-19, should-v1, 33597); modules-side in-place deletes -> TASK-284 (m-4, should-v1, 32415); orphaned backups archived as a duplicate of TASK-212 (note appended); shared modules folder sweep -> TASK-285 (m-20, post-v1, 94410). Learning capture: updater.md bullet on DeleteConsumed and the layout line; history entry.

2026-12-10 (TASK-284): the cross-volume branch now has a Revit leg. With subst R: mapped onto %APPDATA%\RadKit\Revit and modules-directory set to R:\{year}\Modules (same files; .NET sees another root, so every staging/modules move takes the copy + consume route), TASK-162's legs 162-1..5 passed on 2025, 2026 and 2027, and every year row was clean (no .tmp-* or .radkit-* left). Script: scratchpad xvol284.ps1 (restores the config and removes R:).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
With the modules folder on another volume from %APPDATA%, a crash while an update deleted its consumed staged copy could leave a half-deleted Staging\{guid}. The next start re-applied it after undoing the swap, and could install a module missing a dependency.

The cross-volume copy now ends with DeleteConsumed. It renames the source to a .tmp-consumed-* sibling (atomic on its own volume, swept at every start), then deletes it best-effort, so a partial delete never sits under a staged name. A rename that fails, after three tries over about 200 ms, throws before any file is deleted, leaving the source whole for the caller's undo. The leftover sweep now also clears read-only files (File.Copy keeps the attribute), so a leftover can't persist for ever. The backup restore uses the same path.

Tested headless through CopyIntoModulesDirectory, the cross-volume branch called directly, since the dev PC has one volume. A read-only file stands in for the crash. No Revit leg: the branch is unreachable on this PC.

The review's out-of-scope findings became TASK-283, TASK-284 and TASK-285, plus a note on TASK-212.
<!-- SECTION:FINAL_SUMMARY:END -->
