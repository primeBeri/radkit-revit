---
id: TASK-187
title: Repository AGENTS.md, imported by CLAUDE.md
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:31Z'
updated_date: '2026-12-09T14:50:31Z'
labels:
  - should-v1
milestone: m-13
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: docs
ordinal: 22700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-23: agents other than Claude Code read `AGENTS.md`, which does not exist here; the standard verification and conventions live only in `CLAUDE.md`, the rules and the skills.

- **Tier (after decisions):** should-v1 · V1-23 · Size S · Phase P1 · Owner legs: owner approval for the CLAUDE.md, skill and config edits
- **Depends on:** none
- **Decisions applied:** none (N-58 adds 2027 to the verification it lists)
- **Source:** 06 §3 N-41 (02 G-17; 05 A-09, §4, R-16, R-20; 01 P-H12)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 05 §4.2's AGENTS.md is committed
- [x] #2 `CLAUDE.md` starts with `@AGENTS.md` and keeps only Claude-specific content, with the combined length within budget
- [x] #3 These point to the new home of the standard verification: `backlog/config.yml:5`, and the skills at `Radberi-PlanExecute/SKILL.md:55`, `Radberi-FinishingDevelopmentBranch/SKILL.md:10` and `Radberi-CodeSimplification/SKILL.md:66`
- [x] #4 `CONTRIBUTING.md:8` (‘.NET 8 SDK’) matches `global.json:3`
- [x] #5 A review finds no contradiction between AGENTS.md, CLAUDE.md and the rules, including the `net8.0-windows` wording against the IconHelper's `net8.0`
- [x] #6 The Backlog.md managed block is regenerated into AGENTS.md with `backlog agents --update-instructions`, not by hand, and removed from CLAUDE.md
- [x] #7 The lockfile step in `CONTRIBUTING.md:27-30` is corrected
<!-- AC:END -->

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
2026-12-09 (Claude); the PR waits for the owner's approval, as the task requires:
- AC#1: AGENTS.md is committed. It follows 05 §4.2's split (4.1's table), but its text is today's CLAUDE.md moved verbatim, because the §4.2 draft predated 2027, .NET 10 and several rules. It holds the overview, structure, Build & Test Commands with the standard verification and extra tiers, architecture (Key Libraries folded in), conventions, testing, task management, the rules index and the Backlog block.
- AC#2: CLAUDE.md starts with @AGENTS.md and keeps Rules & Skills and Recording Learnings. Combined: 199 lines (AGENTS.md 163, CLAUDE.md 36). The budget line in Recording Learnings now covers both files.
- AC#3: the pointers now name AGENTS.md: backlog/config.yml's Definition of Done (the CLI refuses definitionOfDone and points to the file), PlanExecute, PlanWrite, FinishingDevelopmentBranch, CodeSimplification, TDD, revit-manual-test-checklist, the spec-reviewer prompt, the ProductionReadiness agent, Analyse.Architecture, rc-checklist.md, ci.yml's comment and Test-TrxGate's message.
- AC#4: CONTRIBUTING already said .NET 10 SDK, matching global.json 10.0.404.
- AC#5: the IconHelper targets net10.0 (not -windows), and AGENTS.md and build.md now say so. The System.Windows load-wall wording belongs to TASK-197 AC#10, which now targets AGENTS.md.
- AC#6: backlog agents --update-instructions was run for AGENTS.md through a pseudo-console (pywinpty in a scratch venv); only the version stamp changed (1.55.3 to 1.57.4). The block is gone from CLAUDE.md.
- AC#7: CONTRIBUTING's lockfile step restores the solution and both sample modules for each of the three years.
- .gitignore had /AGENTS.md (a per-clone local file); removed. Any other clone with a private AGENTS.md must move it aside before pulling, because git overwrites ignored files.
- History: .claude/history/claude-md.md, 'AGENTS.md split'.

2026-12-09 (Claude): the owner reviewed and merged PR #76 (2906bfd), which is the approval the task required. CI was green on the merged head (standard verification on all three years); the doc-only change needs no Revit tier.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A repository AGENTS.md now holds the shared agent instructions (overview, structure, Build & Test Commands with the standard verification and extra tiers, architecture, conventions, testing, task management and the regenerated Backlog.md block); CLAUDE.md imports it with @AGENTS.md and keeps only Claude-specific content (Rules & Skills, Recording Learnings): 199 lines combined. Every pointer to the standard verification (backlog/config.yml's DoD, the skills, the spec-reviewer prompt, the ProductionReadiness agent) names AGENTS.md. CONTRIBUTING's lockfile step covers the solution and both sample modules for each year; the IconHelper's net10.0 is stated correctly; /AGENTS.md is no longer gitignored. Reviewed and merged by the owner (PR #76).
<!-- SECTION:FINAL_SUMMARY:END -->
