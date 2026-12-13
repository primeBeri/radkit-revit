---
id: TASK-274
title: 'Output: keep writes outside a command from crowding out command history'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T06:02:04Z'
updated_date: '2026-12-10T13:09:15Z'
labels:
  - should-v1
milestone: m-20
dependencies: []
type: enhancement
ordinal: 31750
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-186 (Pass 1 I3, a consequence of decision-029). Two channels writing in turn outside a command end each other's ad hoc block, so each write becomes a block: a burst evicts every command block from the default 20-block ring, and each new block moves the Last-command view off the command the user ran. One chatty channel's block never ends, so past the 5000-entry keep-head cap its newest lines are hidden until a command runs. Options: one open ad hoc block per channel; no Last-command auto-advance to ad hoc blocks; a separate small ring quota for ad hoc blocks. Owner question in MANUAL-CHECKS §2 item 4.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Writes outside a command get their own share of the history (5 blocks, apart from output-history-size): a burst from channels writing in turn never evicts a command block; a new command evicts only the oldest command block
- [x] #2 'Last command' shows the newest command block and never moves to, or appends from, a block written outside a command; while no command block exists it shows the newest block, so the window never opens empty
- [x] #3 A block written outside a command that reaches the entry cap ends, and the channel's next write opens a fresh one, so its newest lines stay visible; command blocks keep keep-head truncation
- [x] #4 Headless tests pin the share, the Last-command block, the roll-over and the reducer; a Revit smoke on every installed year shows commands kept and Last command unmoved under a burst, and tab switches keep capturing
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan: scratchpad plan274.md (self-approved, owner's answer). 1. Model (OutputHistory): AdHocCapacity 5, per-kind eviction in Enrol; LastCommandBlock (newest command block, else newest block); ad hoc roll-over at EntryCap. TDD in OutputOutsideACommandTests/OutputHistoryTests. 2. View: OutputViewSelection's OnBlockStarted/OnEntryAppended/OnBlockEnded take the block Last command shows and act in Last-command mode only for it; OutputTabView passes history.LastCommandBlock; OutputPane's NewestBlock uses it (ShowView, Save current). 3. Docs: core-config.md output-history-size, output-window.md, OutputHistory remarks. 4. Standard verification + Revit smoke on 2025/2026/2027 (rvt-mcp writes outside a command from two channels, a command, UIA read of the Output pane, tab switches). 5. Inline self-review (3 implementation tasks, Standard/Trivial). 6. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-186 finish): should-v1, Mop-up, right after TASK-186. Waits on the owner's answer to MANUAL-CHECKS §2 item 4 follow-up; the recommendation there (no Last-command jump to ad hoc blocks, a small ring share for them) is the default if no answer comes.

Owner answer (MANUAL-CHECKS §2 item 4 follow-up, 2026-12-10): as recommended. 'Last command' never jumps to an outside-a-command block, and those blocks get their own small share of the history (about 5) so they can't push out commands.

Implemented (54d4fb8, 873f9b4, 156339c): OutputHistory.AdHocCapacity (5) with per-kind eviction in Enrol; LastCommandBlock (newest command block, else newest block); ad hoc roll-over at EntryCap. OutputViewSelection's OnBlockStarted/OnEntryAppended/OnBlockEnded take the block Last command shows and act in that view only for it (matched by Sequence); OutputTabView passes History.LastCommandBlock; OutputPane renders it and Save current resolves it. Headless: OutputAdHocShareTests (10) and 4 new OutputViewSelectionTests, including one wiring a real OutputHistory's events through the reducer as OutputTabView does (red seen first for each). Standard verification: R25/R26/R27 0 warnings, 1254/1254 tests each, samples, format. Revit smoke (RC record window 2a, RC-82.8; checklist RC-82 step 8) on 25.5.10.17, 26.5.0.55, 27.3.0.28 with this branch's Core deployed: rvt-mcp wrote a command then 30 lines outside a command from two channels in turn: model kept the command and 5 outside blocks, LastCommandBlock the command; UIA read of the pane: master list has the command and 5 'outside a command' rows, Last command shows only the command; after Output→Log→Output twice (SwitchTab, what the header clicks call) a new command appeared and the following outside write did not move the view. Claude's call within the owner's answer: the roll-over at the cap (the description's third symptom). Inline self-review against output-window.md, wpf.md, testing.md: no findings. Learning capture: output-window.md's caps and ad hoc bullets rewritten (the rule change is this design; history entry added); nothing else to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Output written outside a command (a module's event handler or OnRevitStartup, since TASK-186) no longer crowds out command history, as the owner answered (MANUAL-CHECKS §2 item 4).

- Its blocks get their own share of 5, apart from output-history-size: each kind evicts only its own oldest, so a burst from channels writing in turn never pushes out a command.
- 'Last command' shows the newest command block (OutputHistory.LastCommandBlock) and is never moved or appended to by output written outside a command. With no command block yet, it shows the newest block, so the window never opens empty.
- A full block written outside a command rolls over to a fresh one for its channel, so a chatty channel's newest lines stay visible; command blocks keep keep-head truncation. This was my call, covering the description's third symptom.

Docs: core-config.md (output-history-size), the output-window rule and its history, and RC-82 step 8 in the checklist.

Verification: standard verification on R25/R26/R27 (1254/1254 each); 14 new headless tests; a Revit smoke on 2025, 2026 and 2027 (model via rvt-mcp, pane via UI Automation, tab switches) recorded as RC-82.8 in the RC record.
<!-- SECTION:FINAL_SUMMARY:END -->
