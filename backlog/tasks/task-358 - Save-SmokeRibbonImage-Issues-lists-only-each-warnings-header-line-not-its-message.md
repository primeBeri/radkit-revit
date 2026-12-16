---
id: TASK-358
title: >-
  Save-SmokeRibbonImage: Issues lists only each warning's header line, not its
  message
status: Done
assignee:
  - '@claude'
created_date: '2026-12-16T00:52:28Z'
updated_date: '2026-12-16T09:50:06Z'
labels:
  - smoke
  - post-v1
milestone: m-20
dependencies: []
priority: low
ordinal: 90380
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-345 (validation). RadKitSmoke.psm1 Save-SmokeRibbonImage collects the session log's [WRN]/[ERR] lines, but RAD·kit's log writes each entry as a header line ('00:42:45.100 [WRN] [] [] [user:] [doc:]') with the message on the next line, so Save-RibbonImage.ps1 prints ten bare headers. Collect the line after each header too (or reuse the helper other legs use to read a session log entry), and add a Test-CiGuards case with a two-line entry.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Save-RibbonImage.ps1 lists each session warning and error with its message, not a bare header (live run on 2026)
- [x] #2 A Test-CiGuards case with two-line entries, an exception, a header-like message and a trailing header, red first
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
1. Select-SmokeLogIssue (pure, in RadKitSmoke.psm1): pair each WRN/ERR/FTL header with the message on its next line; Test-CiGuards case red first. 2. Save-SmokeRibbonImage uses it; README line. 3. Validation: Test-CiGuards, the helper on a real log, a live Save-RibbonImage run on 2026; CI. 4. Inline self-review. 5. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: Test-CiGuards all pass (the new case red first); live Save-RibbonImage on 2026: OK Light and Dark, messages shown, Revit.ini SHA-256 unchanged. No C# changed, so no build or suite locally; CI runs them. Review: inline, no finding. Learning capture: nothing. Drafts: none.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
`Save-RibbonImage.ps1` now lists each warning and error from the Revit session with its message. Before, it printed ten bare header lines. RAD·kit's log writes each entry as a header line (`09:03:00.950 [ERR] [module] [command] [user:] [doc:]`), puts the message on the next line, and then any exception.

## Change
- New `Select-SmokeLogIssue -Line` in `tools/smoke/RadKitSmoke.psm1`. For each WRN, ERR or FTL header it returns `time [LVL] message`, taking the message from the line after the header. That line counts only when it isn't itself a header.
- `Save-SmokeRibbonImage` uses it.
- *Minor call:* Fatal (FTL) entries are reported too. The old filter skipped them.
- The README says the lines carry their message.

## Tests
- A `Test-CiGuards` case on an invented log covers:
  - an INF entry left out;
  - a WRN with its message;
  - an ERR followed by an exception;
  - "[WRN]" inside a DBG message, which is not read as a header;
  - an FTL entry;
  - a WRN header at the end of the file with no message.
- The case was red before the function existed and is green now.
- A run on today's real 2026 log gives the messages.
- **Live run:** `Save-RibbonImage.ps1 -Year 2026` reported both images in the right theme, and every warning came with its message. `Revit.ini` was unchanged (SHA-256).
<!-- SECTION:FINAL_SUMMARY:END -->
