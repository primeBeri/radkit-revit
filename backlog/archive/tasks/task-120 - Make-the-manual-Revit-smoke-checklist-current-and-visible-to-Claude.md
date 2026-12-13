---
id: TASK-120
title: Make the manual Revit smoke checklist current and visible to Claude
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T11:56:00Z'
updated_date: '2026-12-05T16:35:38Z'
labels: []
milestone: m-20
dependencies: []
type: chore
ordinal: 117000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The baseline manual smoke checklist lives at .github/skills/revit-manual-test-checklist/SKILL.md (a Copilot skill path Claude does not load) and is written for Revit 2025 only, while the dev default is 2026 and both years ship. CLAUDE.md (Build & Test Commands) now cites it as the manual tier. Found in the 2026-11-08 audit.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Checklist covers both Revit years (2025 and 2026)
- [x] #2 Either moved to .claude/skills/ (and CLAUDE.md updated) or kept for Copilot with a Claude-visible copy, decided with the user
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
User decided (2026-12-05): move to .claude/skills. git mv to .claude/skills/revit-manual-test-checklist/SKILL.md; rewritten for both years (per-year build configuration, Addins and Modules paths table; startup, ribbon in both themes, modules incl. wrong-year rejection, command + element link, reload/hot-reload, exit; record which years ran). Removed stale steps (fix Revit DLL reference paths; plain dotnet build = 2026 only; Revit 2024 decision). CLAUDE.md and Radberi-PlanExecute point at the skill; the harness lists it. .github/skills is now empty and removed. Standard verification both years 490/490, format clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The manual smoke checklist is now a Claude skill (.claude/skills/revit-manual-test-checklist) covering Revit 2025 and 2026, with stale steps removed; CLAUDE.md and PlanExecute reference it.
<!-- SECTION:FINAL_SUMMARY:END -->
