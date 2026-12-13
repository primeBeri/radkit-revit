---
id: TASK-304
title: >-
  Developer reload for a module whose module.huml never parsed (no GUID): re-key
  the dev loop by folder
status: To Do
assignee: []
created_date: '2026-12-11T03:54:16Z'
updated_date: '2026-12-11T04:23:33Z'
labels:
  - loader
  - dev-loop
  - post-v1
milestone: m-21
dependencies:
  - TASK-105
priority: low
type: enhancement
ordinal: 92100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-105. A record whose manifest never parsed at start-up has no GUID, so the developer-mode watcher, PendingReloadQueue and ReloadModule (all GUID-keyed) cannot route a rebuild to it: fixing module.huml and rebuilding gives no prompt, and its row offers no Retry (ErrorRecovery.CanRetry requires a known GUID). Today the way out is Reload Modules or a restart. Re-keying the dev loop and the retry by folder (DirectoryPath) would cover it; loader.md already says destructive actions find a module by folder.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Rebuilding a module whose module.huml never parsed, once fixed, raises the developer reload prompt and loads it
- [ ] #2 Its Module Management row offers Retry once its folder is found by path
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
