---
id: TASK-176
title: The official release repository as the default Core source
status: To Do
assignee: []
created_date: '2026-12-07T09:11:10Z'
updated_date: '2026-12-07T09:14:35Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-148
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 40600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A fresh install's generated `config.huml` names no Core source, so Core self-update (V1-10) and the documents (V1-39) rely on each user adding one by hand. With the repository public (decision-002), its releases can be the default.

- **Tier (after decisions):** should-v1 · V1-10, V1-39 · Size S · Phase P3 · Owner legs: AC#1's decision
- **Depends on:** N-28 (OD-1 is decided by decision-002). The generated default is on the freeze-gate list (`config.huml` schema)
- **Decisions applied:** decision-002 (the default can point at this repository's releases)
- **Source:** 06 §3 N-20 (04 T-22, DS-17)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 An owner decision is recorded with `backlog decision create`: a default `github-repo` source, or a built-in Core source
- [ ] #2 A fresh install's generated `config.huml` lists the source; existing files are not rewritten silently, and the docs say how to add it
- [ ] #3 `installation.md` documents the default source and how to remove it
- [ ] #4 A headless test pins the generated default content
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
