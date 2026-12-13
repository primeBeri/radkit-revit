---
id: TASK-149
title: 'Bug bar: a saved query and a tier on every open bug'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:19Z'
updated_date: '2026-12-07T23:07:59Z'
labels:
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: chore
ordinal: 15100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-31 admits no open High-priority or data-loss bug at 1.0. That can only be checked if every bug is findable by one query and carries a tier.

- **Tier (after decisions):** must-v1 · V1-31 · Size S · Phase P0-P1 (AC#4 at the RC) · Owner legs: none (the owner approves the CLI edits)
- **Depends on:** none
- **Decisions applied:** decision-001 (TASK-111 is typed bug only if its rescoped text still fixes shipped behaviour)
- **Source:** 06 §3 N-29 (02 G-16, H-08; 00 V1-31)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A documented backlog query lists open bugs: type `bug`, label `bug`, or a task whose description cites V1-31 because it describes incorrect shipped behaviour
- [x] #2 TASK-097, TASK-100, TASK-112, TASK-126 and TASK-133 are typed `bug` (TASK-111 too if its decision-001 scope still fixes shipped behaviour), and every open bug carries one tier label
- [x] #3 Every bug task created from the 06 plan is typed `bug` with its tier: N-01, 02, 03, 04, 07, 08, 09, 11, 12, 17, 21, 22, 24 and 47, plus N-16, N-23 and N-54 once reproduced
- [ ] #4 At the RC, the query shows no open High-priority or data-loss bug (V1-31's bar), and this is recorded in N-26
- [ ] #5 If N-16's scenario (run on the current code first) or N-23 AC#1 reproduces data loss, that task becomes a must-v1 bug
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Saved query = `backlog task list --type bug --exclude-status Done --plain`; it is complete because every bug is typed `bug` (a `bug` label without the type is flagged). Documented in the Radberi-BacklogMd skill (Bugs section) and enforced by a "Bug bar (V1-31)" section in tools/roadmap-status.ps1: open bugs by tier, the High-priority or `data-loss` bugs that must reach 0 at the RC, and flags for a bug label without the type, a bug without exactly one tier, and a bug without a priority.
2. Typing: AC#2's and AC#3's named tasks are already typed bug with one tier (P0b). TASK-210 (label bug, no type, no priority) typed bug, priority medium. TASK-111 stays chore under decision-001 (the fallback only fires when a legacy file exists, which 1.0 never writes) - reasoning noted on TASK-111. N-16/N-23/N-54 (TASK-172/179/199) are typed bug only once reproduced.
3. AC#4 waits for the RC (N-26); AC#5 waits for N-16/N-23's runs - task paused after the PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
ACs 1-3 delivered (2026-12-07):
- AC#1: the saved query is `backlog task list --type bug --exclude-status Done --plain`. It is documented in the Radberi-BacklogMd skill (Bugs: the V1-31 bar) and in the new "Bug bar (V1-31)" section of tools/roadmap-status.ps1. That section lists the open bugs by tier and the High-priority or `data-loss` bugs (10 High now, all must-v1, to reach 0 by the RC). It also flags a `bug` label without the type, a bug without exactly one tier, and a bug without a priority. The flags were checked by running the script against master's untyped TASK-210, where both flags fired.
- AC#2: TASK-097, 100, 112, 126 and 133 were already typed `bug` with one tier (P0b). TASK-111 stays a chore under decision-001; the reasoning is in its notes. TASK-210 is now typed `bug`, priority Medium.
- AC#3: all 14 named N-tasks are typed `bug` with one tier and a priority. N-16, N-23 and N-54 (TASK-172, TASK-179 and TASK-199) are not reproduced, so they stay as they are until reproduced.
- Verification: standard verification passes (R25 and R26 508/508, 0 warnings, format clean); the script runs cleanly.
- Owner gate: this task's text says the owner approves the CLI edits, so PR #37 is left for the owner to merge.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T23:07:59Z

---

Paused for the RC at AC#4; resume at the RC (N-26 records the query showing no open High or data-loss bug). AC#5 resumes if N-16's scenario (TASK-172) or N-23 AC#1 (TASK-179) reproduces data loss.

---
<!-- COMMENTS:END -->
