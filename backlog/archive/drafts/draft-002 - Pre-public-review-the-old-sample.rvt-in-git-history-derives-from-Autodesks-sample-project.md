---
id: DRAFT-002
title: >-
  Pre-public review: the old sample.rvt in git history derives from Autodesk's
  sample project
status: Draft
assignee: []
created_date: '2026-12-07T21:09:10Z'
updated_date: '2026-12-07T21:27:12Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-110 AC#5 (owner step #7, 2026-12-07)

The Fixtures/sample.rvt committed in 1310085 (TASK-027, 2026-format, 19 MB) appears to derive from Autodesk's basic sample project. The file contains Autodesk file names (racbasicsampleproject.rvt, RevitKeynotes_Metric.txt, UniformatClassifications.txt) and an Autodesk staff member's Desktop and Temp paths. TASK-110 replaced it with an owner-built 2025-format model, but the old file stays in git history.

Question for the review before going public (owner step #8, with TASK-143 AC#7's history scan): may Autodesk's sample project be published in a public repository? If not, the options are a history rewrite (1310085 is already on TASK-143 AC#7's rewrite-or-accept list, for the owner's username) or accepting it with a recorded reason.

Also worth adding to that review: Revit writes the saving user's TEMP folder and the save path into an .rvt as UTF-16 text inside its binary format, so a text-only secret scan may not look inside it.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Resolved by decision-021 (2026-12-07): the public repository is seeded from a snapshot and the private history is never published, so the old model needs no rewrite. Archived at triage.
<!-- SECTION:NOTES:END -->
