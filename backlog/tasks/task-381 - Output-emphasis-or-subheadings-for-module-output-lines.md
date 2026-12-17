---
id: TASK-381
title: 'Output: emphasis or subheadings for module output lines'
status: To Do
assignee: []
created_date: '2026-12-17T02:47:23Z'
updated_date: '2026-12-17T02:47:50Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90395
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.03. pyRevit's output prints markdown (bold names, #### subheadings); IOutputChannel has WriteHeader and plain lines only, so ported listings lose that structure (List Elements › Project Parameters and Element Types show their group names as plain text). Adding a member to IOutputChannel is a change to a frozen SDK surface, so this is for after 1.0, e.g. a WriteSubheader or a style argument through a new interface.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-350.03): Ideas, post-v1: it changes IOutputChannel, a frozen 1.x surface.
<!-- SECTION:NOTES:END -->
