---
id: TASK-229
title: >-
  Reload report says 'new panel built' for a panel skipped because its tab does
  not exist
status: Done
assignee: []
created_date: '2026-12-09T01:32:18Z'
updated_date: '2026-12-11T05:56:59Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33420
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-150 (Pass 1 review, out of scope). SyncModuleButtons Step 9 reports every new panel name as Applied/'new panel built', but BuildModuleRibbon skips a panel whose tab does not exist (the ArgumentException branch: a new tab needs a restart). The report should say RestartRequired there. Also: BuildAll's closing line says 'see the errors above' even when the only skips are conflict Warnings.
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
Absorbed by TASK-192 (2026-12-11): a panel BuildModuleRibbon skips after start-up is reported RestartRequired with its reason, never 'new panel built' (a skip that is a panel-ownership conflict is on the module's row instead); BuildAll's closing line says 'see the warnings and errors above'.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T01:39:38Z

---

Triage (TASK-150): Bug Fixes, should-v1. Pre-existing misreport in the dev-reload notice (says built; needs a restart). Cheap; no data or start-up risk.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Absorbed by TASK-192, which reports a skipped new panel as RestartRequired with its reason and fixes BuildAll's closing-line wording.
<!-- SECTION:FINAL_SUMMARY:END -->
