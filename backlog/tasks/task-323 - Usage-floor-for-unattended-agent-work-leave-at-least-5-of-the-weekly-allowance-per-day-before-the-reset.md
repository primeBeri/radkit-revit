---
id: TASK-323
title: >-
  Usage floor for unattended agent work: leave at least 5% of the weekly
  allowance per day before the reset
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T16:13:52Z'
updated_date: '2026-12-12T11:46:05Z'
labels:
  - should-v1
  - tooling
milestone: m-20
dependencies: []
ordinal: 33300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner request 2026-12-11. Keep it simple: one check at the start of each new task. No governor, no pacing engine, no per-tool-call hooks.

**Rule:** do not start a new task when the remaining weekly allowance is below **5% per day left before the reset**.
- With a Sunday 16:00 reset, that is at least 5% left at Saturday 16:00 and at least 20% at Wednesday 16:00.
- The floor falls linearly in between.

**Shape:**
- A small script reads the weekly usage percentage and the reset time. The likely source is the status line's `rate_limits`, saved to a file; check the current Claude Code docs for the field names.
- It prints `ok` or `stop`, with the used %, the floor and the reset time.
- The overnight routine (Radberi-PlanWrite) runs it before starting each new task. On `stop` it finishes the task in hand and starts nothing new.
- No reading means `stop` for unattended work.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A script reports ok or stop from the weekly used % and the reset time, with the floor = 5% x days left (tested at the owner's examples: Sat 16:00 => 5%, Wed 16:00 => 20%)
- [x] #2 The overnight routine runs it before each new task and, on stop, finishes the task in hand and starts nothing new; no reading means stop
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. tools/Test-UsageFloor.ps1: reads the saved meter (weekly used %, resets_at, reading time) and prints ok or stop with used %, floor and reset; floor = 5 x days left (fractional); no or stale reading (over 6 h) = stop; -Now and -MeterFile parameters for tests. Exit 0 ok, 1 stop.
2. The meter: a status-line hook writes the rate_limits fields to ~/.claude/budget/meter.json (user level, wired in ~/.claude/settings.json statusLine, chaining the owner's existing statusline-command.ps1 display).
3. Self-test cases in tools/ci/Test-CiGuards.ps1 (run by CI): the owner's examples (Sat 16:00 => floor 5, Wed 16:00 => floor 20), at and below the floor, no meter, stale meter.
4. Radberi-PlanWrite gains one step: run the check before planning a new task; on stop, finish the task in hand and start nothing new.
5. Verification: CI guards self-test; standard verification not needed (no product code) beyond format; live run against the real meter.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Set-up on the owner's PC (user level, not in the repo, 2026-12-12): ~/.claude/settings.json gains statusLine = pwsh -NoProfile -File ~/.claude/statusline-command.ps1. That script (the owner's existing one, never wired before) now saves rate_limits.seven_day {used_percentage, resets_at} plus at = now to ~/.claude/budget/meter.json through a temp file and a move, and shows 'wk N%'. Fixed in passing: the script read stdin from [Console]::In, which is empty under pwsh -File (piped stdin arrives as $input), and it assigned the parsed JSON to the automatic $input; it now reads $input and parses into $data. Backups: ~/.claude/backups/*.bak-task323. Live reading confirmed: 79% used, reset Sun 2026-12-13 16:00, check ok (floor 5.9%). Fields from code.claude.com/docs/en/statusline: percentages 0-100, resets_at Unix seconds, present for subscribers after the first reply; Claude Code drops the window once resets_at passes, so the check treats a reading from before the reset as no reading.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Unattended work now checks the owner's weekly usage floor before each new task.

- tools/Test-UsageFloor.ps1 reads ~/.claude/budget/meter.json (weekly used %, reset time, saved time) and prints ok or stop (exit 0 or 1). The floor is 5% x days left to the reset. No reading, one older than 6 hours, one from before the reset, or an unreadable one means stop.
- The owner's Claude Code status line writes the meter from rate_limits.seven_day (user-level set-up, recorded in the notes) and shows 'wk N%'.
- Radberi-PlanWrite: unattended runs run the check before a new task; on stop they finish the task in hand and end the loop.
- Tests: 9 cases in tools/ci/Test-CiGuards.ps1 (run by CI), at the owner's examples (Saturday 16:00 floor 5%, Wednesday 16:00 floor 20%), at and below the floor, and the four no-reading cases. Mutation-checked: loosening the floor fails 2 cases; removing the age check fails the stale case.
<!-- SECTION:FINAL_SUMMARY:END -->
