---
id: TASK-249
title: 'RadKitPack: write a .huml sidecar with release-notes beside each zip'
status: To Do
assignee: []
created_date: '2026-12-09T14:11:14Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 92300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deferred from TASK-182 AC#5 (optional). RadKitPack writes {id}-{version}-revit{year}.zip; sources read release notes from a sidecar (see UpdateCheckText.NotesBlock and the path/GitHub source readers). Add an optional knob (e.g. RadKitPackReleaseNotes or a notes file) so the target writes the matching .huml beside each zip. Not needed for v1: authors can write the sidecar by hand.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
