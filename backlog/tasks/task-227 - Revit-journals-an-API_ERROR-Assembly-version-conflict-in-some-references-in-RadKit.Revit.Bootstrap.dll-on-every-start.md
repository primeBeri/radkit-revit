---
id: TASK-227
title: >-
  Revit journals an API_ERROR 'Assembly version conflict in some references in
  RadKit.Revit.Bootstrap.dll' on every start
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T00:04:37Z'
updated_date: '2026-12-11T10:16:38Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33380
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-165 (late-load check, reading Revit journals for an unrelated Enscape shutdown failure). Every start on 2025.5, 2026.5 and 2027.3 journals: API_ERROR { : Assembly version conflict in some references in RadKit.Revit.Bootstrap.dll assembly }. It predates TASK-165 (master-era journals at 20:27, 21:15, 23:10 on 2026-12-08) and is absent in some sessions (e.g. the 2025 bundle start at 23:43, journal.0051). RAD·kit starts normally, so it looks cosmetic, but a support engineer reading a journal will see API_ERROR against RAD·kit. Likely cause to check: a reference of the Bootstrap (RevitAPI/RevitAPIUI from the Nice3point reference packages, or System.Runtime on the net8 build) whose version differs from the loaded one. Measure with the journal's surrounding lines and the Bootstrap's AssemblyRef table per year.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The entry's cause is measured and recorded: Revit lists each reference whose version differs from the preloaded one; RAD·kit's RevitAPI/RevitAPIUI (reference packages, x.0) always differ from the installed update, and on 2025/2026 the net8 Bootstrap's System.* 8.0 differ from the loaded 10.0
- [x] #2 docs/installation.md has a Troubleshooting section that says the entry is expected, why, and what a real start-up failure looks like
- [x] #3 No code change: both causes are by design (exact-version compare across a year's updates; the net8 Bootstrap of TASK-165), and Revit journals the same entry for Autodesk's own add-ins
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
Measure (journals on 2025.5, 2026.5, 2027.3; the entry's detail lines), then document in docs/installation.md › Troubleshooting. No code change.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-165): Bug Fixes, should-v1. RAD·kit starts normally, but an API_ERROR naming RAD·kit in every journal misleads support; cheap to explain or remove before 1.0. Ordinal beside TASK-225.

Measured 2026-12-11 (journals 0267/0656/0257): RadKit.Revit.Bootstrap.dll lists System.Runtime and nine other System.* 8.0.0.0 vs 10.0.0.0 plus RevitAPI/RevitAPIUI 25.0.0.0 vs 25.5.10.0 (2025) and 26.0.4.0 vs 26.5.0.0 (2026); on 2027 only RevitAPI/RevitAPIUI 27.0.0.0 vs 27.3.0.0. The same API_ERROR is journaled for Autodesk's AXMImporter.dll (2025) and AECDMTransmitter.UI.dll (2027) and for Enscape. Count per journal varies (1, 3, 5, 26). Plan self-approved under the owner's standing delegation.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T02:41:39Z

---

Priority low (Claude, 2026-12-09): cosmetic journal entry, RAD·kit starts normally; no data or start-up risk.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The journal entry is expected and cannot be removed, so it is now documented. `docs/installation.md` gains a Troubleshooting section that tells a support engineer it is harmless, why it appears, and what a real start-up failure looks like.

## Measured (journals on 2025.5, 2026.5 and 2027.3)
Revit's add-in loader lists every reference whose version differs from the one already loaded in the process:
- **RevitAPI and RevitAPIUI, on every year:** the reference packages pin an early release (25.0, 26.0.4, 27.0), and the installed Revit has its updates (25.5.10, 26.5, 27.3). No single build can match every update a customer runs.
- **`System.*` 8.0 against the loaded 10.0, on 2025 and 2026:** the Bootstrap targets net8 there on purpose (TASK-165), so a host below the .NET 10 floor can still load it and say what is missing.
- **Not specific to RAD·kit:** Revit journals the same API_ERROR for Autodesk's own AXMImporter.dll (2025) and Autodesk.Revit.AECDMTransmitter.UI.dll (2027), and for Enscape.

## Changes
- `docs/installation.md` › Troubleshooting: where RAD·kit's own log is and what to look for in it; the journal entry, its two causes, and how a real failure shows instead (an add-in error dialog, or no `Core startup complete` in the log).
- No code change.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean. Headless: 1635/1635 on 2025 and 2027. On 2026, 1634/1635: the known flake TASK-266 (`StagingLockTests.AHolderThatEndsWithoutReleasing…`), which passed 10 of 10 runs on its own and which this docs-only change cannot reach. The occurrence is recorded on TASK-266.
- **Learning capture:** nothing to record.
- **Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
