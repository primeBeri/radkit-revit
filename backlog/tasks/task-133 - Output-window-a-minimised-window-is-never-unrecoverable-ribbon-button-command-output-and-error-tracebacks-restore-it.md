---
id: TASK-133
title: >-
  Output window: a minimised window is never unrecoverable (ribbon button,
  command output and error tracebacks restore it)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-05T15:01:00Z'
updated_date: '2026-12-13T13:15:43Z'
labels:
  - ux
  - output-window
  - should-v1
milestone: m-19
dependencies: []
references:
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
priority: medium
type: bug
ordinal: 33700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why (user smoke, 2026-12-05, Revit 2026.5): the Output & Log window has a Minimise caption button (OutputWindow.cs:261-263), but it is an owned tool window with ShowInTaskbar = false (:146). When minimised it gets no taskbar entry and Windows parks it as a stub, so it is sometimes unrecoverable. All three surfacing paths ignore WindowState:

- the ribbon Output/Log button calls ShowOrActivate, which only calls Activate() on an existing window (:55-70);
- a failing RadKitCommandBase command writes its traceback and calls ShowOrActivate(showOutputTab: true) (RadKitCommandProxy.cs:123), so the traceback can stay hidden;
- command output calls EnsureVisibleForOutput (CoreOutputChannel.cs:73,88,98), whose EnsureVisibleCore returns early whenever the window is loaded, minimised included (:87-97).

Minimising is also possible without the button (Win+Down), so the restore fix is needed whatever is decided about the button. Options: (a) remove the Minimise button (Revit's own modeless palettes do not minimise), (b) keep it and guarantee recovery, (c) roll up to a title-bar strip. Recommendation: (a) plus the restore fix. Rules: .claude/rules/output-window.md, .claude/rules/wpf.md (custom WindowChrome caption buttons need manual verification).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The chosen minimise behaviour (remove, keep or roll-up) is decided with the owner and recorded in the task.
- [x] #2 The ribbon Output or Log button always restores a minimised window to Normal and activates it, however it was minimised (caption button or Win+Down).
- [x] #3 A command failure restores a minimised window to Normal on the Output tab, so the traceback is visible.
- [x] #4 Command output written while the window is minimised makes it visible without stealing focus from Revit, or the chosen alternative is recorded.
- [x] #5 Smoke-window leg, listed in TASK-146's checklist (decision-018), on every supported Revit year: minimise (if still possible), switch apps and back, re-open from the ribbon, run a failing command; the window is recoverable every time.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Part 1 (this PR, needed whatever AC#1 decides): WindowRecovery.Surface(window, activate) restores a minimised window (to maximised if it was) and activates it on request, or restores it without taking focus (ShowWindow SW_SHOWNOACTIVATE) for command output; ShowOrActivate (ribbon button, command traceback) and EnsureVisibleCore (output) go through it. Headless tests on a plain Window. Part 2, after the owner's AC#1 decision: the Minimise button per the decision, then AC#5's smoke leg on every year, added to TASK-146's checklist.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Part 1: WindowRecovery (Core/UI, WPF-only, so headless-tested). Activate() alone leaves a minimised window minimised: the tests failed on exactly that first (3 of 5). Restoring with activation sets WindowState = Normal (SW_RESTORE, so a window minimised from maximised comes back maximised); without, ShowWindow(SW_SHOWNOACTIVATE), falling back to WindowState = Normal if it is still minimised. Call: AC#2-4 merge now on headless evidence; the Revit smoke (AC#5) runs once, after AC#1's decision, on the final behaviour, rather than twice.

AC#4 reopened: the headless assertion that a quiet restore leaves the window inactive failed on a hosted runner (PR #6's 2026 leg). Activation depends on the test process's foreground rights, not on the code: locally even an activating restore (WindowState = Normal) activated nothing, and on the runner the window stayed active while minimised. The headless test now checks the restore only; whether Revit keeps focus is checked in AC#5's smoke leg.

AC#1 decided by the owner (MANUAL-CHECKS, 2026-12-13): A, remove the Minimise button; roll-up to a title-bar strip becomes a post-v1 task (TASK created alongside). Resume: remove the button, then AC#4 is moot for a window that cannot be minimised from its chrome (Win+Down still can, recovered by PR #5), then AC#5's smoke leg on 2025/2026/2027.

Owner decision A applied (2026-12-13): the Minimise caption button is removed. Headless OutputWindowChromeTests builds the real window and checks the title bar has Close and Maximise and no Minimise (red first: the filter matched 'Minimise'). Win+Down still minimises; WindowRecovery (PR #5) still restores it, so AC#4's quiet restore stays and is checked in the smoke. RC-81 in rc-checklist.md now lists the final steps (no button; Win+Down + ribbon; Win+Down + output; Win+Down + failing command), run by Claude per year. test-count-floor.psd1 raised from a stale 1240 to 1948 (master ran 1947 per year, plus this test). AC#4-5 remain: the RC-81 smoke on 2025/2026/2027 after merge.

RC-81 run 2026-12-13 by Claude as smoke leg 133-1 (tools/smoke/legs/task-133.ps1), Release builds of master 6e9deec: PASS on Revit 2025, 2026 (2026.5) and 2027. Each run: no Minimise in the title bar; minimised (ShowWindow SW_MINIMIZE, as Win+Down) then the ribbon's Output/Log button restored and activated it; minimised with Revit focused, AlphaModule's Create Demo output restored it while the foreground stayed Revit's; minimised on the Log tab, ThrowTest restored it on the Output tab and logged the exception. Revit closed by CloseMainWindow each time.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:55Z

---

P0b backlog rewrite (2026-12 audit): update (all three surfacing paths; typed bug; H-08). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---

created: 2026-12-13T01:54:06Z

---

Paused for the owner's AC#1 decision (MANUAL-CHECKS: remove / keep / roll up the Minimise button); resume with that, then AC#5's smoke leg on 2025, 2026, 2027.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A minimised Output & Log window can no longer be lost.
- The ribbon Output/Log button restores and activates it (PR #5, WindowRecovery).
- New output restores it without taking Revit's focus.
- A failing command restores it on the Output tab with the traceback.
- Per the owner's decision A, the Minimise caption button is gone (PR #29); Win+Down can still minimise it, and the paths above bring it back.
- A roll-up to a title-bar strip is TASK-343 (post-v1).

Tests:
- WindowRecoveryTests (5).
- OutputWindowChromeTests: the real window's title bar has Close and Maximise and no Minimise; seen red, then green.
- RC-81 is encoded as smoke leg 133-1 and passed on Revit 2025, 2026 and 2027, including the focus check that a headless runner cannot make.
<!-- SECTION:FINAL_SUMMARY:END -->
