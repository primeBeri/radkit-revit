---
id: TASK-350.11
title: >-
  pyRevit Tools for RAD·kit: coexist with pyRevit in the same Revit (Tab
  Colouring must not fight pyRevit's)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-18T11:40:36Z'
updated_date: '2026-12-18T15:01:05Z'
labels:
  - pyrevit
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: task
ordinal: 41748
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18: a user may run pyRevit and pyRevit Tools for RAD·kit in one Revit. Most commands coexist, but Tab Colouring would clash. pyRevit's tab colouring (develop f87a021, pyRevitLabs.PyRevit.Runtime EventHandling.cs StartGroupingDocumentTabs) restyles each AvalonDock TabItem on DockingManager.LayoutUpdated with a Style based on the tab's current style, saves the original style the first time it sees a tab and restores it on stop, and re-applies only when a tab's title + hash + IsSelected key changes; it has no check for another styler. Two stylers would each base on and restore the other's styles. Detection: assemblies pyRevitLoader and pyRevitLabs.PyRevit.Runtime.<RevitVersion> are loaded; AppDomain data 'PYREVITEnvVarsDict' (keys PYREVIT_VERSION, PYREVIT_TABCOLORIZER); the live state is the static PyRevitLabs.PyRevit.Runtime.DocumentTabEventUtils.IsUpdatingDocumentTabs (reflection); the saved setting is [core] colorize_docs in %APPDATA%\pyRevit\pyRevit_config.ini. Other overlaps to check: ribbon tabs (pyRevit tags its own 'pyrevit_tab'), the favourite-categories store (pyRevit's [favourite_categories] fscats, ours is settings.huml), and Shift-click behaviour. Repository: ../radkit-module-pyrevit-tools, local only.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 With pyRevit's tab colouring on, turning ours on (or starting with it saved on) does not restyle any tab: Output says pyRevit is colouring the tabs and how to switch it off there; this is said once per session, not per layout pass
- [x] #2 If pyRevit's colouring starts while ours is on, ours stands down and puts Revit's styles back, with no restyle loop between the two (checked in Revit with both installed)
- [x] #3 The detection reads pyRevit by name only (loaded assembly, AppDomain data, or its static by reflection), never references pyRevit, and fails open with one log line if pyRevit's members change
- [x] #4 The other commands are smoked with pyRevit loaded on at least one year, and the gap analysis has a Coexistence section naming each overlap and what happens
- [x] #5 The family's in-Revit Tab Colouring tests pass, or say plainly why not, while the deployed module has Tab Colouring saved on: today two of them fail then, because the deployed copy colours the tabs beside the test's copy (TASK-387, measured 2026-12-18)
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
Plan in session scratch (plan35011.md), self-approved 2026-12-18 under the owner's order. Measured: pyRevit 7.1.0 is installed for 2025-2027 but disabled in each year's Add-ins Manager (AddInsSettings.json); its runtime exposes the public static bool DocumentTabEventUtils.IsUpdatingDocumentTabs; our styles share a marker, so a second copy of the module restyles over the first on every pass (AC#5's failure). Design: ours colours only when pyRevit is not colouring AND this colourer holds a process-wide claim (AppDomain data, a string token: latest Start wins, Stop releases, a free claim is retaken). Standing down keeps the hooks, puts back our styles once and does not restyle; it resumes when the reason ends. pyRevit read by name through a cached probe that fails open with one Warning. The notice comes once per session (log Info plus the module's ad hoc Output channel). Tasks: 1 probe (+ a test that no pyRevit assembly is referenced); 2 claim + decision; 3 TabColourer stand-down/resume, notice, command line, in-Revit tests (Revit's style read as OwnStyle; two colourers; probe true); 4 docs (Coexistence section, README tests note); 5 validation (R25-27 suite, in-Revit tests with the deployed copy saved on, a 2026 smoke with pyRevit enabled: AddInsSettings.json and pyRevit_config.ini restored byte for byte; pyRevit's toggle clicked by UIA); 6 ProductionReadiness Pass 1; 7 learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-18 implementation (pyRevit repo, local, branch feat/task-350.11-coexist): 34fb3c6 PyRevitTabColouring probe (by name, cached, re-scan at most every 5 s while absent, fails open with one Warning); 20bdab3 TabColouringClaim (AppDomain data, string token) + TabCoexistence.Why; e6a41d4 TabColourer stands down/resumes, notice once a session (log Info + ad hoc Output 'Tab Colouring'), the toggle's answer says it waits; in-Revit tests read Revit's style under any of ours, plus two new tests (second copy takes over without a loop; pyRevit colouring); f957193 docs (gap analysis Coexistence section, README). Design point found while testing: a failed colourer keeps the claim until Stop, or the deployed copy recolours before the test can check Revit's style.
Validation: headless 262/262 on R25, R26, R27 (0 warnings). In-Revit 24/24 on 2025, 2026, 2027 with the deployed copy's Tab Colouring saved on; the log shows the deployed copy standing down and resuming twice (AC#5). Live smoke, Revit 2026.5 + pyRevit 7.1.0 (enabled for the leg in AddInsSettings.json; that file and pyRevit_config.ini restored byte for byte, hashes checked):
(a) pyRevit colouring at start, ours saved on: ours running, StandingDown=PyRevit, tab chain pyRevit>Revit (none of ours), notice logged once, one ad hoc Output block 'Tab Colouring' (AC#1).
(b) pyRevit's Tab Coloring button clicked by UIA: off, so ours took over (OURS>Revit); on again, so ours stood down; chain pyRevit>OURS>Revit stable over 5 forced layout passes, no loop (AC#2; pyRevit builds on the style it finds, documented as a residual).
(c) With pyRevit loaded: Find All Loaded Assemblies completed (1,624 lines, pyRevit's assemblies listed); our Tab Colouring off, then on ('It waits while pyRevit colours the tabs…'); Info opened and closed (AC#4).

Review Pass 1 (Radberi-ProductionReadiness): 0 Critical, 2 Important, 5 Minor, all fixed in 3466543.
- I1: a failing notice is caught and logged as a Warning, and colouring stays on and saved as on.
- I2: the colouring in-Revit tests read pyRevit as not colouring.
- M1: only the claim holder gives the notice, once per load.
- M2: no repeat in the toggle's answer.
- M3: List Document Colours, Reset Colours and Settings say it waits.
- M4: the assembly filter is tested on dynamic assemblies; in-Revit tests cover the pyRevit transition and a failing notice.
- M5: a delegate, and FullName.
Out of scope: draft-002, settings written inside a layout pass.
After the fixes: headless 265/265 on R25, R26 and R27; in-Revit 26/26 on 2025 and 2027, and 26/26 on 2026 with pyRevit 7.1 loaded and colouring. Live, 2026: pyRevit plus always-open-output, and pyRevit turned on while ours coloured; the notice opened the Output window from inside the layout pass, with 0 warnings or errors, and the setting stayed saved as on. config.huml, pyRevit_config.ini and AddInsSettings.json were restored byte for byte.

Review Pass 2 plus the recheck (cdfb29f): the recheck confirmed all 7 resolved. Applied: N1 (a 'shown' flag, so a failed notice no longer silences the toggle's answer), N2 ('on' while waiting no longer claims the tabs are coloured), S1-S5 (one claim read a pass via HoldOrTake; answers in TabColouringMenu with headless tests), and dotnet format's import fix in InfoCommand.cs (from 350.08). N3 left as it is (only with two copies loaded). After: headless 268/268 on R25, R26 and R27; format clean; in-Revit 26/26 on 2026. Learning capture: the pulldown's Toggle pattern is already in revit-manual-test-checklist (line 58); the machine fact (pyRevit installed but disabled per year) went to session memory. Draft triage: draft-002 became TASK-399 (m-24, low, should-v1).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Tab Colouring in pyRevit Tools for RAD·kit now coexists with pyRevit's own tab colouring, and with a second copy of itself.

**Behaviour**
- Ours colours only while pyRevit is not colouring and this copy holds a process-wide claim. The claim is AppDomain data holding a plain string, so it pins no module load context. The latest copy to start takes it; Stop frees it; a copy that is waiting takes a free claim.
- Otherwise ours stays on and hooked, puts back the tabs still showing its own style, leaves pyRevit's styles alone, and colours again on the first layout pass after the reason ends.
- pyRevit is read by name only. The module checks, in a test, that it references no pyRevit assembly. The probe reads pyRevit 7.1's static DocumentTabEventUtils.IsUpdatingDocumentTabs through a cached delegate, looks for pyRevit's runtime at most every 5 s while it is absent, and fails open with one warning.
- The notice says pyRevit is colouring and how to turn that off (pyRevit tab › Toggles › Tab Coloring). It is given once per load of the module, by the copy holding the claim, in the log and the module's own Output block. A failure to show it is a warning, never a tab failure.
- The toggle, List Document Colours, Reset Colours and Settings each say that it waits, and why.

**Tests**
- Headless: the probe (including dynamic assemblies for the name filter), the claim and decision, and the menu answers.
- In-Revit:
  - Revit's style is read under any of ours.
  - The colouring tests read pyRevit as not colouring.
  - New: a second copy takes over with no restyle loop; pyRevit colouring at start; pyRevit starting while ours colours; a failing notice.

**Verification**
- Headless 268/268 on R25, R26 and R27, 0 warnings, format clean.
- In-Revit 26/26 on 2025 and 2027, and on 2026 with pyRevit 7.1 loaded and colouring. The deployed copy, saved on, stood down and resumed.
- Live smoke on Revit 2026.5 with pyRevit 7.1. pyRevit was enabled for the leg; AddInsSettings.json, pyRevit_config.ini and config.huml were restored byte for byte.
  - (a) Start-up with pyRevit colouring: no tab restyled, one notice.
  - (b) pyRevit's own toggle off and on: ours took over, then stood down, stable over 5 forced passes.
  - (c) With pyRevit loaded: Find All Loaded Assemblies, Info, our toggle.
  - (d) With always-open-output on: the notice opened the Output window from inside the layout pass, with no warning, and the setting stayed saved as on.
- Review: ProductionReadiness Pass 1 (2 Important, 5 Minor), the recheck, and Pass 2, all applied.

**Residual (documented in the gap analysis)**
When pyRevit is turned on while ours colours, pyRevit builds its style on ours. The tab shows pyRevit's colours, and pyRevit puts our style back when it stops.

**Follow-up:** TASK-399 (a settings write inside a layout pass, pre-existing).

pyRevit repository (local) commits: 34fb3c6, 20bdab3, e6a41d4, f957193, 3466543, cdfb29f.
<!-- SECTION:FINAL_SUMMARY:END -->
