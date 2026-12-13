---
id: TASK-226
title: 'Loader: detect two installed modules sharing a GUID or an id'
status: To Do
assignee: []
created_date: '2026-12-08T21:36:45Z'
updated_date: '2026-12-08T21:38:11Z'
labels: []
dependencies: []
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-156 (Pass 1, out of scope). The scan and UpdateChecker.Compare do not detect two module folders with the same GUID or id: both get scan records and both get update rows. Pre-existing; TASK-156 only widens the offered set to Error and Disabled records. Candidate: reject the second folder at scan time with a named Error.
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
Archived at triage (TASK-156): duplicate of TASK-179 (Detect duplicate module identity at scan); the update-row consequence is noted there.
<!-- SECTION:NOTES:END -->
