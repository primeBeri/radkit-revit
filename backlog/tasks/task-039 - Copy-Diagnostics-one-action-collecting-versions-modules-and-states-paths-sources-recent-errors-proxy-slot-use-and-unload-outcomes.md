---
id: TASK-039
title: >-
  Copy Diagnostics: one action collecting versions, modules and states, paths,
  sources, recent errors, proxy-slot use and unload outcomes
status: Done
assignee:
  - '@claude'
created_date: '2026-06-21T21:08:00Z'
updated_date: '2026-12-12T18:35:38Z'
labels:
  - route-to-v1
  - supportability
  - should-v1
milestone: m-3
dependencies:
  - TASK-100
priority: medium
ordinal: 33600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-36 (Should-v1). Merges TASK-6 AC#5-6 (the diagnostics half, split out per decision-011) with this task's original scope (.Analysis/Review_20260621.md §7.4, git-ignored). Support currently has only the About dialog (version and counts, AboutCommand.cs:17-23), a startup log line for proxy-slot use (ProxyTypePool.cs:101-122), log-only unload timeouts (ModuleLoader.cs:635) and bootstrap.log, which no Core code reads. pyRevit precedent: pyrevit env [--json] and doctor. Keep collection Revit-free: build a snapshot, then format it in a pure function, so the report is headless-testable. A startup notice naming failed modules is not part of this task (Post-v1, TASK-096).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A "Copy Diagnostics" action (Core ribbon panel or Module Management) collects: Core and Bootstrap versions, Revit version and build, .NET runtime version, the running Revit year, the config path, the Modules, Staging, Logs and Data paths, and the configured sources (name and type only).
- [x] #2 For each module: id, GUID, version, state and error message, with counts of Active, Error and Disabled modules.
- [x] #3 Proxy-slot utilisation for each pool (command, link, availability).
- [x] #4 Recent ALC unload outcomes (collected or timed out), the last N Warning/Error log entries, and the last bootstrap.log apply or quarantine outcome.
- [x] #5 The report is copied to the clipboard and saved as a timestamped file in the logs folder. Collection never throws: a section that fails is reported as unavailable.
- [x] #6 The formatter is covered by headless tests over a snapshot, seen failing first.
- [x] #7 About shows the Core, Revit and .NET versions and offers Copy Diagnostics (01 P-G13).
- [x] #8 The report names the log file this Revit writes, from AppLog.CurrentLogFile (moved from TASK-100 AC#5)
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
Self-approved (owner's standing delegation; usage floor ok, 18% left, floor 4.6%).
Design calls (mine): the entry point is the About dialog's 'Copy Diagnostics' command link (About is on the Core panel: AC#1 and AC#7 in one place, no ribbon layout change). Sources are reported by name and type only (no repo or share path). Every bootstrap.log line is an apply/restore/reinstall/quarantine event, so its last 3 lines are the last outcome (AC#4). The report holds the user's own local paths, by design; the user chooses whom to send it to.
Task 1 (Standard, TDD; rules: testing.md): Revit-free Core/Diagnostics: DiagnosticsSnapshot (records; each section a Part = value or 'unavailable: reason'), DiagnosticsReport.Format (pure), Save (timestamped file in the logs folder), DiagnosticsCollector.Section (the never-throw guard), UnloadHistory (session ring of 20), BootstrapLogTail, ModuleLine.From(record) with Active/Error/Disabled counts, recent Warning/Error log lines from LogEntry. Headless tests first.
Task 2 (Complex; rules: loader.md, commands.md, ui-service.md): ProxyTypePool.Utilisation(); ModuleLoader records each unload outcome (UnloadModule, ReleaseFailedLoad); App.CollectDiagnostics(revitVersion) composes the sections (Bootstrap version read from its loaded assembly, never bound); AboutCommand: a TaskDialog with Core, Revit (version, build) and .NET versions, counts, the staged Core line, and a Copy Diagnostics link that saves and copies the report, then says where it was saved (a clipboard failure is reported, not thrown).
Task 3: standard verification; Revit smoke on every year (About -> Copy Diagnostics via UIA; read the saved file); record results.
Task 4: ProductionReadiness Pass 1 (Complex task).
Task 5: learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Tests: DiagnosticsReportTests (18), 8 of the first 11 seen failing against a stub formatter (the 3 helpers written in full in the skeleton passed at once); the unnamed-source and config-not-loaded cases seen failing first; the two ModuleLifecycleTests fail with the recording switched off. Smoke leg 039-1 PASS on 2025, 2026 and 2027 (9 checks each), run before and after the review fixes. Review: ProductionReadiness Pass 1 (no Critical; I-1, I-2 fixed; M-1, M-3 to M-7 fixed; M-2 doc softened, root cause TASK-328) and Pass 2 (3 suggestions, all applied). Not taken: a Reload step in the smoke leg (the headless tests cover the recording). Standard verification after the last change: 1839 on each year, 0 warnings, format clean. Learning capture: the TaskDialog caption '{title} - {title}' is already in revit-manual-test-checklist; nothing to record.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:42Z

---

P0b backlog rewrite (2026-12 audit): update (absorbs TASK-6 AC#5-6 as the single V1-36 task; 06 AC#7). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-011.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
About now shows the Core, Revit (version and build) and .NET versions and offers Copy Diagnostics, which copies a support report to the clipboard and saves it as radkit-diagnostics-{year}-{yyyyMMdd-HHmmss}.txt in the logs folder, then says where it went and what failed. The report: Core and Bootstrap versions, Revit, .NET, the running year; the config and machine config paths, the update policy, the Modules, Staging, Logs and Data folders and this Revit's log file; each source by name and type only; each module's id, GUID, version, state and error with Active/Error/Disabled counts; each proxy-slot pool's use; the session's recent unload outcomes (a failed load's release worded as expected); the last 20 warnings and errors; and the last lines of bootstrap.log. It is built from a Revit-free snapshot by a pure formatter (headless-tested), each section collected apart so one that fails reads 'unavailable', with a backstop so the command never throws; when config.huml did not load, its values read unknown and the versions still appear. The loader records each unload outcome in a session ring of 20. New smoke leg 039-1 passes on all three years; docs/installation.md Troubleshooting describes the report. Follow-up: TASK-328 (a source failure's text can carry a share path into the log).
<!-- SECTION:FINAL_SUMMARY:END -->
