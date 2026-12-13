---
id: TASK-330
title: >-
  Smoke: leg 162-4 leaves a crash marker that keeps 162-5's update out, so 162-5
  fails after it
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T19:56:18Z'
updated_date: '2026-12-13T01:35:04Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33636
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-293 (smoke run). Clear-SmokeState never removes %LOCALAPPDATA%\RadKit\Revit\{year}\Loading markers. Leg 162-4 kills Revit inside the 1.0.4 update, leaving a0260000…0001-{pid}; only a version's returned call clears its markers (TASK-178), and 1.0.4 never returns. Leg 162-5 stages 1.0.4 again, so the marker keeps it out at load (AfterLoad rollback, 'Revit stopped while its OnRevitStartup was running'): the restored panel is built with the ribbon, and the 'waits for a restart' line and the absent panel both fail, on 2025, 2026 and 2027. The legs predate TASK-178's markers (TASK-217 on 2026-12-09; TASK-178 on 2026-12-10). Fix: Clear-SmokeState (or the leg's cleanup) removes the smoke fixture's markers for the year, and Assert-SmokeClean checks none is left.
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
1. RadKitSmoke.psm1: Get-SmokePaths gains LoadMarkers (%LOCALAPPDATA%\RadKit\Revit\{year}\Loading); Get-SmokeLoadMarkers lists a fixture's markers ({guid:N}-{pid}); Clear-SmokeState removes them; Assert-SmokeClean refuses a run over one; the end-of-leg cleanup check counts them. 2. Proof: a scripted check against a throwaway LOCALAPPDATA, red on master's module, green after; then legs 162-4 and 162-5 together on every year, the symptom. 3. README row; inline self-review (one Standard task).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-293 finish): Bug Fixes, should-v1, low. The RC smoke runs these legs, so a false FAIL there costs a diagnosis each time. Workaround until fixed: delete the smoke fixture's a0260000…0001-* markers under each year's Loading folder, or run 162-5 alone (-Leg 162-5): it passed on 2025, 2026 and 2027 that way on 2026-12-12.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The smoke tooling now cleans up Core's crash-on-load markers (TASK-178). Leg 162-4 ends Revit inside the 1.0.4 update, leaving the Happy fixture's marker, which only a returned call of that version clears; 162-5 then staged 1.0.4 again, the marker kept it out at load, and 162-5 failed on every year. Get-SmokePaths gains LoadMarkers; Get-SmokeLoadMarkers lists a fixture's markers by GUID; Clear-SmokeState removes them after each leg; Assert-SmokeClean refuses a run over one; the end-of-leg cleanup check counts them. Proof: a scripted check against a throwaway LOCALAPPDATA failed on the old module (refusal and removal both missing) and passes now, keeping another module's marker; legs 162-4 then 162-5 PASS on 2025, 2026 and 2027, with the year rows PASS and no marker left. README updated. No product code changed, so the headless suite and CI's matrix are unaffected; inline self-review (one Standard task).
<!-- SECTION:FINAL_SUMMARY:END -->
