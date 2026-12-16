---
id: TASK-317
title: >-
  Logs: prune the pre-TASK-231 radkit-yyyyMMdd*.log files the per-year retention
  no longer matches
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T11:19:53Z'
updated_date: '2026-12-16T15:57:12Z'
labels:
  - logging
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 94420
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-231. Serilog's retainedFileCountLimit matches only the current template's prefix (radkit-{year}-), so the up to seven old-style radkit-yyyyMMdd*.log files in %APPDATA%\RadKit\Revit\Logs are never pruned. Harmless (at most seven files); a one-off start-up sweep of old-style names older than seven days would remove them.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Old-style radkit-yyyyMMdd*.log files older than seven days are removed at start-up; the current per-year files are untouched (headless test)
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
Task 1 (Standard, TDD): LogSession.SweepOldStyleFiles deletes radkit-yyyyMMdd[_NNN].log files older than seven days; AppLog.Initialize calls it after the logger exists, in its own try. A test is seen red first. Task 2: docs in core-config.md. Task 3: validation, R25/R26/R27, format, docs. Review: inline. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Red with the delete stubbed out, then green. Verified: R25/R26/R27 0 warnings, 2147/2147; format 0; docs no issues. The real log folder holds seven old-style files from 10-11 Dec; they go on the first starts after they are eight days old. Inline review: the call is guarded and runs after the logger exists, so it cannot cost the file sink; the regex uses [0-9]. Learning capture: nothing to record.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Start-up deletes the old-style, yearless log files (`radkit-yyyyMMdd[_NNN].log`) once they are more than a week old.

## Cause
Since TASK-231 each Revit year writes `radkit-{year}-yyyyMMdd.log`. Serilog's `retainedFileCountLimit` counts only files that match the current template, so the files written before then, under the old name, were never pruned.

## Change
- `LogSession.SweepOldStyleFiles(directory, nowUtc)` deletes files whose names match `^radkit-[0-9]{8}(_[0-9]+)?\.log$` and that were last written more than seven days before `nowUtc`.
- It is best-effort: a held or protected file is left for the next start.
- A per-year file can't match, because the year is followed by a dash.
- A session of unknown year still writes the old name, but it writes it within the week, so the sweep leaves its files.
- `AppLog.Initialize` calls it once the logger exists, in its own `try`, so a failure only logs a warning and never costs the file sink.
- `docs/conventions/core-config.md` states the retention: seven newest files per year, and old-style files deleted after a week.

## Tests
- `LogSessionTests.OldStyleFilesOlderThanAWeek_AreSwept_AndNothingElse`: red with the delete stubbed out, green with it. It keeps a four-day-old old-style file, per-year files, a `.txt`, a seven-digit name and an unrelated log.
- `TheSweep_OfAMissingFolder_DoesNothing`.
- R25, R26 and R27: 0 warnings, 2147/2147. Format and docs strict build pass.

## Also closed
TASK-363, as resolved by TASK-374: the one-off `ModuleLoaderTests` failure fits the `CommandRegistry` corruption that #79 fixed. Its notes explain the reasoning and when to reopen.
<!-- SECTION:FINAL_SUMMARY:END -->
