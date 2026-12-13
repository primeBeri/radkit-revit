---
id: TASK-263
title: >-
  A confirmed Core apply whose clean-up keeps failing leaves a backup a later
  apply reuses
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T01:53:11Z'
updated_date: '2026-12-12T13:09:45Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
ordinal: 33580
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-255 (Pass 1 review, out of scope, pre-existing). When ConfirmStart journals confirmed but cannot delete core.apply (a scanner holding a file) and the clean-up at later starts keeps failing, core.apply\backup stays; the next ApplyValidated reuses that folder without clearing it, so a rollback could restore files from two versions back (CoreStagedUpdate.cs:300-311). Bootstrap-frozen: check whether a Core-side clean-up of a confirmed apply folder is safe, or document.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Core apply that finds a core.apply folder left by an earlier settled apply clears it before journalling begin, so its backup holds only files from the version being replaced
- [x] #2 When that folder cannot be cleared (a file held), the start applies nothing: the staged Core stays for a later start, and the log and bootstrap.status say why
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
Self-approved (owner's standing delegation; usage floor ok, 19% left).
1. (Standard, TDD; updater-core.md) ApplyValidated clears a leftover core.apply before journalling begin. RecoverInterruptedApply has already settled its journal (it returns true even when its own delete fails), so the folder is provably stale. If the clear fails, nothing is applied this start: the staged Core is kept, the log says why, and bootstrap.status says the update waits. The journal is left as recovery found it, so the next start settles it again (idempotent). Tests first, with a backup file held as a scanner holds it: the apply is held back; released, it applies with a clean backup; a later rollback restores nothing from two versions back.
2. Standard verification on 2025, 2026 and 2027. Bootstrap-internal file logic, covered headless, so no bundle or smoke tier.
3. Inline self-review against updater-core.md.
4. Learning capture: one clause in updater-core.md's apply protocol.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-255 finishing): m-19, should-v1, Low. Pre-existing, needs a clean-up that keeps failing across starts; Bootstrap-frozen, so a Core-side guard or documentation.

Done 2026-12-12: ApplyValidated clears a leftover core.apply before journalling begin; if a file is held, it applies nothing (staged kept, log and bootstrap.status say it waits). Two headless tests, seen failing first. Standard verification: 1790/1790 on 2025, 2026 and 2027; format clean. No bundle or smoke tier (Bootstrap-internal file logic, reached headless). Inline self-review covered a partial delete (journal lost: read as begin, which only discards), the cost to an ordinary start (none) and Bootstrap dependencies (none added). updater-core.md has one new clause.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-263: a Core apply never reuses a backup that a settled apply left behind

**Bug (pre-existing, found in TASK-255's review).**
- Start-up recovery settles an earlier Core apply: it keeps a confirmed one, or restores a failed one. It then deletes `Staging\core.apply`.
- If that delete keeps failing (a virus scanner holding a file), the folder and its `backup\` stay.
- The next Core update wrote its backup into that same folder without clearing it. A rollback of that update could then restore files from two versions back, such as a file the intervening version had dropped.

**Fix, in the Bootstrap's `ApplyValidated`.**
- Before journalling `begin`, the apply clears any `core.apply` that recovery left. Recovery has already settled that folder's journal, so the folder is provably stale.
- If a file is still held, this start applies nothing.
  - The staged Core stays for a later start.
  - The log says why, and `bootstrap.status` tells the user the update is waiting.
  - The old journal is left as recovery found it, so the next start settles it again. That is idempotent, and a partial delete that loses the journal is read as `begin`, which only discards.
- This changes Bootstrap internals only. The Bootstrap↔Core contract is untouched, and the change costs nothing at an ordinary start.

### Test plan
- New headless tests, both seen failing first. Each holds a backup file the way a scanner holds it.
  - With the file held, nothing is applied, the staged Core is kept, and the waiting message is shown.
  - Once the file is released, the update applies. When it then fails to start, the rollback restores the replaced version and nothing from two versions back.
- All 120 core-update and Bootstrap tests pass, including "a confirmed start whose backup could not be deleted is never rolled back".
- Standard verification on 2025, 2026 and 2027.
- The bundle and smoke tiers are not needed: the change is file logic inside the Bootstrap, fully reached headless. No manual checks are owed.
<!-- SECTION:FINAL_SUMMARY:END -->
