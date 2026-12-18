---
id: TASK-350.09
title: 'pyRevit Tools for RAD·kit: our own icons, read like pyRevit''s'
status: To Do
assignee: []
created_date: '2026-12-18T11:40:02Z'
labels:
  - pyrevit
  - ui
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: enhancement
ordinal: 41744
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18: the module's buttons should look like pyRevit's. Today no PNGs are committed, so every button shows the RAD·kit fallback mark and Core logs a warning per icon (gap analysis, 'Icons'). pyRevit's own icons are Icons8's (pyRevit CREDITS.md: 'Icons8 for the tool icons'); Icons8's help page says redistribution is 'strictly prohibited', so the owner chose (2026-12-18) our own icons, drawn with RAD·kit's Icon Helper (Material icons), chosen to read like pyRevit's. Icon rules: RAD·kit .claude/rules/icons.md; the _D/_L theme convention (AGENTS.md).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every button and menu item has committed _D and _L PNGs made with the Icon Helper, each glyph chosen to read like pyRevit's icon for that tool; none is copied from pyRevit or Icons8
- [ ] #2 Start-up on every year logs no missing-icon warning for the module
- [ ] #3 The owner approves the set in captures in both themes
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->
