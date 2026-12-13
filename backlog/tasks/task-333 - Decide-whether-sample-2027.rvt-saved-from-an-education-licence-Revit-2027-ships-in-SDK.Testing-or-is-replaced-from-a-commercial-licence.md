---
id: TASK-333
title: >-
  Decide whether sample-2027.rvt, saved from an education-licence Revit 2027,
  ships in SDK.Testing or is replaced from a commercial licence
status: Done
assignee: []
created_date: '2026-12-12T21:48:49Z'
updated_date: '2026-12-12T23:36:00Z'
labels:
  - should-v1
  - testing
milestone: m-20
dependencies: []
priority: low
ordinal: 33311
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-332. At the owner's request, sample-2027.rvt was saved from this machine's Revit 2027, which runs an EDUCATION (NON COMMERCIAL) licence. Education terms cover non-commercial use, and a model saved by an education licence may carry an educational flag that travels into commercial Revit (plots stamped). A byte scan found no username, AppData path or 'education' text in the file, but Revit's compressed streams were not inspected, so the flag can't be ruled out. It is in a commit of its own on PR #189, a single revert. Before the first public SDK.Testing release: either the owner accepts it, or it is replaced by a save from a commercial Revit 2027 (launch with TEMP/TMP set to a neutral folder, open build/samples/sample.rvt, SaveAs sample-2027.rvt with Compact under a neutral path, byte-scan for the username and AppData in UTF-8 and UTF-16). Measured with the current file: 2027 sample opens ~0.4 s instead of ~1.0 s, suite test time 24.8 s to 13.9 s.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The owner has accepted the education-licence sample-2027.rvt, or it is replaced by a commercial-licence save carrying no personal data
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
Owner decision 2026-12-12: accepted. sample-2027.rvt, saved from the education-licence Revit 2027, ships in SDK.Testing as is.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The owner accepted the education-licence sample-2027.rvt (2026-12-12); it ships as is. No code change.
<!-- SECTION:FINAL_SUMMARY:END -->
