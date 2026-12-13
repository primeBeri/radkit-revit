---
id: TASK-217
title: >-
  Scripted Revit smoke harness: launch per year, arrange state, assert log,
  ribbon and files
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T16:28:29Z'
updated_date: '2026-12-09T02:31:22Z'
labels:
  - must-v1
milestone: m-18
dependencies: []
priority: high
type: task
ordinal: 21250
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: the owner was the bottleneck for smoke windows whose legs were all PowerShell plus log reading (TASK-162's six legs, 2026-12-08). Claude can run them (proven: launch Revit 2026.5, wait for 'Core startup complete', read the ribbon in-process via rvt-mcp, CloseMainWindow), but repeating that by hand for every leg, year and RC (V1-30, TASK-146) is slow and error-prone. A script makes each leg a repeatable, recorded run. Recipe: revit-manual-test-checklist > Running it yourself. Fixture hooks: HappyFixture's throw-on-startup and fail-fast-on-startup markers.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 tools/smoke/ has a PowerShell runner that, for a given year: builds and deploys, arranges a leg's state (fixtures in Modules, staged copies with an edited version, marker files), launches Revit, waits for 'Core startup complete' in the new log lines with a timeout, closes Revit with CloseMainWindow, and asserts the log lines and file-system state the leg names
- [x] #2 Ribbon and loader assertions are read-only: the ribbon through UI Automation on Revit's main window, the loader through the session's log lines; the rvt-mcp read is documented for interactive sessions (amended 2026-12-09: rvt-mcp is an agent tool with no CLI, so a script cannot call it, and UIA needs no Core hook)
- [x] #3 TASK-162's legs 1-5 are encoded and pass on 2025 and 2026 (2027 once TASK-155 lands); a run prints pass/fail per leg and year, ready to paste into the RC record
- [x] #4 Leaves no fixture, staged copy, journal, backup or quarantine entry of its own behind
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
Plan (Claude, delegated overnight 2026-12-09):

1. (Complex) Build the library `tools/smoke/RadKitSmoke.psm1`:
   - Per-year paths: Addins, Modules, Staging, quarantine, Logs and Journals.
   - Build and deploy through `dotnet build RadKit.Revit.sln -c <config>`. The fixtures come from the integration-test bin.
   - Arrange helpers:
     - `Install-SmokeFixture` copies a fixture into Modules, with an edited version and optional ribbon HUML.
     - `Publish-SmokeStagedFixture` puts a copy in `Staging\{guid}`, with an edited version, an optional guid/id/entry-type swap (the Throwing fixture posing as Happy), and marker files.
   - Launch Revit with a scratch model, running a built-in "Load Once" clicker (user32 BM_CLICK, never Always Load).
   - Wait for the session's own new log lines to show `Core startup complete`, or for the process to exit, or for a timeout.
   - Close with CloseMainWindow; kill only on timeout, with the journal tail captured.
   - Remove its own leftovers: fixtures, `Staging\{guid}`, journal, `*.backup-*` and the quarantine entries of fixture GUIDs created during the run. It refuses to start if a fixture GUID is already present.
2. (Standard) AC#2: read the ribbon through UI Automation, with no Revit or Core change.
   - Select the tab by invoking its Button. A panel is then the UIA element with AutomationId `CustomCtrl_%{tab}%{panel}`, and an item `CustomCtrl_%CustomCtrl_%{tab}%{panel}%{item}`. Probed on 2026.5: the RAD·kit/Core panel and its items are read this way.
   - Loader state comes from the session's log lines.
   - Also document the rvt-mcp read (`AdWindows ComponentManager.Ribbon`) for interactive sessions.
3. (Standard) Encode TASK-162's legs 1-5 in `tools/smoke/legs/task-162.ps1`, with leg 6 ("Core startup complete: 19 steps") checked on every start:
   - Leg 1: an `OnRevitStartup` throw is rolled back.
   - Leg 2: an `OnLoad` throw is rolled back, and the ribbon is built once.
   - Leg 3: a good update is applied, and no backup remains.
   - Leg 4: a FailFast crash, then a second start restores the previous version.
   - Leg 5: the restored version's panel waits for a restart. It is absent this session and present after a restart (UIA).
4. (Standard) The runner, `tools/smoke/Invoke-RadKitSmoke.ps1`:
   - Parameters: `-Year 2025,2026,2027`, `-Leg`, `-Configuration`, `-SkipBuild`.
   - It prints a PASS/FAIL table per leg and year, plus the failed assertions, ready to paste into the RC record.
   - Document it in `tools/smoke/README.md`, and point the revit-manual-test-checklist skill at it.
5. Validation: run all legs on 2025, 2026 and 2027, then confirm nothing of the run is left in Modules/Staging/quarantine. Also run the standard verification; this change is script-only.
6. End-of-plan review: Radberi-ProductionReadiness Pass 1, because task 1 is Complex.
7. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-109 (2026-12-08): build in the unsigned-prompt clicker. It is a user32 loop that finds 'Security - Unsigned Add-In' by PID and sends BM_CLICK to 'Load Once' (revit-manual-test-checklist › Running it yourself). Reuse it beside tools/run-integration-tests.ps1, which made the 2027 in-Revit run unattended. Find buttons by ribbon item text, not by proxy-slot number: slot numbers shift per year with the installed modules (Ping was slot 0004 on 2026 and 2025, Rare was 0004 on 2027).

Implemented on feat/task-217-smoke-harness. Decisions (minor calls, delegated):
- AC#2 is met through UI Automation (amended wording). rvt-mcp is an agent tool with no CLI. The AutomationIds are `CustomCtrl_%{tab}%{panel}`, probed on 2026.5. The loader is checked through the session log. No Core change.
- Leg 4: a FailFast process stays alive under Windows Error Reporting. The signal is .NET Runtime event 1025 carrying the fixture's message; the harness then ends the process and the matching WerFault (by `-p <pid>`).
- A run refuses to start beside any Revit, because all years share the daily RAD·kit log (TASK-231 is filed for the sink).

Review:
- Radberi-ProductionReadiness Pass 1: 0 Critical, 5 Important, 12 Minor. All Important and 11 of the Minor are fixed. One was skipped: streaming the log read, which isn't needed for tens of KB.
- The re-check passed; the 3 small gaps it found are fixed.
- Pass 2: 4 simplifications applied.

Evidence:
- Full run on 2025.5, 2026.5 and 2027.3 with locked builds: legs 162-1 to 162-5 PASS on each year, and the year-state row PASS.
- An independent before/after listing of Modules, Staging and quarantine: 0 differences.
- Negative checks: a deliberately wrong expectation renders FAIL with exit 1 and still cleans up. With Revit 2025 open, a 2026 run refuses with a FAIL row and still prints the report.
- A 2026 re-run after Pass 2: all PASS.
- Standard verification: 709/709 on all three years, 0 warnings, format clean (script-only change).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A scripted Revit smoke, `tools/smoke/`. `pwsh tools/smoke/Invoke-RadKitSmoke.ps1` runs encoded legs on 2025, 2026 and 2027 and prints a Markdown PASS/FAIL table per leg and year for the RC record.

For each year it:
1. builds and deploys that year's configuration with a locked restore;
2. arranges each leg's state with the integration-test fixtures (installed, or staged in `Staging\{guid}`, with an edited version, marker files and an optional ribbon);
3. starts Revit on a scratch copy of the fixture model, clicking "Load Once", never "Always Load";
4. reads three things: the session's own log lines, the files, and the ribbon through UI Automation on the main window;
5. closes Revit with CloseMainWindow, counting a timeout or a kill as a failed check;
6. removes everything the leg made.

A year-state row confirms Modules, Staging and quarantine hold what they held before.

`legs/task-162.ps1` encodes TASK-162's legs 1-5 and checks leg 6 on every start. All pass on 2025.5, 2026.5 and 2027.3.

Docs: `tools/smoke/README.md`, a pointer from the revit-manual-test-checklist skill, and one line in CLAUDE.md.

Follow-ups: TASK-231 (Bug Fixes, should-v1: the daily log splits when two Revits run at once) and TASK-232 (Ideas, post-v1: a read-only Core diagnostics dump).
<!-- SECTION:FINAL_SUMMARY:END -->
