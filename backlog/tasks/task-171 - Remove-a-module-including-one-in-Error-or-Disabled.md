---
id: TASK-171
title: Remove a module, including one in Error or Disabled
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:00Z'
updated_date: '2026-12-11T02:22:23Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-161
  - TASK-168
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: feature
ordinal: 33100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-46: users need to remove a module, including one in Error or Disabled, from Module Management rather than by deleting folders per year. The guaranteed fallback is N-48 AC#2's documented per-year steps.

- **Tier (after decisions):** should-v1 · V1-46 · Size M · Phase P2 · Owner legs: AC#4
- **Depends on:** N-06, N-13 (its AC#7 `ModuleRowModel`, D-18)
- **Decisions applied:** decision-004 (AC#4 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-15 (04 T-17, UL-18; 02 G-20; 01 P-D10, P-C09; 03 CQ-28)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every Module Management row has Remove; after confirmation an Active module is unloaded and its folder moves to a year-scoped `Staging\removed\`, its panels stay hidden, and it does not load at the next start
- [x] #2 A locked folder is staged for removal, and the start-up reconciler finishes it (headless)
- [x] #3 The shared data directory is kept unless the user opts in, with a note that it is shared across years
- [x] #4 Smoke-window leg, listed in N-26's checklist (decision-018), on 2025, 2026 and 2027: remove an Active module and an Error module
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
**Design calls (minor, recorded on the task):**
- Remove moves the module folder to `{year}\Staging\removed\{guid}-{unix ms}`, a same-volume rename. The next start
  deletes everything in `removed\`, best effort; there is no undo UI (YAGNI).
- A folder that cannot be moved now (a file open in it) is **pending**: a marker `Staging\removed\{guid}.pending`
  (the folder's name under the modules directory, containment-checked on read) plus the GUID in the year's
  disabled list, so it cannot load at the next start even if the move fails again. The start-up reconcile step
  finishes pending removals first, under the staging lock, then drops the GUID from the disabled list.
- Remove takes the staging lock (another same-year Revit may be settling updates) and also discards a staged update
  of that GUID (`Staging\{guid}`), which would otherwise reinstall it at the next start. A module whose last start-up
  update is still journalled is refused ("restart Revit first").
- The record leaves the loader's list; its panels stay hidden (Revit cannot remove buttons in session, as for Disable).
  Reinstalling it in the same session is a first install, staged for the next start (existing behaviour).
- The shared data directory (`%APPDATA%\RadKit\Revit\Data\{id}`, every year) is kept unless the confirmation's
  check box is ticked; the dialog says it is shared by every Revit year.

**Task 1:** `ModuleRemoval` (Core/Updates): move or mark pending, discard a staged update, finish pending at start,
prune `removed\`, delete the data directory.
**Complexity:** Complex · **Skills:** Radberi-TDD · Rules: updater.md, loader-gate.md (containment)
**AC:** headless tests for: moved; locked → pending marker; finish pending (moved, still locked, marker outside the
modules directory refused); prune; staged update discarded; journalled refused; data directory deleted only inside the root.

**Task 2:** `ModuleLoader.RemoveModule` + `App.RemoveModule` + the start-up hook.
**Complexity:** Complex · **Skills:** Radberi-TDD · Rules: loader.md
**AC:** headless (ModuleLifecycleTests fakes): Active → panels hidden, unloaded, folder moved, record gone, disabled
list clean; Error holding code → released first; Disabled → moved, removed from the disabled list; pending → in the
disabled list; ReconcileStagedUpdates finishes pending removals before the module scan.

**Task 3:** Module Management: Remove on every row (Danger), a TaskDialog confirmation with the data check box,
the result in the Output window; the texts in a pure class with headless tests.
**Complexity:** Standard · Rules: wpf.md (no Primary), ui-service.md

**Task 4:** In-Revit integration test: remove the Active Happy fixture → folder moved, ALC collected, record gone.
**Complexity:** Standard · Rules: integration-testing.md

**Task 5:** Docs: installation/user docs (Remove, the data folder), rc-checklist leg (AC#4), TASK-146 note.
**Complexity:** Trivial

**Task 6:** Validation: standard verification (3 years); in-Revit tier (3 years); smoke on 2025/2026/2027 run by
Claude (remove an Active and an Error module; files and log checked).
**Task 7:** End-of-plan review: Pass 1 (Radberi-ProductionReadiness); Pass 2 if > 200 changed lines.
**Task 8:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Order call (2026-12-10): taken after TASK-213 and TASK-241 (same ordinal), because it builds on the Error-module release in PR #124 (TASK-207/271), which is held for the in-Revit checks.

Done so far: Tasks 1-5. Headless: ModuleRemovalTests 13, RemoveModule loader tests 6, ModuleRowModel/ModuleRemovalText tests (all mutation-checked). In-Revit 2026: 45/45 incl. Remove_ActiveHappyModule_MovesItsFolderOut_CollectsTheAlc_AndForgetsIt. Smoke leg 171-1 (pending removal finishes at start-up): PASS on 2025, 2026, 2027.

Review Pass 1 (all valid, fixed in cb90e90/c85f5af): C1 Remove keyed by GUID would remove the original when Remove was clicked on a duplicate copy's row; now by folder, with OwnsGuid/OwnsIdentity gating GUID-keyed state and data deletion. I1 every row removable. I2 cross-volume via ConsumeModuleFolder, prune via TryDeleteLeftover. I3 pending marker checks the folder's GUID, stale markers dropped, Enable cancels. M1-M6 fixed. Re-check: all resolved; it caught a stale in-Revit test call (fixed). Pass 2: 7 simplifications applied after 2 pinning tests (eae1883). Drafts: TASK-300 (Mop-up), TASK-301 (Bug Fixes), both post-v1 low. Learning: loader.md Module identity line + history.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-11T01:20:01Z

---

Paused at Task 6 (Revit smoke) for a release-threat bug: opening Module Management with a scrollbar crashes Revit (WPF-UI SymbolIcon, DefaultIconFontSize missing at app scope). Resume from: merge the fix, rerun scratchpad leg171 (interactive Remove of Active + Error modules) on every year, then Task 7 review.

---

created: 2026-12-11T01:42:57Z

---

Resumed from the Revit smoke after TASK-298 (#130) merged into the branch.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management has Remove (Danger) on every row, whatever its state. Remove acts on the clicked row's own folder: it asks first (with an unticked 'Also delete its settings, which every Revit year shares' box, offered only when the module's GUID and id are its own), stops the module as Disable does (shared StopActive), and moves its folder to Staging\removed\, which the next start deletes. Across volumes it renames to .radkit-consumed-* and then deletes, so a folder is never half-deleted. A held file makes an owned module's removal pending (marker plus disabled list), finished by the start-up reconcile before the scan; the marker acts only if the folder still declares that GUID, and Enable or a later Remove cancels it. A duplicate folder or one whose manifest never read is removed by folder only and never touches the original's staged update, disabled entry, commands or settings. Refusals (journalled update, folder outside Modules, staged update not discardable) happen before the module stops. Review Pass 1 found that Remove on a duplicate's row would have removed the original; fixed and re-checked. Pass 2 applied 7 simplifications. Verification: standard on 2025/2026/2027 (1482 tests each, 0 warnings, format clean); in-Revit 2026 46/46 (incl. ALC collected after Remove); smoke 171-1 PASS on all three years; interactive Remove leg (Active plus Error module, settings kept and deleted, restart) passes on all three years. Drafts: TASK-300 (Mop-up), TASK-301 (Bug Fixes), both post-v1 low. Learning: loader.md 'Module identity'.
<!-- SECTION:FINAL_SUMMARY:END -->
