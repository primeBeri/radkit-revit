---
id: TASK-200
title: UI robustness and contrast
status: To Do
assignee: []
created_date: '2026-12-07T09:11:56Z'
updated_date: '2026-12-07T09:14:34Z'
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
