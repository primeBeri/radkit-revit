---
id: TASK-170
title: Release notes, versions and source on every row of the Updates window
status: To Do
assignee: []
created_date: '2026-12-07T09:10:58Z'
updated_date: '2026-12-07T09:14:35Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-160
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 40400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-12: users should see what an update changes before they apply it. The startup notice shows no notes for Core, and the new Updates window (N-05) needs notes on each row.

- **Tier (after decisions):** should-v1 · V1-12 · Size M · Phase P2-P3 · Owner legs: none
- **Depends on:** N-05. AC#2's sidecar is on the freeze-gate list (asset surface)
- **Decisions applied:** none
- **Source:** 06 §3 N-14 (04 T-16, UL-13; 02 G-19; 01 P-D09)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each row shows the installed and new versions, the source name and the full notes (the GitHub body, or the sidecar's `release-notes`), collapsed by default
- [ ] #2 The Core row shows its source and notes; for a path source an optional `RADkit.bundle-{version}.huml` sidecar supplies the notes, otherwise the row says ‘no release notes’
- [ ] #3 The startup notice prints the first notes line for Core, as it already does for modules (`App.cs:322-333`)
- [ ] #4 A Revit-free line composer is headless-tested with and without notes
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
