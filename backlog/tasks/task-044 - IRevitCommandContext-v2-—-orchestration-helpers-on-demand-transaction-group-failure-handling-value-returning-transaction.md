---
id: TASK-044
title: >-
  IRevitCommandContext v2 — orchestration helpers on demand (transaction group,
  failure handling, value-returning transaction)
status: To Do
assignee: []
created_date: '2026-06-22T10:34:00Z'
updated_date: '2026-12-07T09:14:40Z'
labels:
  - sdk
  - commands
  - post-v1
milestone: m-21
dependencies: []
priority: low
type: enhancement
ordinal: 91500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: TASK-023 shipped a deliberately thin IRevitCommandContext (src/RadKit.Revit.SDK/IRevitCommandContext.cs:30-88: HasActiveDocument, UiApplication, ActiveUiDocument, ActiveDocument, SelectedIds, Selection and one RunTransaction(name, Action<Document>)). pyRevit's API wrapper offers transaction helpers and failure handling (P-H01). Add richer orchestration only when a real command needs it:

- a TransactionGroup / sub-transaction runner for grouped undo;
- an IFailuresPreprocessor (failure-handling options) hook on RunTransaction;
- a value-returning transaction (an extension method over RunTransaction needs no interface change);
- a fakeable selection seam only when a headless test must vary the selection.

1.x constraint: from 1.0.0 the SDK public API is frozen (V1-27). This interface is implemented by Core's RevitCommandContext, the SDK's NullRevitCommandContext, SDK.Testing's FakeRevitCommandContext and possibly by authors. An abstract member added in 1.x breaks every external implementer, so add extension methods or default interface members only. Keep the orchestration-only rule: never wrap Document or Element.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each added member names a consumer (a command or test in this repo or a module-family repo), recorded in the task.
- [ ] #2 Additions are extension methods or default interface members; existing IRevitCommandContext implementers compile and run unchanged (minor version bump only).
- [ ] #3 Orchestration-only rule kept: no Document/Element wrapping, no System.Windows.* in SDK signatures.
- [ ] #4 FakeRevitCommandContext and NullRevitCommandContext cover every new member; docs/conventions/command-authoring.md and .claude/rules/commands.md are updated.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:43Z

---

P0b backlog rewrite (2026-12 audit): update (additions on demand, 1.x-safe), m-7 -> m-21. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
