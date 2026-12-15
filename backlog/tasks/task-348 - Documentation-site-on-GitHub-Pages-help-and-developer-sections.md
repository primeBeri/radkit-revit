---
id: TASK-348
title: 'Documentation site on GitHub Pages: help and developer sections'
status: To Do
assignee: []
created_date: '2026-12-15T12:06:58Z'
updated_date: '2026-12-15T12:20:29Z'
labels:
  - docs
  - must-v1
milestone: m-23
dependencies: []
priority: medium
type: docs
ordinal: 41500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner decision (2026-12-15): v1 gets a GitHub Pages documentation site. The Core ribbon's Links menu points at it: RAD·kit Help Documentation (users and administrators) and RAD·kit Developer Documentation (module authors). The repository has no Pages site today. The documents already live in docs/ (installation, distribution, module authoring, the conventions) and carry the brand assets from PR #31.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A workflow publishes the site from master to GitHub Pages; a PR builds it without publishing and fails on a broken internal link
- [ ] #2 The site has a Help section (installation, distribution, administration, troubleshooting) and a Developer section (module authoring and the conventions it links), each at a stable URL the ribbon can name
- [ ] #3 It carries the RAD·kit lockup and favicon from docs/assets, in light and dark
- [ ] #4 The repository's homepage field and README link the site
- [ ] #5 Only documents meant for readers are published: not .claude/, backlog/, the audit or internal plans
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
