---
id: TASK-285
title: >-
  Two Revit years sharing one modules folder: one year's start-up sweep can
  delete the other's in-flight .radkit-incoming-*
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T14:39:27Z'
updated_date: '2026-12-16T15:47:23Z'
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
- [x] #1 Two Revit years pointed at one modules folder never delete each other's in-flight .radkit-incoming-* folders, or the docs state a shared modules folder is unsupported
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Trivial): document in core-config.md that a modules directory shared between years is unsupported, with the incompatibility and the leftover-folder sweep as reasons (AC#1's documentation route; a shared folder cannot work, since modules are per year). Task 2: docs strict build. Review: inline. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
TASK-284: the modules folder now also holds .radkit-consumed-* (swept by every year that shares it, which is harmless: a consumed folder is already renamed and only being deleted). The scan and the update's GUID lookup skip every .radkit-* folder, so another year's in-flight incoming copy no longer loads as a duplicate. Year-scoped names, if chosen, must keep the .radkit- prefix.

Chose the documentation route: a shared folder is already unworkable, since modules are built per year and refused by the other year. Confirmed in UpdateStaging.SweepLeftovers that both .radkit-incoming-* and .radkit-consumed-* are swept from the modules directory. Docs strict build: no issues. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The configuration docs now say that each Revit year needs a modules directory of its own, and why.

## Why the docs route
The task allowed either making two years' in-flight folders safe from each other or documenting a shared modules folder as unsupported. A shared folder cannot work in any case. A module is built for one Revit year, so another year refuses it as incompatible, and each year's disabled list, staging and shadow copies are already per year.

The hazard the task found was this. Each year's start-up sweeps the modules folder's leftover `.radkit-incoming-*` and `.radkit-consumed-*` folders under its own year's lock, so it could remove an update another year is copying in. That becomes one more reason given, not a configuration to support.

## Change
`docs/conventions/core-config.md`, in the `{year}` section: give each Revit year a modules directory of its own (keep `{year}` in the path). The paragraph gives both reasons.

## Tests
- Docs strict build: no issues.
- No code changed.
<!-- SECTION:FINAL_SUMMARY:END -->
