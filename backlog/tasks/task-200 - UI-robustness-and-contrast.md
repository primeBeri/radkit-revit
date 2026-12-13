---
id: TASK-200
title: UI robustness and contrast
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:56Z'
updated_date: '2026-12-13T02:47:42Z'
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
- [x] #1 The Copy (`Clipboard.SetText`) and Open (`Process.Start`) handlers in OutputPane and ModuleManagementDialog are guarded: a failure is logged and shown, never thrown into WPF
- [x] #2 `OutputHistory` raises `EntryAppended` only for kept entries, adds a one-shot truncation event and coalesces scrolling (headless)
- [x] #3 A muted-foreground token with at least 4.5:1 contrast replaces the border brush as secondary text, including the module error message, with a contrast test, and the Log filter TextBox uses `DialogChrome.TextBox()`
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
1. AC#2 (headless, OutputHistoryTests/OutputBlockTextTests): OutputCommandBlock.Add reports kept; EntryAppended only for kept entries; one-shot BlockTruncated on the first dropped entry; OutputBlockText.TruncationNotice(block) gives a live marker while the block is open and the counted one once closed. OutputTabView routes BlockTruncated through the reducer's entry decision to OutputPane.AppendTruncationNotice; AppendLive coalesces its scroll (one pending, as LogPane). 2. AC#1: UiActionGuard.Run(action, work, show) logs and shows a failure, never throws (headless tests); OutputPane Copy, ModuleManagementDialog Open and LogPane's Open Log File through it. 3. AC#3: the dimmed token, its contrast test and the error message landed with TASK-297; the Log filter box becomes DialogChrome.TextBox() (STA test: code-built template). Module badge colours (LimeGreen ~2:1 on light) -> draft. 4. Revit smoke: Output Copy, truncation in a chatty command, Log filter box in Dark/Light.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#3: the 4.5:1 dimmed token, ThemeTextContrastTests, the convention test against border-brush text and the module error message had already landed with TASK-297; this task adds only the Log filter box. AC#2's scroll coalescing is UI-only (no headless seam); the model half is headless. LogPane's Open Log File already had its own try/catch. Smoke (rvt-mcp, the real Output window, 5,010 entries): one live notice, line 4,999 shown and 5,000 not, '…10 entries truncated' after the end, on 2025.5, 2026.5, 2027.3; the Log filter box's template root paints #2D2D2D in Dark on all three (2026 toggled Dark and back to Light). The Copy/Open failure dialogs are not driven in Revit (a modal box would block the script); UiActionGuardTests cover the guard. Triage: DRAFT-002 -> TASK-340 (Mop-up, should-v1, low, ordinal 34150: Module Management badge colours ~2:1 on light).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Output and Module Management click handlers no longer throw into WPF, a truncated Output block is announced once instead of per dropped entry, and the Log filter box follows the theme.

- UiActionGuard.Run logs a handler's failure and shows it in a warning box, never throwing into Revit's dispatcher. Copy (OutputPane, Clipboard.SetText) and Open (Module Management, Process.Start) use it.
- OutputCommandBlock.Add reports whether it kept the entry; OutputHistory raises EntryAppended only for kept entries and a new BlockTruncated once, on the first entry past EntryCap. OutputTabView routes it through the reducer's entry decision to OutputPane.AppendTruncationNotice; OutputBlockText.TruncationNotice is uncounted while the block runs and counted once it ends. AppendLive keeps one scroll pending, as LogPane does.
- The Log filter TextBox is DialogChrome.TextBox(), so its code-built template paints RadBackgroundBrush instead of Aero2's SystemColors. The rest of AC#3 had landed with TASK-297.

Tests: UiActionGuardTests (3), two OutputHistoryTests (kept-only events and one truncation event; the notice before and after the end), a LogPaneUiTests STA test on the filter box's template. Smoke on 2025, 2026 and 2027 through the real Output window. Rule: output-window.md's Rendering bullet names BlockTruncated; history entry added. Triage: TASK-340 (badge contrast) promoted to Mop-up.
<!-- SECTION:FINAL_SUMMARY:END -->
