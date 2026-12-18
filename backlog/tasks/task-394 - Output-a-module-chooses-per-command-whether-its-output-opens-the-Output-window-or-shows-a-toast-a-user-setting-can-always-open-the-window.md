---
id: TASK-394
title: >-
  Output: a module chooses per command whether its output opens the Output
  window or shows a toast; a user setting can always open the window
status: To Do
assignee: []
created_date: '2026-12-18T11:41:01Z'
labels:
  - ui
  - output
  - should-v1
milestone: m-23
dependencies: []
priority: medium
type: feature
ordinal: 41810
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18 (1.0, should-v1, at the owner's choice): the Output window popping up is jarring, especially on one monitor. Example: Tab Colouring writes one 'Tab Colouring is on' line and a large window opens that must be dismissed by hand. Cause: CoreOutputChannel.WriteLine/WriteHeader/WriteElementLink each call OutputWindow.EnsureVisibleForOutput (src/RadKit.Revit.Core/Output/CoreOutputChannel.cs:73, 88, 97), so any write opens or restores the window; RadKitCommandProxy also opens it on an unhandled exception (Commands/RadKitCommandProxy.cs:126). The idea: a module author says per command how its output is presented: open the Output window (today's behaviour), or a toast (a small notice that clicking opens the Output window at that command's output), and general success messages need not dominate the screen; the window should come up for an error or for content the user needs to review. A user setting overrides this to always open the window, for users who keep it open to the side. The key goes in module.huml, so it is part of the manifest frozen at 1.0, and the default for modules that don't set it must be settled before the 1.0 baseline (TASK-131). Rules: output-window.md, huml-schema.md, wpf.md, ribbon.md (manifest button config); docs/conventions/compatibility.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 module.huml can set the presentation at module level and per command (button and pulldown item), at least: open the window, or a toast; an unset value inherits the module's, then Core's default, which the owner settles before the 1.0 baseline
- [ ] #2 A command that throws, or ends Failed with output, opens the window whatever the setting
- [ ] #3 A toast never takes focus from Revit, sits on Revit's frame, names the command and its first line, goes away by itself, and clicking it opens the Output window at that command's output
- [ ] #4 Core's settings have a user option to always open the window, which overrides every module
- [ ] #5 Headless tests cover the decision (setting x module value x command value x outcome) and the manifest parsing, including a misspelt value (a load warning, then the default)
- [ ] #6 The manifest reference, the authoring docs and the samples show the key; the pyRevit Tools module sets it for its commands
- [ ] #7 Revit smoke on every year (a toast, a click through to the output, an error opening the window), and the owner approves the toast's look on one monitor
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
