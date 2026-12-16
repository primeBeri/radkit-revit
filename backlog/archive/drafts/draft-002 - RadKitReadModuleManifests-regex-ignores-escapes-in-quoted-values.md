---
id: DRAFT-002
title: RadKitReadModuleManifest's regex ignores escapes in quoted values
status: Draft
assignee: []
created_date: '2026-12-16T17:51:14Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-249 (Pass 1, out of scope). The pack's manifest reader takes a quoted value up to the first quote and ignores HUML escapes, so a value holding \\ or \" would be read wrongly and, since TASK-249, escaped twice in the sidecar. A sidecar that does not parse also loses its notes, not just the bad field.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
