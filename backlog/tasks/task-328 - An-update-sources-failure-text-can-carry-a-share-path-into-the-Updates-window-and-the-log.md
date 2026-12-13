---
id: TASK-328
title: >-
  An update source's failure text can carry a share path into the Updates window
  and the log
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T18:24:49Z'
updated_date: '2026-12-12T19:01:26Z'
labels:
  - bug
  - should-v1
milestone: m-19
dependencies: []
priority: low
ordinal: 33620
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-039 (Pass 1 review, M-2). UpdateCatalogue puts the raw ex.Message into FailureReasons; UpdatePlanner.NamedFailures includes it in the summary the Updates window shows, and App logs it as a Warning when the module comparison did not finish. For an unreachable path source the text is e.g. Access to the path '\\nas\radkit' is denied, so a share path reaches the Log pane and, through it, Copy Diagnostics' recent warnings. Consider naming the source instead of quoting its path (installation.md now says a quoted warning can name one).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Copy Diagnostics' recent warnings and errors never quote a configured path source's location (as configured or expanded) or a GitHub source's repo: each reads as a label naming the source's type and name, or 'unnamed'
- [x] #2 The Updates window and the log keep the full failure text, which the admin on this machine needs to fix the source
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
Self-approved (owner's standing delegation; usage floor ok).
Decision (my call): redact in the report, not at the source. The Updates window and the log stay on this machine, where the share path is what an admin needs to fix an access-denied source; the report is what leaves it, and already lists sources by name and type only. An unnamed source's DisplayName is its location, so the replacement is a label, not the name.
Task 1 (Standard, TDD; rules: updater-sources.md, huml-schema.md for the config POCO, read only): Diagnostics/SourceRedaction: For(sources) collects each path source's Location and its expanded form (trailing separators trimmed) and each GitHub source's Repo; Apply(text) replaces them in one regex pass, longest first, case-insensitive, with '[path source 'nas']' or '[path source (unnamed)]'. LogLine.RecentProblems takes it and applies it to Message and Source. App's collector passes SourceRedaction.For(config?.Sources). Tests in DiagnosticsReportTests: raw and expanded UNC, a deeper path under the location, an unnamed source, a GitHub repo, case, no sources, and a source whose name the label holds.
Task 2: docs/installation.md (replace the 'a quoted warning can name one' softening); standard verification; inline review; learning capture. No Revit smoke (my call): the report's text is built headless; leg 039-1 does not exercise a failed source.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-039 finish): Bug Fixes, should-v1, low. Copy Diagnostics is a report users send to someone, so a share path quoted from a source failure matters before v1; narrow (a path source fails while the module comparison does not finish). installation.md already warns that a quoted warning can name a path.

Tests: SourceRedactionTests (8) and RecentProblems_HideEachSourcesLocation_InTheMessageAndTheSource: 8 of the 9 seen failing against a no-op skeleton (the empty-sources case passes trivially), then all passing. Standard verification (rebased on 4eb23ac): 1849 on each year, 0 warnings, format clean. Review: inline (two Standard tasks) against updater-sources.md: UpdateCatalogue and the log are unchanged; SourceRedaction names only UpdateSourceConfig and Regex (headless-safe); one escaped alternation per Copy Diagnostics. No Revit smoke, my call: the report's text is built headless, and leg 039-1 does not exercise a failed source. Scope note: only the quoted log lines are redacted (the AC); module error messages and bootstrap.log lines are local load and apply events. Learning capture: nothing to record. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Copy Diagnostics no longer quotes an update source's share path or repository. Its recent warnings and errors quoted a source's failure text, which for an unreachable path source carries its share path ("Access to the path '\\nas\radkit' is denied"), and an unnamed source is named by its location in the log. A new SourceRedaction, built from config.huml's sources, replaces each path source's location (as configured and expanded, and any path under it) and each GitHub source's repo with a label such as [path source 'nas'] or [path source (unnamed)], in one case-insensitive pass, longest first. The log and the Updates window keep the full text, which the admin on this machine needs to fix the source. installation.md says how a quoted source reads.
<!-- SECTION:FINAL_SUMMARY:END -->
