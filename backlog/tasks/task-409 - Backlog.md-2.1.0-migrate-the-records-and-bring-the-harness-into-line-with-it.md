---
id: TASK-409
title: 'Backlog.md 2.1.0: migrate the records and bring the harness into line with it'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-27T18:25:06Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: medium
type: chore
ordinal: 41830
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Backlog.md 2.x changes how this project's records are stored, and migrates a repository on its first command. TASK-408 held that off with a stopgap key. Staying on 1.57.4 keeps faults this project has met: a comma list of criteria ticks only the first and reports success, and a task can be set Done with criteria open. The owner asked for the move to 2.1.0 on 2026-12-27.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every task, draft, document, decision and milestone reads the same before and after the migration, apart from the storage changes the tool makes
- [ ] #2 2.1.0 leaves the repository unchanged on a read, and its doctor command reports no problem
- [ ] #3 The skill, AGENTS.md and the roadmap name only commands that exist in 2.1.0, and the pinned version is stated in one place
- [ ] #4 tools/roadmap-status.ps1 runs on 2.1.0 and refuses a JSON format it was not written for
- [ ] #5 Hand edits to completed records are refused by the project settings
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification green on the final commit; extra tiers and the touched Revit smoke legs run by the agent and named in the final summary; a leg that cannot run now is in the next smoke window's checklist (decision-018); human-only checks are in MANUAL-CHECKS.md
- [ ] #2 Docs, rules and decision records match the change
- [ ] #3 Load wall, ALC unload and SDK compatibility checked
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Snapshot every record as JSON with 1.57.4.
2. Remove the stopgap key, let 2.1.0 migrate, compare with the snapshot, and commit that alone.
3. Rewrite the backlog skill for 2.1.0; update AGENTS.md, the roadmap, the deny rules and roadmap-status.ps1; history entry.
4. Run roadmap-status.ps1 before and after, and check every command the harness names.
<!-- SECTION:PLAN:END -->
