---
id: TASK-17
title: >-
  M2.6-A — Output pane: per-command blocks (header/footer, ms time, duration,
  newest-on-top)
status: Done
assignee: []
created_date: '2026-06-21 09:10'
updated_date: '2026-06-21 21:03'
labels: []
milestone: m-9
dependencies:
  - TASK-16
priority: high
ordinal: 19000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Group output into per-command blocks emitted by the proxy (zero module-code change). New OutputEntryKind.CommandStart/CommandEnd; CoreOutputChannel.BeginCommand(title)/EndCommand(Result, TimeSpan) with lazy flush (start emitted on first body write; end only if started) so silent commands stay silent — Core-internal, no SDK change. RadKitCommandProxy calls Begin after channel creation (before Run) and End in the result switch + catch. OutputWindow renders each block as a FlowDocument Section with top Margin (blank line); CommandStart inserts a new Section at Blocks[0] (newest-on-top); body + inline cursor write into _currentBlock; CommandEnd appends footer + clears _currentBlock; ungrouped Core writes fall back to an implicit top block; auto-scroll → ScrollToHome; PopulateOutputPane rebuilds Sections newest-first. Header shows ms start time; footer shows completed/cancelled/failed + duration (N.NNs). Export/Copy unchanged (now includes block text).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each command that writes output renders as a block: header with yyyy-MM-dd HH:mm:ss.fff start time, body, footer with outcome + duration in seconds
- [ ] #2 Blank line separates blocks; newest block at top; scroll shows newest
- [ ] #3 Silent commands (no writes) emit no block
- [ ] #4 Inline composition, separators, element links and auto-show from M2.5 still work
- [x] #5 Existing 52 tests green + new unit tests for header/footer formatting and lazy-flush rule
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Implemented. OutputEntryKind.CommandStart/CommandEnd; Revit-free OutputBlockText (header/footer formatters) + OutputBlockState (lazy-flush state machine); CoreOutputChannel.BeginCommand/EndCommand delegate to them and flush the start on first body write. RadKitCommandProxy calls Begin before Run and End in the result switch + catch (OutcomePhrase maps Result). OutputWindow renders each block as a FlowDocument Section inserted at Blocks[0] (newest-on-top), body entries into _currentBlock via EnsureBlock, blank-line via Section margin, ScrollToEnd→ScrollToHome, PopulateOutputPane/Reset clear _currentBlock. Wipe commands' now-redundant manual WriteHeader removed. Builds 0 warnings; 6 new unit tests (OutputBlockText formatting + OutputBlockState lazy-flush) pass, 58 total green. AC#1–#4 (visual block/timestamp/duration/order, silent-command, M2.5 behaviours) need manual Revit 2026 verification.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
