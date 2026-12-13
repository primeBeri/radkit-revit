---
id: TASK-029
title: Build a Revit-free OutputHistory ring-buffer model
status: Done
assignee: []
created_date: '2026-06-21 21:07'
updated_date: '2026-06-26 14:00'
labels: []
milestone: m-12
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Output/OutputHistory.cs
  - src/RadKit.Revit.Core/Output/OutputCommandBlock.cs
  - src/RadKit.Revit.Core/Output/OutputBlockText.cs
  - src/RadKit.Revit.SDK.Tests/OutputHistoryTests.cs
  - .claude/rules/wpf.md
priority: high
ordinal: 31000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Today the Output tab is a flat, unbounded stream rendered into one FlowDocument. The v2 master/detail design needs the buffer keyed *by command* and bounded. A pure POCO ring also extends the already-tested `OutputBlockState`/`OutputBlockText` logic and keeps the new feature unit-testable — and it resolves the unbounded-output-buffer concern from the architecture review.

**Outcome:** An `OutputHistory` ring buffer of command blocks (each = sequence, command name, start timestamp, outcome, elapsed, ordered entries), capped by a configured size (default 20) with a hard ceiling of 1000, plus a per-block entry soft cap that truncates with an explicit marker. Revit-free and unit-tested.

**Handoff context:** Model a distinct "current/open" block (the running command) vs closed history blocks, aligned with the existing `OutputBlockState` lazy-flush. Element-link entries continue to carry the raw `long` id, never a Revit object.

**Estimate:** ~1.5 ideal-dev-days.

Ref: `.Analysis/Review_20260621.md` §4.2 (unbounded buffer); brainstorm — output v2 model.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 OutputHistory holds command blocks, each carrying name, start time, outcome, elapsed and ordered entries, and references no Revit or WPF types
- [x] #2 The ring rolls over at the configured size, dropping the oldest command (unit-tested)
- [x] #3 The configured size is clamped to [1, 1000]; values above 1000 cap at 1000 (unit-tested)
- [x] #4 A per-command entry cap truncates an over-long block with an explicit '…N entries truncated' marker (unit-tested)
- [x] #5 A distinct current/open block is modelled versus closed history blocks, aligned with OutputBlockState lazy-flush
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added a Revit-free, command-keyed `OutputHistory` ring-buffer model for the Output-window v2 master/detail design.

**New types** (`src/RadKit.Revit.Core/Output/`, `internal`, POCO):
- `OutputCommandBlock` — one command's record: `Sequence`, `ModuleId`, `CommandName`, `Title`, `StartedAt`, `Outcome?`/`Elapsed?` (set on close), `IsOpen`, ordered `Entries`, and `TruncatedCount`. Internal `Add`/`Close` mutators only.
- `OutputHistory` — the ring: `Capacity` (`Math.Clamp(size,1,1000)`, default 20), `EntryCap` (default 5000), `Blocks` (oldest→newest, incl. open), `Current`. `BeginCommand`/`AppendEntry`/`EndCommand`/`Clear`.

**Reuse:** lazy-flush is delegated to the existing `OutputBlockState` (block created + enrolled on first write; silent commands enrol nothing). `OutputBlockText.TruncationMarker(n)` added for the AC #4 marker. Element links keep the raw `long` id — no Revit object retained.

**Behaviour:** ring rolls over dropping the oldest command; per-block entry cap is keep-head (first N kept, overflow counted in `TruncatedCount`); `Sequence` stays monotonic across `Clear()`.

**Tests:** new `OutputHistoryTests` (16 cases) covers every AC + sequence/clear. Full headless suite green (95/95).

**Scope:** model-only — not yet wired into the live `OutputState`/`CoreOutputChannel`/`OutputWindow`; that lands in TASK-30 (extract `OutputPane`) / TASK-31 (master/detail). No HUML change (config-size wiring is TASK-33).

**DoD:** decisions captured in `.claude/rules/wpf.md` (new "OutputHistory ring-buffer model" section). No deferred scope (integration already planned as TASK-30/31). No HUML schema change.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
