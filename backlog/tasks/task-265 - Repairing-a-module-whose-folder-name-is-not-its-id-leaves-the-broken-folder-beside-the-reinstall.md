---
id: TASK-265
title: >-
  Repairing a module whose folder name is not its id leaves the broken folder
  beside the reinstall
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T02:31:44Z'
updated_date: '2026-12-16T07:59:47Z'
labels:
  - post-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-168 (Pass 1, out of scope, pre-existing). A repair of a module whose module.huml no longer parses that is staged for the next start (its code is still loaded: HoldsLoadedCode) cannot be matched to its folder by GUID at reconcile, so it installs into Modules\{id}; when the broken folder has another name (a hand-copied module), it stays alongside and loads as an Error row. The in-session path uses record.DirectoryPath and is fine. Modules RAD·kit installs live in Modules\{id}, so only hand-copied folders are affected. Fix idea: record the target folder with the staged copy (a sidecar), or let reconcile match an unparseable folder through the loader's last-parsed manifest.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A repair staged for restart lands in the broken module's own folder, or the broken folder is replaced, so one folder holds the module (headless reconcile test)
- [x] #2 The record call runs in UpdateModule and UpdateInactiveModule before any exit that leaves the update staged; a remembered folder is used only if it is directly in Modules and its module.huml exists but does not parse (headless guards: another module, no manifest, outside, nested, missing)
- [x] #3 The sidecar goes with its staged update (applied, discarded) and an orphan is swept at reconcile (headless)
<!-- AC:END -->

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
Task 1 (Complex, TDD): UpdateStaging.RememberInstalledFolder writes Staging/{guid}.target (best-effort); ApplyStaged falls back to RememberedBrokenFolder when no folder shows the GUID; Reconcile deletes it after each apply and sweeps orphans; DiscardStaged deletes it. ModuleLoader.UpdateModule/UpdateInactiveModule record record.DirectoryPath first. Premise narrowed (minor call): reachable when a module.huml breaks after start-up, so the record still has its manifest and the update finds it by GUID; a folder broken since start-up is never matched, as nothing names its GUID. Tests: end-to-end ModuleLifecycleTests (Error module holding code, manifest broken, UpdateInactiveModule staged, Reconcile lands in the hand-named folder) and UpdateStagingTests (lands; 5 guard cases; sidecar lifecycle); red 2 before. updater.md line. Task 2: validation R25/R26/R27 + format. Review: Pass 1 ProductionReadiness agent (Complex). Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Pass 1 review (ProductionReadiness agent), findings and decisions:
- I1 (Important): Reconcile deleted the .target after every apply, including Skipped (folder in use, or a swap undone next start), whose staged copy retries next start; the retry then installed beside the broken folder. Fixed: no per-apply delete; SweepRememberedFolders removes a .target only once its staged copy is gone. Test Reconcile_AnApplySkippedForAFolderInUse_KeepsTheRememberedFolder_ForTheRetry: red with the old delete put back, green after.
- M1: the sweep is best-effort (try/catch, logged), like SweepOrphanedBackups. Fixed.
- M2: the folder is recorded after StageFromZip releases the lock, so another same-year Revit starting in that gap could apply without it. Accepted: part of the existing TASK-172 window; that case falls back to the old behaviour.
- M3: rule wording narrowed to 'as soon as the update finds its record'.
- M4: the .target is capped at 4 KB, and a module.huml that cannot be read (locked) is not counted as broken. Fixed.
- M5: {guid}.target added to the layout in updater.md and the UpdateStaging class doc. Fixed.
- Test gaps: a .radkit-incoming-* case added to the guard theory. The waits-branch case is covered by the same keep-while-staged condition the I1 test pins (a draft test of it was tautological and dropped). The Active unload-timeout variant was not added: it is the same call, placed before every exit.

Validation: R25/R26/R27 0 warnings, headless 2081/2081 each before the rebase onto #59, 2084/2084 after (floor 2084); format clean. Smoke on 2025, 2026 and 2027: leg 162 (start-up updates, the reconcile path) PASS. In-Revit tier: not run (reconcile and the loader's update entry points are headless-tested with real files; no Revit-bound code changed). Learning capture: updater.md GUID-match line and layout. No drafts: the review's out-of-scope note (the TASK-172 window and the unguarded journal enumeration) is existing, known ground.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module update that has to wait for a restart now lands in the module's own folder, even when that folder's `module.huml` broke after start-up and the folder isn't named after the module's id. Before, it installed beside the broken folder, which then loaded as an Error row.

## What changed
- **The fault, narrowed (minor call).**
  - The case: a module whose `module.huml` breaks after start-up still has a record holding the manifest it read then. So an in-session update finds it by GUID.
  - The trigger: the update can't swap in session (an unload timed out, its code is still held, or its folder is in use), so it stays staged for the restart.
  - At the restart, reconcile finds folders by the GUID in `module.huml` on disk. The broken one has none, so the update went into `Modules\{id}`. A hand-copied folder under another name stayed beside it as an Error row.
  - A folder broken since start-up is never matched; nothing names its GUID.
- **The fix.**
  - **Recording the folder.** `UpdateModule` and `UpdateInactiveModule` call `UpdateStaging.RememberInstalledFolder`, which writes the record's folder to `Staging\{guid}.target`. They do this as soon as they find the record, before any exit that leaves the update staged.
  - **Using it at reconcile.** Only when no folder shows the GUID, and only if the recorded folder:
    - sits directly in Modules;
    - is not a transient `.radkit-*` folder;
    - has a `module.huml` that can be read but does not parse.

    Anything else is never replaced: another module, no module, outside, nested, gone, or only locked. The apply then goes through the same journalled transaction, backup and rollback as before.
  - **Its lifetime.** The `.target` file lives as long as the staged copy. A skipped apply, such as a folder in use, keeps it for the next start's retry, and a sweep at reconcile removes it once the staged copy is gone. `DiscardStaged` removes it too. It is capped at 4 KB and written best-effort; without it, reconcile installs as before.
- **Docs.** `updater.md` gains the GUID-match fallback and the layout entry. The `UpdateStaging` class doc lists the new file.

## Review (Pass 1, production-readiness agent)
- **I1 (Important), fixed:** reconcile deleted `.target` after every apply, including a Skipped one, so the retry installed beside the broken folder after all. A sidecar is now kept while its staged copy exists. Its test was red with the old delete put back.
- **M1, fixed:** the sweep is best-effort.
- **M3, fixed:** the rule's wording is narrowed.
- **M4, fixed:** a size cap, and a locked `module.huml` isn't counted as broken.
- **M5, fixed:** the layout docs.
- **M2, accepted:** the folder is recorded after staging releases its lock. If another same-year Revit starts in that gap, the update falls back to the old behaviour. This is part of the existing TASK-172 window.

## Tests
- **End to end, headless:** an Error module still holding its code, in the folder `HappyFixtureModule` (its id is `radkit.test.happy-fixture`), with its manifest broken after load. `UpdateInactiveModule` leaves the update staged, and `Reconcile` lands it in that folder; no other folder is created.
- **`UpdateStagingTests`:**
  - The update lands in the recorded folder.
  - Six cases where the recorded folder is not used.
  - A Skipped apply keeps the sidecar for the retry.
  - The sidecar goes on discard, and an orphan is swept.
- **Red before the fix:** the two landing tests, and the I1 test.
<!-- SECTION:FINAL_SUMMARY:END -->
