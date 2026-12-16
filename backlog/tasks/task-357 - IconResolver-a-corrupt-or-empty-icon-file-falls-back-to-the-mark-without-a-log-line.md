---
id: TASK-357
title: >-
  IconResolver: a corrupt or empty icon file falls back to the mark without a
  log line
status: To Do
assignee: []
created_date: '2026-12-16T00:46:35Z'
updated_date: '2026-12-16T01:02:16Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90370
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-345 (Pass 1 review, O1). IconResolver.LoadFromStream swallows a decode failure and returns null, so a module icon file that exists but is corrupt or zero bytes shows the RAD·kit mark with no warning, and is decoded again on every theme switch (misses are never cached). The docs now say a missing file is logged; a corrupt one should be too: log once per file through the same _warnedMissing set, re-armed by ClearModuleCache. Also O2: GetPlaceholder's default branch returns the dark 32 px mark for an unexpected size whatever the theme; no caller passes another size today.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
