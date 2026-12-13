---
id: TASK-2
title: Command availability and error handling — M2 framework foundations
status: Done
assignee: []
created_date: '2026-06-15 21:46'
updated_date: '2026-06-21 20:43'
labels:
  - framework
  - sdk
milestone: m-1
dependencies: []
priority: high
ordinal: 3400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Two high-value, low-effort framework additions that make commands behave correctly before the first real module ports land.

**A16 — Command availability:** Revit's IExternalCommandAvailability lets a command declare when its ribbon button is enabled. Currently all RADkit buttons are always enabled. This leads to crashes when commands assume an active document or selection that isn't there.

**B8 — Error/traceback surfacing:** Currently unhandled exceptions in commands go to a generic TaskDialog + log file. Once the Output window (M1) is in place, tracebacks should appear there with full context so developers can see errors without hunting through log files.

Both subtasks depend on M1 (Output window) being complete.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Command availability can be declared in module.huml per button (zero-doc, has-selection, view-type)
- [ ] #2 Ribbon buttons are correctly enabled/disabled by Revit based on declared availability
- [ ] #3 Unhandled command exceptions display a structured traceback in the Output window
- [ ] #4 Traceback includes module ID, command name, exception type, message, and stack trace
- [ ] #5 Revit is not crashed or left in a broken state after a command exception
<!-- AC:END -->
