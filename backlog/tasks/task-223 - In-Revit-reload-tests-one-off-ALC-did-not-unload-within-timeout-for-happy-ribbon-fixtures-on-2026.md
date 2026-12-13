---
id: TASK-223
title: >-
  In-Revit reload tests: one-off 'ALC did not unload within timeout' for
  happy/ribbon fixtures on 2026
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T18:56:59Z'
updated_date: '2026-12-11T08:25:31Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33360
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-220 validation (2026-12-08). One Debug R26 in-Revit run (radkit-20261208_001.log, 16:45:39-16:46:05) logged 5 WRN 'ALC for module radkit.test.happy-fixture / ribbon-fixture did not unload within timeout ... Module marked Error'; the tests still passed 16/16 and each reload then succeeded. Not seen in ~25 earlier sessions that day, the 2025 run of the same commit, or an immediate 2026 rerun. These fixtures ship no System.*/Microsoft.* files, so TASK-220's delegation change does not touch their load path. Likely GC timing in a freshly started Revit; worth checking whether the reload unload wait is too short for a busy host (a user would see a module marked Error until restart).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-220 finishing, 2026-12-08): Bug Fixes, should-v1, low. Seen once in about 30 in-Revit sessions that day; tests still passed. If it recurs in a smoke window, measure the reload unload wait on a just-started Revit.

More evidence (TASK-156 review check, 2026-12-08, Revit 2026, release build): Update Modules on an Active alpha-module logged 'ALC for module alpha-module did not unload within timeout ... Module marked Error' (21:34:52, 2 s after the unload began); the update was staged and applied at the next start as designed. Confounder: the command ran nested inside an rvt-mcp script call (send_code_to_revit), not from a ribbon click, so the UI thread was inside another add-in's external-event handler during the GC wait. Reproduce from a real button click before concluding.

TASK-154 (2026-12-08, Revit 2027.3): Update Modules clicked on the ribbon through UI Automation, with no rvt-mcp call in that Revit session, unloaded the Active module and ended Updated (1.0.3 → 1.0.6). In another session, after one rvt-mcp script, both modules' unloads timed out on Reload Modules. So the TASK-156 sighting (command invoked through rvt-mcp) is most likely the rvt-mcp pin, not this bug; the rule is now in integration-testing.md. Keep this task open for its own evidence.

Investigation 2026-12-11 under the owner's standing delegation; no code change, so verification is the cited in-Revit runs plus the repro leg (scratch leg223.ps1, 2026.5: control 0 timeouts, after a shown window 1, with the window open 2, later control unchanged). Minor call: the reproducible WPF case is a new task (TASK-312), not this one's scope.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Investigated: the fixtures' one-off unload timeout has not recurred. A different, reproducible unload timeout was found and split out as TASK-312.

## Evidence
- **The original sighting** (happy and ribbon fixtures, Debug R26, 2026-12-08): not seen again. The checks were about 20 in-Revit runs since then on 2025, 2026 and 2027, including every run of TASK-192, TASK-302 and TASK-216, with no fixture timeout in their logs.
- **The TASK-156 sighting and the three on 2026-12-10 at 02:21–02:25** (TASK-125's legs) all ran in sessions where rvt-mcp had run scripts. That is the known rvt-mcp pin (TASK-154; rule in `integration-testing.md`).
- **The one on 2026-12-10 at 10:21** came in the owner's session, three minutes after Beta's WPF window was opened. A UI Automation leg on 2026.5, with no rvt-mcp, reproduces it on demand:
  - a control reload unloads;
  - after the window has been shown, and with it still open, the reload times out;
  - a later reload unloads, but that is the new copy, which never showed the window.
- **The unload wait** is 15 GC passes, about 2 s.

## Outcome
- **TASK-312** (Bug Fixes, medium, should-v1, ordinal 33365): a module that has shown its own WPF window class can't unload in-session.
  - The cause, found by heap dump on TASK-312, is permanent: WPF's process-wide caches. An assembly cache re-fills after the scrub, and a type cache holds the module's `Window` subclass.
  - The task carries the repro, the impact (the update is staged for a restart and the module shows Error; no data loss), and the options for the owner.
- **No code changed.**
<!-- SECTION:FINAL_SUMMARY:END -->
