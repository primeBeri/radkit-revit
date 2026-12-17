---
id: TASK-289
title: A post-download identity conflict is offered again at every check
status: To Do
assignee: []
created_date: '2026-12-10T16:29:55Z'
updated_date: '2026-12-17T00:26:36Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: low
ordinal: 41700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-173 (Pass 1 O-2). A GitHub entry (no GUID) whose zip is another module fails with ModuleIdentityMismatchException and is named in the result (TASK-173 AC#2), but it is offered again at every start and every Update Modules run, and keeps hiding a genuine lower path entry with the right sidecar (the GitHub-wins direction of V1-31). Possible follow-up: remember (source, id, version) like CoreUpdateHistory's failed Cores and fall back to the next-best entry. Product call.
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
Triage (Claude, TASK-173 finish): Ideas, post-v1. TASK-173 AC#2 chose naming the source; remembering failed (source, id, version) and falling back is a product call with UI and state to design, and the trigger (a GitHub repo publishing another module under an installed id) is a misconfiguration the named result already explains.

Owner decision (2026-12-17, working through the decision tasks together): build it for 1.0. Remember a failed (source, id, version) as CoreUpdateHistory does for failed Cores, and fall back to the next-best entry. ACs to write at planning.
<!-- SECTION:NOTES:END -->
