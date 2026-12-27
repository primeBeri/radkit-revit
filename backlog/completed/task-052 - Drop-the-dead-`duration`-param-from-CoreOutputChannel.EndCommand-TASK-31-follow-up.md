---
id: TASK-052
title: >-
  Drop the dead `duration` param from CoreOutputChannel.EndCommand (TASK-31
  follow-up)
status: Done
assignee: []
created_date: '2026-06-27T08:39:00Z'
updated_date: '2026-12-07T09:13:38Z'
labels:
  - tech-debt
  - output
milestone: m-7
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Output/CoreOutputChannel.cs
  - src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs
  - .claude/rules/wpf.md
priority: low
ordinal: 54000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** TASK-31 rewired the Output path so `OutputHistory` derives a command block's elapsed time from `StartedAt → endedAt`. `CoreOutputChannel.EndCommand(string outcome, TimeSpan duration)` now **ignores** its `duration` argument — it only forwards `outcome` plus `DateTimeOffset.Now` to `OutputState.EndCommand`. The param was kept solely so the existing `RadKitCommandProxy` call sites (`radkitChannel?.EndCommand(OutcomePhrase(result), sw.Elapsed)`) didn't need touching in TASK-31.

**Outcome:** Remove the unused `duration` parameter from `CoreOutputChannel.EndCommand` and update the two proxy call sites in `RadKitCommandProxy.cs` to `EndCommand(outcome)`. Confirm the rendered footer duration (reconstructed by the history) still matches expectations in the manual Revit Output smoke.

**Notes:** Trivial cleanup; no behaviour change. Files: `src/RadKit.Revit.Core/Output/CoreOutputChannel.cs`, `src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs`. Captured in `.claude/rules/wpf.md` (TASK-31 Output master/detail section).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:13:38Z

---

P0b backlog rewrite (2026-12 audit): archived because its milestone, m-7 M-Docs, is retired (02 m-7 verdict and H-11; 06 §2 row 0a and §5). The task is Done; nothing replaces it.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Dropped the ignored `duration` parameter from `CoreOutputChannel.EndCommand`. Signature is now `EndCommand(string outcome)`; it still forwards `outcome` + `DateTimeOffset.Now` to `OutputState.EndCommand`, and the history derives elapsed from the block's start→end timestamps. Updated both call sites in `RadKitCommandProxy.Execute` (success path line 95, catch path line 122) — the proxy keeps its `Stopwatch` for the structured `{Elapsed}ms` log lines, it just no longer passes elapsed to the channel. Refreshed the TASK-31 note in `.claude/rules/wpf.md`. Core builds clean (0 warnings/errors). DoD #2 (no deferred debt) and #3 (no HUML change) are N/A. Footer-duration render is verified by the sweep-level manual Revit Output smoke.
<!-- SECTION:FINAL_SUMMARY:END -->
