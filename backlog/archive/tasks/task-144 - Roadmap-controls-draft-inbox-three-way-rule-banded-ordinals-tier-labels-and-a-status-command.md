---
id: TASK-144
title: >-
  Roadmap controls: draft inbox, three-way rule, banded ordinals, tier labels
  and a status command
status: Done
assignee:
  - '@claude'
created_date: '2026-12-06T23:18:42Z'
updated_date: '2026-12-07T10:38:23Z'
labels:
  - route-to-v1
  - should-v1
milestone: m-18
dependencies: []
references:
  - docs/roadmap.md
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 10100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RAD·kit has never had a roadmap. Work tends to drift: a bug or idea found mid-task gets chased, and afterwards it is hard to tell where to rejoin the planned milestones. The 2026-12 audit produced a plan to 1.0 (docs/audit/2026-12/06-roadmap.md), but that document is a dated snapshot. Without a protocol for absorbing new work, the plan goes stale or gets ignored.

docs/roadmap.md, which lands with the audit PR, is the living roadmap. It defines the change protocol:

- discovered work is captured as a draft with a "Found while: TASK-xxx" line;
- a three-way rule decides what happens to it: blocker, release threat or everything else;
- a paused task carries a "Paused for…" comment;
- triage happens at the end of each task and at each phase gate;
- phase-banded ordinals give one execution order;
- one tier label per task;
- a scope test admits Must-v1 work only when it traces to a Must criterion in 00.

This task makes the agents' skills and tooling follow that protocol. Agents are the main source of drift, and rules that live only in a document decay: plan 007's one-off username check regressed for exactly that reason.

It is a P0 process task. It traces to no V1 criterion, so it is not counted in the roadmap's Must or Should totals, but it should land before the P0b backlog rewrite, so the rewrite lands in the new structure. Skill and CLAUDE.md edits stay within the Recording Learnings budgets (about 250 lines per skill; CLAUDE.md under 200 lines).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Radberi-BacklogMd references the change protocol in `docs/roadmap.md` (draft inbox with a "Found while: TASK-xxx" line, the three-way rule, the pause comment, the triage points, ordinal bands and tier labels), and its "do not create follow-ups without approval" rule is reconciled with draft capture: a draft is a proposal, approved or archived at triage
- [x] #2 Radberi-PlanExecute applies the three-way rule to work found mid-task (a blocker becomes an AC or a dependency; a release threat goes to the owner as an interrupt decision; anything else becomes a draft and work returns to the current task), and a paused task stays In Progress with a "Paused for TASK-y at <step>; resume from <point>" comment, with at most two In Progress tasks per stream
- [x] #3 Radberi-FinishingDevelopmentBranch triages, before the merge decision, every draft whose "Found while" names the task (promoted with milestone, tier label, ordinal and dependencies, or archived with a reason), and flags files changed outside the task plan
- [x] #4 The Task Management section of `CLAUDE.md` points to `docs/roadmap.md` in at most two lines, and `CLAUDE.md` stays under 200 lines
- [x] #5 How the CLI assigns a default ordinal is verified and recorded in `docs/roadmap.md`; if a default can fall inside a phase band (10000-99999), the scheme marks placement with a label instead and the document is updated
- [x] #6 The tier labels (`must-v1`, `should-v1`, `post-v1`) are added to the backlog configuration, and the P0b backlog rewrite applies exactly one to every open task
- [x] #7 `tools/roadmap-status.ps1` (read-only, CLI only) prints the current phase from `docs/roadmap.md`, the In Progress tasks with their latest pause comment, the next ready tasks per active milestone by ordinal, the draft count, open tasks with no placed ordinal or no tier label, and must-v1 tasks remaining per milestone
- [x] #8 The P0 phase-gate review is recorded in the change log of `docs/roadmap.md`, with the drift measures (planned versus unplanned tasks finished, drafts waiting)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Verify the CLI's default ordinal: create a probe task, read its ordinal, then archive and delete it (AC#5). Done: highest ordinal + 1000 (138000 after 137000), so after re-banding a default can fall inside a band; the tier label marks placement instead.
2. Add the tier labels must-v1, should-v1 and post-v1 to the backlog configuration (AC#6, first half; P0b applies them).
3. Radberi-BacklogMd: add a section on work found mid-task and the roadmap that points to docs/roadmap.md, and reconcile the follow-up rule with draft capture (AC#1). HISTORY entry.
4. Radberi-PlanExecute: the three-way rule, the pause comment and the work-in-progress limit (AC#2). HISTORY entry.
5. Radberi-FinishingDevelopmentBranch: a triage and scope-check step before the options (AC#3). HISTORY entry.
6. CLAUDE.md: a pointer of at most two lines in Task Management (AC#4).
7. tools/roadmap-status.ps1: read-only, built on `backlog --json`; run it against the live backlog (AC#7).
8. docs/roadmap.md: record the ordinal finding and the status command.
9. Run the standard verification (AppData redirected), commit and open a PR. AC#6 (second half) completes in P0b, and AC#8 at the P0 gate.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-06 (overnight run, authorised by the owner: "proceed as far as you can with setting up the new roadmap / drift / skill system").
- AC#5 probe: a task created with no --ordinal got 138000 (the highest, 137000, + 1000); it was archived and deleted. The pre-roadmap ordinals (4000-137000) already overlap the phase bands (TASK-036 at 38000 would read as P2), so placement = exactly one tier label + an in-band ordinal. Recorded in docs/roadmap.md › Execution order and in Radberi-BacklogMd.
- AC#6 (first half): `backlog config set labels` is refused ("Edit the list in the project config file"), so labels were added to backlog/config.yml by hand: the one exception the skill allows. TASK-144 itself carries should-v1 (process tasks are should-v1 and are not counted).
- Gotcha: in PowerShell `-a @claude` splats an undefined variable, so `-a` took `--plan` as the assignee. Fixed with '@claude', and recorded in Radberi-BacklogMd (skill and HISTORY).
- AC#7: tools/roadmap-status.ps1 uses only `backlog task/draft list --json`, `task view --json` and `milestone list --plain`. It was exercised against the live backlog, and against a sandbox copy (scratchpad\status-sandbox) with a pause comment, an inbox draft, two placed tasks and an unplanned Done task. Every section printed and the drift alert fired at 25 %. Fixed during testing: a one-element array unrolled under strict mode; ConvertFrom-Json had already parsed the dates (culture round-trip).
- Sweep: Radberi-PlanWrite now reads the tier label and ordinal (an unplaced task is placed before planning) and the backlog decisions; Radberi-BacklogMd's "review follow-ups" line was reconciled with drafts. The ProductionReadiness agent's "flag for backlog" needs no change: the orchestrator turns those into drafts.
- Probe comment "Probe comment for the status script; safe to ignore." was added to this task while checking the JSON shape; the CLI cannot remove comments.
- Remaining: AC#6 (second half: P0b applies one tier label to every open task) and AC#8 (P0 gate review).

2026-12-07, P0b applied (owner: "all as recommended"; batches run on the owner's behalf, branch chore/p0b-backlog):
- Batches 1, 4, 2, 3, 5 and 6 applied in that order, each rehearsed first on a copy of the same backlog (35 spot checks passed there and again on the real board; the real N-id map matched the rehearsal's exactly). One commit per batch.
- AC#6 evidence: batch 6's live verification reports 105 open tasks, 0 not placed; tiers must-v1 39, should-v1 45 (this task included), post-v1 21; `backlog doctor` clean; `roadmap-status.ps1` shows 0 unplaced.
- Drift baseline, taken before batch 3 archived anything, with -Since 2026-12-07 (PR #27's merge): 0 planned finished, 0 unplanned finished, 0 drafts waiting. AC#8's gate review measures from here.
- Decisions recorded with the answers: decision-017 (decision-001's reach), decision-018 (manual legs are smoke-window legs), decision-019 (2027 tripwire), decision-020 (RC matrix). doc-007 maps the audit's N-ids to task IDs.

P0 gate review, 2026-12-07 (recorded as r1.1 in the change log of docs/roadmap.md, with the drift row):
- Drift since the baseline (pwsh tools/roadmap-status.ps1 -Since 2026-12-07, taken before the tidy): 0 planned and 0 unplanned tasks finished, 0 % unplanned, 0 drafts waiting, 39 must-v1 left.
- Inbox empty; DRAFT-1 is an older draft that already has a milestone.
- Critical path unchanged from r1.
- Gate amended by the owner: owner step #8 (the review before going public) moves from the P0a gate to the P1 gate, after TASK-143's PR check (06 D-23). It sat in P0a only as a long-lead item for signing, which decision-003 removed.
- Owner step #5 confirmed: the dev config.huml modules-directory reads {year}.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: @claude
created: 2026-12-06T23:51:13Z

---

Probe comment for the status script; safe to ignore.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The roadmap's change protocol is live and the backlog follows it; the P0 gate has passed.

What changed:
- Radberi-BacklogMd, Radberi-PlanExecute and Radberi-FinishingDevelopmentBranch carry the protocol (PR #27):
  - work found mid-task becomes a draft with a "Found while" line;
  - the three-way rule (blocker, release threat, everything else);
  - a pause comment, and at most two In Progress tasks per stream;
  - triage at the end of each task and at each gate;
  - a scope check before the merge decision.
- Placement is one tier label plus an in-band ordinal. The CLI's default ordinal is the highest + 1000 (measured), so a default can land inside a band and the ordinal alone cannot mark placement.
- tools/roadmap-status.ps1 (read-only, CLI only) prints the phase, the In Progress tasks, the next ready tasks, the draft inbox, unplaced tasks, Must work left and drift since a date.
- P0b applied exactly one tier label to each of the 105 open tasks (PR #28; must-v1 39, should-v1 45, post-v1 21).
- The P0 gate review is recorded as r1.1 with its drift measures: 0 planned, 0 unplanned, 0 drafts waiting, 39 Must left.

Verification:
- PR #27 and PR #28: CI green (build and headless tests on 2025 and 2026, bundle, format).
- The status command run against the real board (0 unplaced); backlog doctor clean.
- No code changed, so no Revit smoke is owed.

Follow-ups: none new. The owner moved owner step #8 (the review before going public) to the P1 gate.
<!-- SECTION:FINAL_SUMMARY:END -->
