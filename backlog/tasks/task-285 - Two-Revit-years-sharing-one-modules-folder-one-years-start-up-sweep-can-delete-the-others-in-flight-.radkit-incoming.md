---
id: TASK-285
title: >-
  Two Revit years sharing one modules folder: one year's start-up sweep can
  delete the other's in-flight .radkit-incoming-*
status: To Do
assignee: []
created_date: '2026-12-10T14:39:27Z'
updated_date: '2026-12-16T03:46:00Z'
labels:
  - bug
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: bug
ordinal: 94410
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-211 (Pass 1 re-check). SweepLeftovers deletes every .radkit-incoming-* in the modules directory at the start of each reconcile, under that year's staging lock only. modules-directory defaults to a per-year folder, but a user may point two years at one folder; then Revit 2026 starting while Revit 2027 is mid cross-volume swap deletes 2027's incoming copy, and 2027's apply fails (its journal recovers). Options: name incoming folders with the year (.radkit-incoming-{year}-{guid}) and sweep only this year's, or document that a shared modules folder is unsupported.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Two Revit years pointed at one modules folder never delete each other's in-flight .radkit-incoming-* folders, or the docs state a shared modules folder is unsupported
<!-- AC:END -->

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
TASK-284: the modules folder now also holds .radkit-consumed-* (swept by every year that shares it, which is harmless: a consumed folder is already renamed and only being deleted). The scan and the update's GUID lookup skip every .radkit-* folder, so another year's in-flight incoming copy no longer loads as a duplicate. Year-scoped names, if chosen, must keep the .radkit- prefix.
<!-- SECTION:NOTES:END -->
