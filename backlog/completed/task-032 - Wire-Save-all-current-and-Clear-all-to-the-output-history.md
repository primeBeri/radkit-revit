---
id: TASK-032
title: Wire Save (all + current) and Clear-all to the output history
status: Done
assignee: []
created_date: '2026-06-21 21:07'
updated_date: '2026-06-27 11:00'
labels: []
milestone: m-12
dependencies:
  - TASK-029
modified_files:
  - src/RadKit.Revit.Core/Output/OutputHistoryText.cs
  - src/RadKit.Revit.Core/Output/OutputHistory.cs
  - src/RadKit.Revit.Core/UI/OutputPane.cs
  - src/RadKit.Revit.SDK.Tests/OutputHistoryTextTests.cs
  - src/RadKit.Revit.SDK.Tests/OutputHistoryTests.cs
  - .claude/rules/wpf.md
priority: medium
ordinal: 34000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** With a bounded per-command history, Save and Clear should act on the whole buffer, with an option to save just the focused command for sharing one command's output.

**Outcome:** Save exports the entire retained history (up to the cap); a save-current option exports just the focused command's block; Clear empties the whole ring with defined mid-run behaviour.

**Handoff context:** Depends on the OutputHistory model. Define and implement what Clear does while a command is running (clear history; handle the live block without corruption).

**Estimate:** ~0.5 ideal-dev-day.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Save exports the entire retained command history up to the configured cap
- [x] #2 A save-current action exports only the focused command's block
- [x] #3 Clear-all empties the entire history ring
- [x] #4 Clear behaviour while a command is running is defined and safe (history cleared; live block handled without corruption)
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Brought Save/Clear in line with the TASK-31 history model.

**Save (AC#1/#2):** new `Output/OutputHistoryText` serialiser (Revit-free, headless-tested) — `All(history)` / `Block(block)`, composing `OutputBlockText`. A plain-text twin of `OutputPane.RenderEntryInto` (attribution + inline composition), pinned by `OutputHistoryTextTests`. Confirmed Save-only divergences from Copy/screen: blocks oldest-first; `Separator` as a visible rule; `ElementLink` as `label (id: N)`.

**Toolbar:** `OutputPane` reworked to Copy / Save all / Save current / Clear all. Copy stays FlowDocument-WYSIWYG; Save all → `OutputHistoryText.All(History)`; Save current → `OutputHistoryText.Block(focused)` where the focused block resolves from the stored `_currentMode` (Last→newest, Pinned→that block, All→null/disabled); shared `SaveTextToFile` helper.

**Clear-all (AC#3/#4):** AC#3 already held (relabel "Clear"→"Clear all"). AC#4: `OutputHistory.Clear()` now re-arms a mid-run command — if a block is open it is dropped but the command keeps running into a fresh block on its next write (next sequence id, original StartedAt), instead of silently dropping post-clear output. Real trigger is a command calling `output.Clear()` mid-execution.

**Tests:** 134 headless pass (12 new `OutputHistoryTextTests` + 4 `Clear_WhileRunning_*`). All WPF/Revit paths verified manually in Revit 2026 (Save all/current files, Save-current greyed in All view, Clear-all, mid-run clear-and-continue).

Rules captured in `.claude/rules/wpf.md`. Follow-up TASK-053 logged for the optional shared line-model refactor (renderer vs serialiser duplication).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
