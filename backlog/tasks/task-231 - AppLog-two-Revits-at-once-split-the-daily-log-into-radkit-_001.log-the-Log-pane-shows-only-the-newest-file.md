---
id: TASK-231
title: >-
  AppLog: two Revits at once split the daily log into radkit-*_001.log; the Log
  pane shows only the newest file
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T02:11:07Z'
updated_date: '2026-12-11T11:20:10Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 33440
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-217 (Pass 1 review, out of scope). AppLog's file sink is not shared, so a second Revit (another year) rolls to radkit-YYYYMMDD_001.log while the first holds the daily file. LogPane.cs:715 reads only the newest file, so a user with two years open sees half the story. The smoke harness now refuses to run beside any Revit for the same reason. Consider shared: true on the sink, or per-year file names.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each Revit year writes its own log file, so two years open at once never split one story; the Log pane's Open Log File opens this Revit's file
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree RadKit-s96, branch fix/task-231-100-log-file. One branch for TASK-231 and TASK-100: per-year file names are TASK-231's fix and TASK-100's AC#6, and both rewrite the same lines of AppLog and LogPane.

**Task 1:** Revit-free `Logging/LogSession`: the file template, the opened-file recorder, and the session enrichment
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `record LogSessionInfo(RevitVersion, RevitBuild, int? RevitYear, CoreVersion, ProcessId)`.
- `FileTemplate(dir, year)`: `radkit-{year}-.log`, or `radkit-.log` when the year is unknown.
- `OpenedFileRecorder : FileLifecycleHooks` records the path Serilog actually opened, a `_NNN` roll included.
- `WriteToFile(LoggerConfiguration, dir, year, recorder)` and `Enrich(LoggerConfiguration, info)`, so AppLog and the tests share the configuration.
- Headless tests with real Serilog file loggers in a temp directory:
  - two loggers, same year, same day → `radkit-2026-<date>.log` and `…_001.log`, each recorder holding its own file;
  - two years → two files, no roll;
  - events carry RevitYear, ProcessId and CoreVersion.
- Rules: `output-window.md`, `testing.md`.

**Acceptance Criteria:**
- Tests are seen failing first.
- No Revit or WPF type in `LogSession`.

**Task 2:** Wire it in
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `AppLog.Initialize(config, session)` uses `LogSession`. `CurrentLogFile` is the recorder's path and replaces `CurrentLogPath`.
- The first line names the Revit version and build, the year, the Core version and the process id.
- `App` builds the session info from `ControlledApplication` (`SubVersionNumber`, `VersionBuild`), `RunningRevitYear`, `CoreVersionInfo.Current` and `Environment.ProcessId`.
- `LogPane`'s Open Log File opens `CurrentLogFile` exactly; the newest-by-name guess is gone. With no file yet, it shows the existing message.

**Acceptance Criteria:**
- TASK-100 AC#1, #3 and #6.
- TASK-231: each Revit writes its own year's file, and the pane opens it.

**Task 3:** Docs and the smoke harness
**Complexity:** Trivial
**Description:**
- The log file names in `core-config.md` and the troubleshooting section of `installation.md`.
- `RadKitSmoke.psm1` reads only its year's files (`radkit-{year}-*.log`), with comments updated.
- TASK-100 AC#5 (Copy Diagnostics reports the path) moves to TASK-039 as an AC, since TASK-039 isn't built yet.

**Task 4:** Validation
- Standard verification on every year.
- Revit smoke:
  - 2025 and 2026 at once: each writes its own year file whose first line names its year and pid, and each Open Log File opens its own file (checked through the opened process's command line);
  - 2026 twice at once: the second rolls to `_001`, and each opens its own;
  - leg198 (Log pane) on every year.

**Task 5:** Inline self-review against `output-window.md`, `wpf.md` and `testing.md`.
**Task 6:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-09T02:31:10Z

---

Triage (TASK-217): Bug Fixes, should-v1. Pre-existing; affects only a user with two Revit years open at once (the Log pane then shows half the story). No data or start-up risk.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Each Revit now writes its own year's log file, starts it with a line naming itself, and its Open Log File opens exactly that file. This lands TASK-231 and TASK-100 together: the per-year names are TASK-231's fix and TASK-100's AC#6, and both rewrite the same lines.

## Changes
- **`Logging/LogSession` (new, Revit-free):**
  - `FileTemplate`: `radkit-{year}-.log`, to which Serilog adds the date, so the file is `radkit-2026-20261211.log`; `radkit-.log` when the year is unknown.
  - `OpenedFileRecorder`, a Serilog `FileLifecycleHooks`, records the file the rolling sink actually opened. That includes `_001` when another Revit of the same year holds the day's file, and Serilog resuming the day's highest-numbered file on a later start.
  - `Enrich` puts RevitYear, ProcessId and CoreVersion on every event.
  - `WriteSessionLine` writes the first line: "RAD·kit session: Revit 2026.5 build 26.5.0.55 (year 2026), Core 0.9.1, process 44960".
- **`AppLog.Initialize(config, session)`** uses these. `CurrentLogFile` (the recorded file) and `CurrentLogDirectory` replace the template-only `CurrentLogPath`. `App` passes the Revit version (`SubVersionNumber`), build, year, Core version and pid.
- **`LogPane` Open Log File** opens `CurrentLogFile`; the newest-by-name guess is gone. With nothing written yet it opens the folder, and with no file sink it shows the existing message.
- **Docs:**
  - `installation.md` troubleshooting;
  - `core-config.md`;
  - the RC checklist (RC step for 2025+2026+2027 and the Expect convention);
  - `tools/smoke` (README and harness): a session reads only its year's files, and the reason it refuses to start beside another Revit is corrected;
  - the manual-test skill.
- **TASK-100 AC#5** (Copy Diagnostics reports the path) moved to TASK-039 as its AC#8, since TASK-039 isn't built yet.

## Verification
- **Standard on 2025, 2026 and 2027:** 0 warnings, format clean, headless 1685/1685 on each year.
- **In-Revit:** 55/55 on each year.
- **Side by side in Revit** (scratch leg: real Revits, UI Automation, and the command line of the Notepad++ that Open Log File started):
  - 2025 + 2026, 2026 + 2026 and 2026 + 2027: 9/9 checks PASS each.
  - In each case, each session writes its own file, the files differ, and no other session's line is in it.
  - The first line names its Revit version and build, year, Core and pid.
  - Open Log File opens exactly its own file, `_001` included.
- **Log pane smoke on every year** (leg198): 5/5 PASS on 2025, 2026 and 2027.
- **Headless:** `LogSessionTests` (6), seen failing to compile first, run on real Serilog file loggers: two of one year roll to `_001`, each recording its own; two years write two files; the enrichment; the session line.

## Review
- **Inline self-review** against `output-window.md` (`History` stays lazy; the Output sink is untouched), `wpf.md` and `testing.md` (`LogSession` is Revit-free and WPF-free).
- **Learning capture:** nothing to record.

## Draft triage
- **The old log files' retention → TASK-317** (Mop-up, low, ordinal 94420). Serilog's retention matches only the new `radkit-{year}-` prefix, so up to seven old `radkit-yyyyMMdd*.log` files are never pruned: harmless, and not this branch's fix.
<!-- SECTION:FINAL_SUMMARY:END -->
