---
id: TASK-409
title: 'Backlog.md 2.1.0: migrate the records and bring the harness into line with it'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-27T18:25:06Z'
updated_date: '2026-12-27T19:05:50Z'
field_updated_at:
  content: '2026-12-27T19:05:50.041Z'
  status: '2026-12-27T19:05:50.041Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
priority: medium
type: chore
ordinal: 41830
workflow_history:
  - at: '2026-12-27T18:34:33Z'
    checked: {ac: [1, 2, 3, 4, 5], dod: [2, 3]}
  - at: '2026-12-27T19:05:50Z'
    from: In Progress
    status: Done
    checked: {dod: [1]}
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Backlog.md 2.x changes how this project's records are stored, and migrates a repository on its first command. TASK-408 held that off with a stopgap key. Staying on 1.57.4 keeps faults this project has met: a comma list of criteria ticks only the first and reports success, and a task can be set Done with criteria open. The owner asked for the move to 2.1.0 on 2026-12-27.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every task, draft, document, decision and milestone reads the same before and after the migration, apart from the storage changes the tool makes
- [x] #2 2.1.0 leaves the repository unchanged on a read, and its doctor command reports no problem
- [x] #3 The skill, AGENTS.md and the roadmap name only commands that exist in 2.1.0, and the pinned version is stated in one place
- [x] #4 tools/roadmap-status.ps1 runs on 2.1.0 and refuses a JSON format it was not written for
- [x] #5 Hand edits to completed records are refused by the project settings
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification green on the final commit; extra tiers and the touched Revit smoke legs run by the agent and named in the final summary; a leg that cannot run now is in the next smoke window's checklist (decision-018); human-only checks are in MANUAL-CHECKS.md
- [x] #2 Docs, rules and decision records match the change
- [x] #3 Load wall, ALC unload and SDK compatibility checked
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Snapshot every record as JSON with 1.57.4.
2. Remove the stopgap key, let 2.1.0 migrate, compare with the snapshot, and commit that alone.
3. Rewrite the backlog skill for 2.1.0; update AGENTS.md, the roadmap, the deny rules and roadmap-status.ps1; history entry.
4. Run roadmap-status.ps1 before and after, and check every command the harness names.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Merged as #140 on 2026-12-27, CI green on its final commit for all three years. Still to see: the first run on Windows, by the owner.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Backlog.md moves from 1.57.4 to 2.1.0, pinned in AGENTS.md.

**Records.** The tool's own migration, in a commit of its own on the branch: 113 finished tasks move byte-identical to `backlog/completed/`, six documents' `tags` become `labels`, `config.yml` gains a data version, and AGENTS.md takes the tool's shorter block. All 314 tasks, the draft and the 35 decisions read the same through the CLI before and after, apart from fields the tool added, dropped or redefined.

**Harness.** The backlog skill holds only what the tool's own guides do not say (151 lines to 92). A question for the owner is now recorded on the task and listed by `backlog task list --needs-feedback`. The tidy archives finished milestones before their tasks. Hand edits to completed records are refused.

**Status script.** `tools/roadmap-status.ps1` stops with a clear message on a JSON format it was not written for, and lists the tasks waiting for the owner.

**Checked.** Before those two changes the status script printed the same report on both versions, line for line. The changed script was run in PowerShell 7.5.4 on Linux: it works on 2.1.0, refuses 1.57.4, and lists questions on paused, active and To Do tasks. Every command the harness names was run on 2.1.0. An independent review found six minor points, all fixed. No product code changed, so no in-Revit tier applies.

**Not checked.** 2.1.0 on Windows.

**On merge.** Run `npm i -g backlog.md@2.1.0` on each machine. Finish or push local branches that touch `backlog/` first. Pull requests are squashed here, so one `git revert` of the merged commit undoes all of it, records and harness together.
<!-- SECTION:FINAL_SUMMARY:END -->
