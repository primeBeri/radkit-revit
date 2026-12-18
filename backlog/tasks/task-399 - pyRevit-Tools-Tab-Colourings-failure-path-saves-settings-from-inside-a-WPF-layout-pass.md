---
id: TASK-399
title: >-
  pyRevit Tools: Tab Colouring's failure path saves settings from inside a WPF
  layout pass
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T14:56:34Z'
updated_date: '2026-12-18T16:37:54Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
priority: low
ordinal: 41765
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.11 (Production Readiness review, out of scope). In radkit-module-pyrevit-tools, TabColourer.Guard's layout-pass branch runs onFailed (ToolsModuleEntry.SaveColouringOff), which writes settings.huml from inside Revit's main-window LayoutUpdated. Bounded (once per failure), but file I/O inside a layout pass should be posted out of it (Dispatcher.BeginInvoke at Background priority). Pre-existing since TASK-350.05.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 TabColouring's failure path no longer writes settings.huml inside a WPF layout pass: the save is posted out of it, and still happens once per failure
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
Self-approved (standing delegation). radkit-module-pyrevit-tools, branch feat/task-399-save-out-of-layout from feat/task-403-deep-purge-workshared, local only. (1) Red first in the in-Revit tier (TabColourer is behind the load wall): AFailedLayoutPass test asserts no failure report right after the failing passes, then exactly one once the dispatcher has run its Background work. (2) TabColourer.Guard: on the layout-pass branch post the onFailed report with Dispatcher.BeginInvoke at Background priority; the API-context branch stays synchronous. (3) In-Revit TabColouring suite on 2025, 2026 and 2027; headless suite; format.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
radkit-module-pyrevit-tools de9758a on feat/task-399-save-out-of-layout (stacked on feat/task-403-deep-purge-workshared; local, not pushed). Red first: in-Revit AFailedLayoutPass on 2026 failed 'not reported inside the layout pass, Expected 0 But was 1'. Fix: Guard's catch, layout-pass branch, takes the root's Dispatcher before DetachLayout and posts ReportFailure at Background priority (synchronously only if there is no root); the API-context branch reports synchronously after Stop as before. ReportFailure keeps the try/catch that logs a failed save as a Warning. The posted delegate holds the module only until the next Background slot, so it does not pin an unload in practice. Verification: in-Revit TabColouringTests 7/7 on 2025, 2026 and 2027 (Release R2x); headless 347/347 on R25, R26, R27; 0 warnings each year; dotnet format clean. Docs: none needed (behaviour change is internal). Learning capture: nothing passes the admission test.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T15:00:49Z

---

Triaged from TASK-350.11 (2026-12-18): should-v1, low; pre-existing since 350.05, bounded to one write per failure.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Tab Colouring's failure path no longer saves settings.huml inside WPF's layout pass. When reading Revit's tab types fails during LayoutUpdated, TabColourer still logs once, puts the tabs back and stops, but posts the 'save colouring as off' report to the dispatcher at Background priority, so it runs straight after the pass, once per failure. A failure inside a Revit API context reports synchronously as before. Test first in the in-Revit tier (TabColourer is behind the load wall): the test asserts no report inside the passes and exactly one after the dispatcher drains. Verified: in-Revit 7/7 on 2025/2026/2027, headless 347/347 on R25-R27, 0 warnings, format clean. Module commit de9758a, local only.
<!-- SECTION:FINAL_SUMMARY:END -->
