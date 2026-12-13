---
id: TASK-214
title: 'Ribbon: show a module''s refused tabs and panels in Module Management'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T23:26:25Z'
updated_date: '2026-12-11T03:08:31Z'
labels:
  - should-v1
milestone: m-3
dependencies: []
priority: medium
type: enhancement
ordinal: 33200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-145 (Pass 1, I-2). A module whose tab is refused at startup (Revit's 20-custom-tab limit, shared with other add-ins) or whose panel is refused (100 per tab) stays Active with a partial ribbon; the only trace is Log.Error lines. ModuleRecordState has no non-fatal warning field, so Module Management shows it healthy. Idea: a non-fatal note on the record that the dialog renders, or one Output-window notice listing the skipped panels. TASK-145 decided 'fails alone' = only its refused panels are skipped.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ModuleRecordState carries non-fatal notes; a refused tab or panel adds one naming it and Revit's limit
- [x] #2 Module Management shows the note on the module's row without changing its Active state (headless test on the record; manual or in-Revit check of the row)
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
# TASK-214 plan: a module's refused tabs and panels show in Module Management

> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

**Design calls (minor, recorded on the task):**
- `ModuleRecordState.Notes`: a `List<string>` of non-fatal notes, which never changes `State`. Revit-free, so a
  headless test can build a record with notes.
- **Every** panel `RibbonBuilder.BuildAll` skips adds one note. One helper writes both the existing log line and the
  note, so the two cannot drift. The note reads "Panel '{panel}' on tab '{tab}' was not added to the ribbon: {reason}".
  The reasons already name the limit: `PanelPlan.TabLimitReason`, `PanelLimitReason`, a failed tab, or an ownership
  conflict (decision-016). A conflict is not a Revit limit, but it is the same symptom (a missing panel with only a
  log trace), so it is noted too.
- **Lifetime:** refused panels stay missing for the session, so the notes must last as long.
  - `ReloadModule` and the update paths reuse the record, so its notes stay.
  - `ReloadAll` recreates the records, so the notes are carried across by `DirectoryPath`, as `RibbonBeforeUpdate`
    already is.
  - `LoadModule` never clears them.
  - An exact duplicate is not added twice.
- `ModuleRowModel.RibbonNotes` joins the notes, and `AddDetailLines` renders it with the update, failure and repair
  lines. The row's state stays Active.

**Task 1:** the record's notes, the row model, and carrying the notes across ReloadAll (headless).
**Complexity:** Standard · **Skills:** Radberi-TDD · Rules: loader.md, testing.md
**AC:**
- `ModuleRowModel.From` on an Active record with notes gives `RibbonNotes`, and its state stays Active.
- No notes gives null.
- `ReloadAll` keeps a module's notes (headless, with the fake ribbon sync).

**Task 2:** `RibbonBuilder.BuildAll` adds the note at each skip; the dialog renders it.
**Complexity:** Standard · Rules: ribbon.md, wpf.md
**AC:** each skip path adds the note through the shared helper. This is not headless-testable (`RibbonBuilder`), so
it is verified in Revit.

**Task 3:** Validation.
- Standard verification on every year.
- In Revit on 2025, 2026 and 2027: install the Happy fixture with a ribbon on 20 extra custom tabs, so Revit refuses
  the last ones. Open Module Management and expect the row to read Active and carry the note naming the tab limit.
  Driven by UIA, using leg295's helpers.

**Task 4:** inline self-review. **Task 5:** learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Calls: notes are a record-level channel (ModuleRecordState.Notes/AddNote, de-duplicated), separate from RibbonSyncReport (a reload's outcome); every panel either build path skips gets one (BuildAll: plan conflict, plan limit, refused tab, Revit's panel limit, a failed build; BuildModuleRibbon: the same, plus a new InvalidOperationException catch naming the panel limit). Reload Modules carries notes by DirectoryPath: the panels stay missing for the session. Accepted edge: a note stays if a later in-session diff builds the panel (needs a manifest remove-and-re-add). Verification: standard on 2025/2026/2027 (1497 tests each, 0 warnings, format clean); UIA leg (Happy fixture with 21 extra tabs) PASS 6/6 on all three years: the row stays Active and lists one note per refused panel (5/5/4: Revit refused one tab for other add-ins, the plan the rest). The leg's first run miscounted (its regex missed the 'could not create tab' log shape), fixed and rerun. RC-21 step 4 and the leg index updated. Review: inline self-review, nothing to change. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module whose tab or panel Revit refused (20 custom tabs per session, 100 panels per tab), or whose panel another module owns, stays Active and now says so on its Module Management row: one line per panel, 'Panel '{panel}' on tab '{tab}' was not added to the ribbon: {reason}.' ModuleRecordState gains non-fatal Notes; both ribbon build paths (start-up BuildAll and the in-session BuildModuleRibbon) add one beside each skip's log line; ModuleRowModel.RibbonNotes carries them to the row; Reload Modules keeps them. Verified: standard verification on 2025/2026/2027 (1497 tests each); a UIA leg on every year (a fixture with 21 extra tabs: Active row, one note per refused panel).
<!-- SECTION:FINAL_SUMMARY:END -->
