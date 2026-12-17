---
id: TASK-291
title: Warn when re-staging a module version that crashed Revit
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T17:06:10Z'
updated_date: '2026-12-17T00:54:43Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: low
ordinal: 41800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-178 (Pass 1 review). After a start-up rollback away from a version, nothing stops the user staging that same version again; its crash marker keeps it out only while the marker survives (a returned call of that version clears it). Idea: Update Modules notes a version that left a crash marker before offering it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Update Modules and the start-up notice name an offered module version that left a crash marker here (its id, version and the call running when Revit stopped), and say it is not selected
- [x] #2 That row starts unchecked in the Updates window, also when opened for that one module, and can still be checked and applied
- [x] #3 A marker for another version (the installed one, or an unreadable marker naming no version) or another module changes nothing
- [x] #4 Headless tests in UpdatePlannerTests and UpdateSelectionTests, seen failing first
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
Self-approved under the owner's delegation (decision 2026-12-17: build for 1.0). Finding: a start-up rollback away from a version that crashed Revit restores the old version, whose returned calls clear only markers of their own version, so the crashed version's marker survives while the old one runs. The start path stays safe (the marker keeps that version out at the next start, and its apply rolls back), but Update Modules offers the crashed version again, preselected, and an in-session apply loads it at once. Task 1 (Standard, Radberi-TDD): UpdatePlanner.Plan/CheckAndPlanAsync take the year's crash markers; a module row whose GUID and offered version match one gets StoppedRevitHere set, SelectedByDefault false and a plan note; Describe() says so; UpdateSelection keeps it unchecked even for onlyModule. Task 2: ModuleLoader.ReadCrashMarkers(), passed from UpdateModulesFlow and the start-up check (snapshotted on the UI thread before Task.Run, as installed is). Verify R25/R26/R27, format; review inline against updater.md and updater-sources.md.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-178 finish): Ideas, post-v1, low. Re-staging a crashed version needs a deliberate user action, and the next start keeps it out again only if its marker survived.

Owner decision (2026-12-17, working through the decision tasks together): build it for 1.0. First establish how long the crash marker lives after a start-up rollback; ACs to write at planning.

Red: 5 behaviour tests failed against a stub (the property and parameter added, unused); the 3 'changes nothing' cases passed throughout. Green: 93/93 updater tests, then verification R25/R26/R27 2231/2231 each, zero warnings, format and docs clean. Inline review against updater.md and updater-sources.md: the markers are snapshotted on the UI thread beside the installed snapshot (the background task never touches the loader); the planner stays pure; the wording is in the planner beside the failed-Core notes; the start-up notice, the notify-only dialog and the Updates window show it through their existing note paths. No Revit smoke: the change is in the Revit-free planner, and both callers only pass the markers on. Learning capture: nothing to record. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Update Modules no longer offers again, ticked, a module version that crashed Revit here. After a start-up rollback the crashed version's crash marker survives (the restored version's calls clear only their own version's markers). The update plan now reads the year's markers: a row whose offered version matches one starts unticked, also when the window opens for that module alone, and a note names the version, the call that was running and the marker. The start-up notice and the notify-only dialog say the same. The user can still tick it. A marker for another version, an unreadable one or another module's changes nothing. Docs: installation.md (Update all) and module-authoring.md (recovering from Error). Tests: 9 new headless tests in UpdatePlannerTests and UpdateSelectionTests.
<!-- SECTION:FINAL_SUMMARY:END -->
