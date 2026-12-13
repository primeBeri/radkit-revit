---
id: TASK-278
title: >-
  Install from file: say 'reinstall' or 'downgrade' and confirm, when the zip is
  not newer than what is installed
status: To Do
assignee: []
created_date: '2026-12-10T10:52:55Z'
updated_date: '2026-12-11T14:19:28Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
type: feature
ordinal: 93300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner suggestion from the TASK-168 manual check (2026-12-10): installing a zip of the version already installed reinstalls it in place without asking, and the message says 'Updated'. Reinstalling must stay possible: it is the documented repair for a module whose module.huml no longer parses (UpdateChecker's note says to reinstall with Install from file). But a person who picked the wrong zip gets no warning, and nothing distinguishes a repair from an update.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Installing a zip whose version equals the installed one asks to reinstall, naming the module and version, and cancelling changes nothing
- [ ] #2 Installing a zip older than the installed version asks to downgrade, naming both versions
- [ ] #3 The result message says Reinstalled or Downgraded rather than Updated
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
