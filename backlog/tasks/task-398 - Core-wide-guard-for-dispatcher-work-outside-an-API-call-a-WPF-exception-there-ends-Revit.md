---
id: TASK-398
title: >-
  Core-wide guard for dispatcher work outside an API call: a WPF exception there
  ends Revit
status: To Do
assignee: []
created_date: '2026-12-18T13:54:28Z'
updated_date: '2026-12-27T17:48:25Z'
labels:
  - bug
  - ui
  - should-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41998
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-394 (Pass 1 review). OutputWindow.EnsureVisibleForOutput's posted InvokeAsync path (OutputWindow.cs ~77-85) and ShowOrActivate run from the dispatcher outside any Revit API call and catch nothing; TASK-392 and TASK-393 showed that a WPF exception there ends Revit. TASK-394 guarded its own toast entry points individually. Options: one Core-side wrapper for posted UI work, or an Application/Dispatcher.UnhandledException handler that logs RAD·kit-originated exceptions and marks them handled (check that it cannot swallow Revit's own exceptions).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A WPF exception thrown from RAD·kit's posted UI work (EnsureVisibleForOutput's posted path, ShowOrActivate and the like) is logged and does not end Revit, shown by an in-Revit test or smoke leg that throws there
- [ ] #2 Revit's own dispatcher exceptions are not swallowed
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
