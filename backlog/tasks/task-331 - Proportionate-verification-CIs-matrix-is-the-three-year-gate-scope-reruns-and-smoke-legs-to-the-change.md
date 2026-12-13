---
id: TASK-331
title: >-
  Proportionate verification: CI's matrix is the three-year gate; scope reruns
  and smoke legs to the change
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T21:30:31Z'
updated_date: '2026-12-12T21:32:01Z'
labels:
  - should-v1
  - process
milestone: m-20
dependencies: []
priority: medium
ordinal: 33300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner request 2026-12-12: the testing regime spends a lot of time rerunning the same tests. Measured on TASK-322: the local three-year standard verification ran three times and CI once, on the same machine, with the same checks; the reruns after review fixes covered code the fixes could not affect; the in-Revit suite ran on all three years after cosmetic changes. CI takes about 8.5 minutes, an in-Revit run about 50 s per year, a smoke leg file about 10 minutes per year. Change the conventions: before push run the fast loop plus a build of any year whose code changed; CI's matrix on the final commit is the standard verification (the local three-year loop only when CI is unavailable or for build and packaging changes); scope re-verification after review fixes to what they can affect; run the smoke legs the change touches, the full set at RCs and smoke windows. The in-Revit and red-first runs stay as they are.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 AGENTS.md defines the pre-push check and makes CI's matrix on the final commit the standard verification, line-neutral (AGENTS.md plus CLAUDE.md stay under 200 lines)
- [x] #2 PlanExecute, PlanWrite, FinishingDevelopmentBranch, CodeSimplification, the ProductionReadiness agent and revit-manual-test-checklist say the same, with no copy of the old rule left
- [x] #3 Re-verification after review fixes and smoke legs are scoped to what the change touches; the full smoke set runs at RCs and smoke windows
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The conventions now make CI's matrix on the PR's final commit the standard verification, and scope local runs to what can catch something sooner: before push the fast loop, the format check when code changed and a build of any year whose code changed; after review fixes only what the fixes can affect; smoke legs the change touches, every leg file at RCs and smoke windows. The local three-year loop stays for CI outages, build/packaging/per-year changes and local merges. The in-Revit tier and red-first runs are unchanged. Measured basis (TASK-322): three local three-year runs plus one CI run of the same checks on the same machine, none finding anything; CI about 8.5 min, in-Revit about 50 s per year, a smoke leg file about 10 min per year. Swept: AGENTS.md (199 lines with CLAUDE.md), PlanExecute, PlanWrite, FinishingDevelopmentBranch, CodeSimplification, the ProductionReadiness agent, revit-manual-test-checklist; history in .claude/history/claude-md.md. Rejected: dropping CI years, parallel Revit years, path-filtering the template job.
<!-- SECTION:FINAL_SUMMARY:END -->
