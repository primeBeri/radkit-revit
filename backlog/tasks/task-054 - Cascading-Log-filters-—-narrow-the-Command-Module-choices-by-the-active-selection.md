---
id: TASK-054
title: >-
  Cascading Log filters — narrow the Command/Module choices by the active
  selection
status: To Do
assignee: []
created_date: '2026-06-29T20:09:00Z'
updated_date: '2026-12-07T09:14:40Z'
labels:
  - ui
  - output
  - enhancement
  - post-v1
milestone: m-21
dependencies: []
references:
  - src/RadKit.Revit.Core/UI/LogPane.cs
priority: low
ordinal: 91900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** In the Log pane the Module and Command filter combos are each populated independently from the whole buffer (`LogPane.RefreshComboFromEntries` walks every `OutputState.LogEntries` row), so selecting a Module does **not** narrow the Command combo — it still lists commands from every module. Observed during the TASK-49 manual smoke (2026-06-29).

**Outcome:** Dependent (cascading) filter choices — when a Module is selected, the Command combo lists only commands logged under that module (and ideally vice-versa: selecting a Command narrows the Module list). Choices reflect the current selection of the *other* filters; the level/text filters may optionally narrow them too, but the Module↔Command cascade is the core ask.

**Handoff context:** All in `src/RadKit.Revit.Core/UI/LogPane.cs`. The current reconcile (`RefreshLogFilterChoices` / `RefreshComboFromEntries`) is **append-only** (stale values are intentionally left in place). Cascading needs *rebuild* semantics: recompute each combo's items from the subset of entries that pass the **other** active filters, preserving the current selection when it is still valid and falling back to "All" (index 0) when it is not — mirroring the existing `currentFilter`-restore logic. Watch the re-entrancy: a `SelectionChanged` handler that rebuilds the sibling combo can refire `SelectionChanged`; guard with a reentrancy flag or suppress events during the rebuild. Consider extracting the pure "given entries + active filters → distinct choice lists" computation into a Revit/WPF-free helper so it can be **headless-tested** (the rest of `LogPane` is WPF-bound and untestable headless — see `.claude/rules/testing.md`).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Selecting a Module narrows the Command filter to only commands logged under that module
- [ ] #2 Selecting a Command narrows the Module filter to only modules that logged that command
- [ ] #3 A still-valid selection is preserved when the sibling filter changes; an invalidated selection falls back to "All"
- [ ] #4 Rebuilding a sibling combo does not cause re-entrant SelectionChanged loops or spurious PopulateLogPane calls
- [ ] #5 The distinct-choice computation is a Revit/WPF-free helper with headless unit tests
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
created: 2026-12-07T09:12:44Z

---

P0b backlog rewrite (2026-12 audit): move (no milestone -> m-21; text unchanged; H-01). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
