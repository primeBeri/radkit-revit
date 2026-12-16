---
id: TASK-358
title: >-
  Save-SmokeRibbonImage: Issues lists only each warning's header line, not its
  message
status: To Do
assignee: []
created_date: '2026-12-16T00:52:28Z'
updated_date: '2026-12-16T01:02:17Z'
labels:
  - smoke
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90380
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-345 (validation). RadKitSmoke.psm1 Save-SmokeRibbonImage collects the session log's [WRN]/[ERR] lines, but RAD·kit's log writes each entry as a header line ('00:42:45.100 [WRN] [] [] [user:] [doc:]') with the message on the next line, so Save-RibbonImage.ps1 prints ten bare headers. Collect the line after each header too (or reuse the helper other legs use to read a session log entry), and add a Test-CiGuards case with a two-line entry.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
