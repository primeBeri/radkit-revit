---
id: TASK-224
title: >-
  run-integration-tests.ps1 tells the user to click 'Always Load' on Revit's
  unsigned-add-in prompt
status: Done
assignee:
  - '@claude'
created_date: '2026-12-08T20:11:07Z'
updated_date: '2026-12-09T04:33:21Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: low
type: chore
ordinal: 22450
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-155. tools/run-integration-tests.ps1 lines 17 and 43 tell the user to click 'Always Load'. The project's practice is 'Load Once' (revit-manual-test-checklist; the auto-clicker), because 'Always Load' trusts an unsigned build permanently. Reword both messages, or point them at the auto-clicker.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-155 finishing, 2026-12-08): Mop-up, should-v1, low. Two message strings in a dev script; no product impact.

2026-12-09 (Claude): the script's two messages had already been reworded to 'Load Once' (lines 17 and 60, in 61b5b13). The last copy of the old advice was CONTRIBUTING.md:52, now reworded to 'Load Once', with 'never Always Load' and the reason. Docs only; the standard verification ran on the branch.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
CONTRIBUTING.md now tells contributors to click 'Load Once' on Revit's unsigned-add-in prompt, never 'Always Load' (a lasting trust change for an unsigned build). The script's own messages had already been fixed in 61b5b13.
<!-- SECTION:FINAL_SUMMARY:END -->
