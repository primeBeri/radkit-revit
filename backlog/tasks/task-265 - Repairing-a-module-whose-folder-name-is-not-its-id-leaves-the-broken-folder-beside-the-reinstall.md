---
id: TASK-265
title: >-
  Repairing a module whose folder name is not its id leaves the broken folder
  beside the reinstall
status: To Do
assignee: []
created_date: '2026-12-10T02:31:44Z'
updated_date: '2026-12-16T03:42:51Z'
labels:
  - post-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-168 (Pass 1, out of scope, pre-existing). A repair of a module whose module.huml no longer parses that is staged for the next start (its code is still loaded: HoldsLoadedCode) cannot be matched to its folder by GUID at reconcile, so it installs into Modules\{id}; when the broken folder has another name (a hand-copied module), it stays alongside and loads as an Error row. The in-session path uses record.DirectoryPath and is fine. Modules RAD·kit installs live in Modules\{id}, so only hand-copied folders are affected. Fix idea: record the target folder with the staged copy (a sidecar), or let reconcile match an unparseable folder through the loader's last-parsed manifest.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A repair staged for restart lands in the broken module's own folder, or the broken folder is replaced, so one folder holds the module (headless reconcile test)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
