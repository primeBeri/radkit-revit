---
id: TASK-200
title: UI robustness and contrast
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:56Z'
updated_date: '2026-12-13T02:38:15Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 34100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-06: the Copy and Open handlers in OutputPane and ModuleManagementDialog can throw into WPF, `OutputHistory` raises events for entries it does not keep, and secondary text uses the border brush, below 4.5:1 contrast (03 CQ-51, CQ-27, CQ-52).

- **Tier (after decisions):** should-v1 · V1-06 · Size M · Phase P2 · Owner legs: none
- **Depends on:** none. m-20 shows as Completed; this task reopens it as a rolling milestone (06 §2 row 7)
- **Decisions applied:** none
- **Source:** 06 §3 N-52 (03 CQ-51, CQ-27, CQ-52)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The Copy (`Clipboard.SetText`) and Open (`Process.Start`) handlers in OutputPane and ModuleManagementDialog are guarded: a failure is logged and shown, never thrown into WPF
- [ ] #2 `OutputHistory` raises `EntryAppended` only for kept entries, adds a one-shot truncation event and coalesces scrolling (headless)
- [ ] #3 A muted-foreground token with at least 4.5:1 contrast replaces the border brush as secondary text, including the module error message, with a contrast test, and the Log filter TextBox uses `DialogChrome.TextBox()`
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. AC#2 (headless, OutputHistoryTests/OutputBlockTextTests): OutputCommandBlock.Add reports kept; EntryAppended only for kept entries; one-shot BlockTruncated on the first dropped entry; OutputBlockText.TruncationNotice(block) gives a live marker while the block is open and the counted one once closed. OutputTabView routes BlockTruncated through the reducer's entry decision to OutputPane.AppendTruncationNotice; AppendLive coalesces its scroll (one pending, as LogPane). 2. AC#1: UiActionGuard.Run(action, work, show) logs and shows a failure, never throws (headless tests); OutputPane Copy, ModuleManagementDialog Open and LogPane's Open Log File through it. 3. AC#3: the dimmed token, its contrast test and the error message landed with TASK-297; the Log filter box becomes DialogChrome.TextBox() (STA test: code-built template). Module badge colours (LimeGreen ~2:1 on light) -> draft. 4. Revit smoke: Output Copy, truncation in a chatty command, Log filter box in Dark/Light.
<!-- SECTION:PLAN:END -->
