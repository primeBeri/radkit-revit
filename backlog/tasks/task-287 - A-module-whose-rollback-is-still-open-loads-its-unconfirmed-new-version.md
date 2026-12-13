---
id: TASK-287
title: A module whose rollback is still open loads its unconfirmed new version
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T15:02:45Z'
updated_date: '2026-12-11T02:38:48Z'
labels:
  - bug
  - should-v1
milestone: m-4
dependencies: []
priority: medium
ordinal: 33150
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-284 (Pass 1 review, out of scope). If a rollback's quarantine of the new version cannot finish (a file held past the next start's retry; same volume, Directory.Move fails, or cross volume, the consume's rename fails), the journal stays at rolling-back, and the scan then loads the unconfirmed new version as Active. The loader has no 'journal still open, do not load' guard. Options: the scan skips (or marks Error with a clear message) a module whose GUID has an open journal; or recovery retries before the scan with a short wait. Pre-existing.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module whose GUID still has an open rolling-back or new-quarantined journal after start-up recovery is not loaded as Active; it shows a clear state saying the rollback finishes at the next start; headless test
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
**Design calls (minor, recorded on the task):**
- Guard only `rolling-back` and `new-quarantined` (the AC's two steps). `swap-done` is the normal state while an
  update is confirmed: the start-up apply and the in-session apply both load the new version with the journal at
  `swap-done`, so refusing it would break every update.
- Check in `LoadModule` itself, after the identity check and before the compatibility gate (so before any shadow
  copy or ALC). It then covers the start-up scan, Reload Modules, ReloadModule and Enable alike. A disabled module
  stays Disabled, because the disabled check comes first.
- Use a **side-effect-free** journal reader, `UpdateStaging.UnsettledRollback(stagingRoot, guid)`. `ReadJournal`
  deletes a malformed journal, and a scan must never change staging state. It never throws; an unreadable journal
  counts as not unsettled (logged), so a scan never fails over it.
- The loader learns the staging root as `internal string? StagingRoot`, defaulting to `UpdateStaging.DefaultRootFor(year)`
  when it has a year and null otherwise (null means no check). Tests set it.
- Message (Error, on the row and in the log): "Its update is being rolled back, but a file in its folder was in use,
  so the rollback could not finish. Close what uses the module's files and restart Revit: the rollback then finishes
  and the previous version loads."
Tasks: 1 UpdateStaging.UnsettledRollback (side-effect-free journal read); 2 ModuleLoader.StagingRoot + guard in LoadModule; 3 smoke leg task-287; 4 validation (3 years, in-Revit, smoke); 5 inline self-review; 6 learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Calls: guard only rolling-back/new-quarantined (swap-done is the normal confirm state of every apply); check in LoadModule so scan, Reload, Enable are all covered; side-effect-free journal reader (ReadJournal deletes malformed journals). Docs: no change; the module row's Error message is the user-facing explanation, and no user doc covers module rollbacks. Review: inline self-review (3 tasks, none Complex); it found the guard was off in every existing update test (no year so no StagingRoot), fixed by giving the lifecycle tests' loader their staging root: all 58 lifecycle tests, incl. 13 in-session updates and rollbacks, pass with it on. Learning capture: nothing to record (the swap-done trap is pinned by tests).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose update rollback could not finish (a file in its folder held open, so the journal stays at rolling-back or new-quarantined) is no longer loaded: its folder may hold the unconfirmed new version the rollback was removing. ModuleLoader.LoadModule checks UpdateStaging.UnsettledRollback (a read-only journal reader) after the identity check and before the gate, shadow copy and ALC, and the module is Error with a message saying to close what uses its files and restart Revit, after which the rollback finishes and the previous version loads. It covers the start-up scan, Reload Modules, Reload and Enable. swap-done is deliberately not guarded, since every apply loads the new version to confirm it. Verification: standard on 2025/2026/2027 (1494 tests each, 0 warnings, format clean); in-Revit 2026 46/46; new smoke leg 287-1 (rollback held open: Error, no load; released: next start restores 1.0.0 and quarantines 1.0.1) PASS on all three years; RC-03 lists it.
<!-- SECTION:FINAL_SUMMARY:END -->
