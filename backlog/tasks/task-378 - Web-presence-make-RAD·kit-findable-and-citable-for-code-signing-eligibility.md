---
id: TASK-378
title: 'Web presence: make RAD·kit findable and citable, for code-signing eligibility'
status: To Do
assignee: []
created_date: '2026-12-17T00:26:39Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: medium
ordinal: 90095
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner (2026-12-17, deferring TASK-114): SignPath Foundation, the planned free signing route (decision-003), asks that the project be findable by a web search, and asks for download links and reputation: media coverage and blog posts. Today a search for 'RadKit' or 'RAD·kit' returns Cisco's RADKit; 'RAD·kit Revit' finds the NuGet package a few results down, and there is no coverage. After 1.0 is released: touch base with the pyRevit team (the bundled port, TASK-350), write an article somewhere, and make the docs site, release page and packages link to each other. Then TASK-114 can apply.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 RAD·kit's docs site or repository is the first result for a search for 'RAD·kit Revit'
- [ ] #2 At least one article or post about RAD·kit is published outside the repository, and the README or docs site links to it
- [ ] #3 The pyRevit team has been contacted about the bundled port
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
