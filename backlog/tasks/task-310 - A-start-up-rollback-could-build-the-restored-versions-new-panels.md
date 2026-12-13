---
id: TASK-310
title: A start-up rollback could build the restored version's new panels
status: To Do
assignee: []
created_date: '2026-12-11T05:32:08Z'
updated_date: '2026-12-11T05:56:37Z'
labels:
  - ribbon
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 92110
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review out-of-scope c). In the after-start-up rollback the sync gets a UIControlledApplication, so SyncModuleButtons reports every panel the failed version lacked as 'new panel cannot be created in this context' (RestartRequired). During OnStartup panels can be created. BuildModuleRibbon could take the create-tab and create-panel delegates, as TryEnsureTabExists already does, so that path builds them.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
