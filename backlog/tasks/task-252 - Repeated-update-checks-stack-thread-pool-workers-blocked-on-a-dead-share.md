---
id: TASK-252
title: Repeated update checks stack thread-pool workers blocked on a dead share
status: To Do
assignee: []
created_date: '2026-12-09T16:27:28Z'
updated_date: '2026-12-09T23:00:01Z'
labels:
  - post-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-157 (production-readiness review, M-2). A FileSystemSource listing of a hung UNC share blocks a pool worker until Windows gives up (about the SMB session timeout, ~60 s); the check abandons it at 10 s and single-flight ends then, so each further Update Modules click adds another blocked worker per dead share. Past the pool minimum, injection is slow and the bound's own timer can be delayed. Low impact, self-healing. Options: start listings LongRunning (StartNew + Unwrap, and then treat a synchronous OperationCanceledException as cancelled), or a per-source in-flight guard that names a source still blocked from the last check as 'still not answering' without listing it again.
<!-- SECTION:DESCRIPTION:END -->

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
Triage (Claude, 2026-12-09, a minor call): post-v1. Revit stays responsive (the check returns at its bound); only pool workers are held, and they free themselves when Windows gives up on the share. Revisit if repeated checks against a dead share show up in support.
<!-- SECTION:NOTES:END -->
