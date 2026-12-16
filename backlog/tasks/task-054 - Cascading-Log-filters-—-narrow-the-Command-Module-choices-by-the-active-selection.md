---
id: TASK-054
title: >-
  Cascading Log filters — narrow the Command/Module choices by the active
  selection
status: Done
assignee:
  - '@claude'
created_date: '2026-06-29T20:09:00Z'
updated_date: '2026-12-16T17:04:55Z'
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
- [x] #1 Selecting a Module narrows the Command filter to only commands logged under that module
- [x] #2 Selecting a Command narrows the Module filter to only modules that logged that command
- [x] #3 A still-valid selection is preserved when the sibling filter changes; an invalidated selection falls back to "All"
- [x] #4 Rebuilding a sibling combo does not cause re-entrant SelectionChanged loops or spurious PopulateLogPane calls
- [x] #5 The distinct-choice computation is a Revit/WPF-free helper with headless unit tests
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard): LogFilterModel tracks (module, command) pairs and offers narrowed lists; LogFilterCombos syncs the two ComboBoxes with a re-entrancy guard; LogPane uses it. Headless tests red then green. Task 2: verification on three years, format, docs. Review: inline against output-window.md and wpf.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: R25/R26/R27 2175/2175, zero warnings; format and docs clean. Inline review against output-window.md: its LogPane ctor-order line now covers only the level combo; a new line says the Module and Command combos belong to LogFilterCombos. AC#3 note: with both drop-downs narrowing each other a user's pick never invalidates the other; the fallback covers a pair that does not fit (RestoreSelections), tested. No Revit look: LogPane only hands its two ComboBoxes to the helper, which is tested on real ComboBoxes headless. Learning capture: the rule line.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:44Z

---

P0b backlog rewrite (2026-12 audit): move (no milestone -> m-21; text unchanged; H-01). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The Log pane's Module and Command filters narrow each other.

## Why
Each drop-down listed every value in the buffer, so picking a module still offered every module's commands.

## Change
- `LogFilterModel` records the (module, command) pairs it sees in `Observe`.
  - `ModulesOffered` lists the modules that logged the selected command, and `CommandsOffered` the commands the selected module logged. With no selection, each offers everything, in first-seen order.
  - `SelectModule` and `SelectCommand` index those narrowed lists. A value the other drop-down no longer allows is cleared to "All".
  - `Revision` changes when a new module, command or pairing appears.
  - Pairs only grow, like the choices, so an eviction still changes no drop-down. TASK-339's fix still holds, and nothing reads the whole buffer to narrow a list.
- New `LogFilterCombos` (WPF only, no `OutputState`) keeps the two drop-downs in step.
  - It rebuilds a list only when it changed.
  - A guard ignores the `SelectionChanged` its own rebuilds raise, so each user pick re-filters the Log once, without the two drop-downs rebuilding each other.
- `LogPane` hands its drop-downs to it, replacing its handlers and the append-only `RefreshLogFilterChoices`.
- `output-window.md`: the constructor-order line now covers only the Level drop-down, and a new line says the Module and Command drop-downs change only through `LogFilterCombos`.

## Tests
- `LogFilterModelTests`, 7 new: narrowing both ways, indexing the narrowed list, a still-valid selection kept, a pair that doesn't fit falling back to All, and a new pairing of known values counting as a change.
- `LogFilterCombosTests`, 5 new (StaFact, real ComboBoxes): the items after each pick, the selection kept, and exactly one re-filter per pick, none when new entries arrive.
- They failed against a stub of today's behaviour first.
<!-- SECTION:FINAL_SUMMARY:END -->
