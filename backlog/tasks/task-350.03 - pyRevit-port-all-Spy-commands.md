---
id: TASK-350.03
title: 'pyRevit port: all Spy commands'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:08:03Z'
updated_date: '2026-12-17T22:45:00Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41730
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. pyRevit › Spy holds simple debugging tools (inspecting elements and the API); useful to module authors and a test of RAD·kit's Output window for structured, linked output.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every command in pyRevit's pyRevit › Spy group exists in the module, writing to RAD·kit's Output window with element links where pyRevit links elements
- [ ] #2 Headless tests cover their formatting logic; a smoke on every year runs each
- [ ] #3 The gap analysis lists each command and any gap it exposed
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Port pyRevit's pyRevit › Spy group (five commands) into radkit-module-pyrevit-tools on a local branch stacked on the Wipe branch (both edit module.huml; never pushed, owner decision 2026-12-17), as a Spy panel in the Project module (the single 'pyRevit for RAD·kit' panel is TASK-350 AC#1). Each listing is built from plain records into SpyLines (text, header, link, separator) with headless tests, red first; the commands only collect from Revit and render through IOutputChannel, WriteElementLink where pyRevit links. Gap analysis: a Spy section. Complex: ProductionReadiness Pass 1. Revit: load and run on 2025 and 2026 (no 2027 configuration until TASK-129).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-17 overnight (Claude): all five Spy commands are ported on branch feat/task-350.03-spy-ports of the local radkit-module-pyrevit-tools repository (3 commits, not pushed): List Elements (pyRevit's 32 listings), Find All Loaded Assemblies, Open Journals Folder, Open Current Session Journal, Open Current Project Central Log. 122 headless tests in the module (25 for Spy), red first; 2025 and 2026 warning-clean. Fixes over a straight port: Data Schema Entities reads values (pyRevit's removed DisplayUnitType prints None), External Services marks built-ins by GUID, Fill Grids reads foreground and background patterns (FillPatternId was removed in 2019), 64-bit Notepad++ is found. ProductionReadiness Pass 1: 0 Critical, 4 Important (family document traceback; the Output window's 5,000-line cap cut listings silently; Graphic Styles listed hundreds more styles than pyRevit, since pyRevit's hash test is an id test, checked in Revit 2026 on 1568 styles; a failed editor start was a traceback), 7 Minor; all fixed; re-review PASS. Revit: on 2025 and 2026 the module loads with the Spy panel and no warnings besides the known missing icons; on 2026 Find All Loaded Assemblies ran through Core's proxy (434 assemblies, 2.6 s) and List Elements opened its dialog. No listing has run in Revit: the dialog's rows cannot be selected through UI Automation (TASK-382). Gaps found: TASK-380 (name module load contexts), TASK-381 (Output emphasis, post-1.0), TASK-382. Owed for AC#2: a listing run on every year (after TASK-382), and 2027 after TASK-129.

Listing run (Claude, 2026-12-17, with TASK-382's fix): List Elements chose 'Levels' through UI Automation and ran on Revit 2025.5 and 2026.5 (log: 'ListElements: Levels, 2 lines'; the model has 2 levels; completed in 5420 / 3405 ms); no issue beyond the missing icons. 2027 still waits for TASK-129. Stays In Progress until the 2027 leg.

2027 leg (Claude, 2026-12-17, after TASK-129's template move; module now radberi.pyrevit-ports.tools on the RAD·kit tab, panel 'pyRevit for RAD·kit'): on Revit 2027.3, Find All Loaded Assemblies listed 602 assemblies (3179 ms) and List Elements chose 'Levels' through UI Automation (2 lines: Level 0 id 311 elevation 0, Level 1 id 694 elevation 13.12 ft, matching the model; 654 ms). Both commands were started with rvt-mcp PostCommand, as on 2025 and 2026. Re-run on the moved module: 2026.5 (429 assemblies; Levels, 2 lines), 2025.5 (423; Levels, 2 lines). No issue beyond the missing icons; each Revit closed cleanly. AC#2's smoke on every year is now met.

Correction (Claude, 2026-12-17): the line above saying AC#2's smoke is met is wrong. AC#2 asks for a run of each command on every year; only List Elements and Find All Loaded Assemblies have run (on 2025.5, 2026.5 and 2027.3). Still owed: Open Journals Folder, Open Current Session Journal and Open Current Project Central Log on each year. They start Explorer or an editor, and the central log needs a workshared model. AC#2 stays unchecked.
<!-- SECTION:NOTES:END -->
