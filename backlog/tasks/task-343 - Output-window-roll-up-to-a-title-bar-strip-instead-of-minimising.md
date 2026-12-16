---
id: TASK-343
title: 'Output window: roll up to a title-bar strip instead of minimising'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-13T12:19:47Z'
updated_date: '2026-12-16T23:46:49Z'
labels:
  - post-v1
milestone: m-21
dependencies: []
priority: low
ordinal: 90370
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-133 (owner decision A, 2026-12-13). The Minimise button is removed for 1.0; the owner wants a roll-up later: the window collapses to its title bar in place (as some palettes do), keeping it on screen and recoverable, with the state remembered per session.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A roll-up control on the Output & Log window collapses it to its title bar and restores it
- [x] #2 A rolled-up window is restored by the ribbon button, a command's traceback and new output, as a minimised one was (TASK-133)
- [x] #3 Works in both themes on 2025, 2026 and 2027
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
Task 1 (Standard): OutputWindow gets a Roll up caption toggle (where Minimise was): RollUp collapses the body (tab strip, separator, content) to the 34 px title bar in place, MinHeight 0, NoResize, from Normal (a maximised window is restored first); Unroll brings back the remembered height. Bounds saving skips the rolled-up height. Surfacing (ShowOrActivate, EnsureVisibleForOutput) unrolls through an instance Surface(activate). Maximise while rolled up unrolls first. Headless StaFact tests (OutputWindowChromeTests), red first. Task 2: three-year verification; Revit UIA check on each year (roll up, the ribbon button and new output unroll it) with PrintWindow captures in both themes; owner look check in MANUAL-CHECKS. Review: inline against wpf.md and output-window.md. Self-approved (standing delegation; owner decision A asked for the roll-up).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification: headless R25/R26/R27 2179/2179 before the rebase onto #88 (+4 here; floor 2185 after it), zero warnings; format and docs clean. Leg 343-1 PASS on Revit 2025, 2026 and 2027. Theme captures (scratch leg, Revit.ini held and restored byte for byte, checked by hash): open and rolled up, light and dark, on all three years: the title bar alone when rolled up, chevron glyph flips; kept for the owner in the main checkout's artifacts/task-343 (git-ignored). Inline review against wpf.md and output-window.md: the toggle is a caption control hit-testable in chrome, themed through DialogChrome.Icon; a comment's direction fixed. Learning capture: nothing to record.

Owner's look (MANUAL-CHECKS, 2026-12-16): approved the twelve captures and the behaviour ('Looks and works great thanks!'). The strip and the chevron stay as they are.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The Output & Log window can roll up to its title bar. This is the roll-up the owner asked for when Minimise was removed (TASK-133, decision A).

## Change
- **A chevron toggle where Minimise was.** Rolling up collapses the tab strip, its rule and the content, leaving the 34 px title bar where the window stands.
  - A maximised window is restored first.
  - Rolled up, the window can't be resized (and so can't be maximised by a double-click). Maximise rolls it down first.
  - Rolling down brings back the height it had.
- **Every path that restored a minimised window now rolls it down too** (`OutputWindow.Surface`):
  - the ribbon button and a traceback, which activate it;
  - new output, which leaves Revit the focus.
- **The rolled-up height is never saved as the session's height**, so a reopened window comes back full size.
- The toggle's tooltip reads Roll up or Roll down. Its UI Automation name stays "Roll up", with its toggle state.

## Tests
- `OutputWindowChromeTests` (headless, StaFact), 4 new, red first against a do-nothing toggle:
  - rolling up leaves only the title bar, with no resize, and rolling down restores the height;
  - a maximised window is restored before it rolls up;
  - surfacing it, activated or not, rolls it down.
- New scripted smoke leg 343-1 (`tools/smoke/legs/task-343.ps1`, UI Automation only, no real input):
  - the toggle rolls it up and down;
  - rolled up, the ribbon button rolls it down and activates it;
  - Create Demo's output rolls it down without taking Revit's focus;
  - ThrowTest rolls it down.
<!-- SECTION:FINAL_SUMMARY:END -->
