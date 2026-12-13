---
id: TASK-8
title: 'Command palette: find and run any loaded command by name'
status: To Do
assignee: []
created_date: '2026-06-15T21:48:00Z'
updated_date: '2026-12-07T09:14:39Z'
labels:
  - framework
  - ui
  - ux
  - post-v1
milestone: m-5
dependencies: []
priority: low
ordinal: 91200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: users must know which tab and panel a command lives on. pyRevit's Search finds and runs any command, including hidden ones (pyRevit v7.1 Search.pushbutton/script.py L19-L40). Outcome: a code-only WPF overlay (Pattern B, .claude/rules/wpf.md), opened from a Core ribbon button, that fuzzy-filters the commands of every Active module by name and tooltip and runs the chosen one through the existing proxy dispatch, exactly as a ribbon click would. Reuse the WPF-free FuzzyFilter/SelectionListModel (.claude/rules/ui-service.md). It is also the intended way to reach commands with no ribbon button (pyRevit .nobutton, P-A11; the original "delivery vehicle for no-button commands (A7)"). A manifest form for button-less commands is a follow-up; the palette lists them once it exists. A keyboard shortcut needs a spike on Revit's shortcut constraints; a ribbon button is enough for the first cut. Split from the old TASK-8: the settings dialog is now a sibling task (TASK-203), and the old AC#4 (startup loaded/failed summary) moved to TASK-096 (Post-v1). Post-v1 per docs/audit/2026-12/00-v1-definition.md:150.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A Core ribbon button opens the palette, and typing filters the commands of all Active modules by name and tooltip.
- [ ] #2 Choosing a command runs it through the same proxy dispatch as its ribbon button, with availability honoured (a greyed command cannot run).
- [ ] #3 Commands of Disabled or Error modules are not listed, and the list reflects reloads and updates.
- [ ] #4 Filtering and ranking are Revit/WPF-free and headless-tested.
- [ ] #5 Manual check on 2025 and 2026: open, filter, run; Escape or focus loss dismisses it.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:41Z

---

P0b backlog rewrite (2026-12 audit): rescope to the command palette (settings dialog split to its own task; AC#4 to TASK-096; "retire Module Management" dropped). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
