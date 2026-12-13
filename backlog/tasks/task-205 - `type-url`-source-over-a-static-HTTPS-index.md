---
id: TASK-205
title: '`type: url` source over a static HTTPS index'
status: To Do
assignee: []
created_date: '2026-12-07T09:12:06Z'
updated_date: '2026-12-07T09:14:37Z'
labels:
  - post-v1
milestone: m-6
dependencies:
  - TASK-157
references:
  - docs/audit/2026-12/06-roadmap.md
priority: low
type: feature
ordinal: 90400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-20, post-v1 by decision-006: a generic HTTPS index source. In 1.0, ‘URL’ means the GitHub release channel; path, UNC and GitHub sources already exist.

- **Tier (after decisions):** post-v1 · V1-20 · Size M · Phase 1.1+ · Owner legs: none
- **Depends on:** N-02 (isolation and bound). OD-5 is decided by decision-006
- **Decisions applied:** decision-006 (post-v1 confirmed; no schema change before the freeze gate)
- **Source:** 06 §3 N-60 (04 T-24, DS-05; 00 OD-5)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A decision record defines the index format and the HTTPS-only rule
- [ ] #2 A `UrlIndexSource` implements `IModuleSource` with N-02's isolation and bound
- [ ] #3 Headless tests over the `HttpMessageHandler` seam cover parsing, download, a failure giving one warning, and rejection of non-HTTPS URLs
- [ ] #4 No SDK surface is added, and the schema change is additive
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
