---
id: TASK-6
title: >-
  Declarative event hooks: module.huml-declared Revit event handlers routed by a
  Core dispatcher (design spike first)
status: To Do
assignee: []
created_date: '2026-06-15T21:47:00Z'
updated_date: '2026-12-07T09:14:38Z'
labels:
  - framework
  - sdk
  - post-v1
milestone: m-21
dependencies: []
references:
  - plans/route-to-v1/01-pyrevit-intent.md
priority: low
ordinal: 90800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Post-v1 (docs/audit/2026-12/00-v1-definition.md, out-of-scope list; decision-011 split RV1-H). The diagnostics half (former AC#5-6) moved to TASK-039 (Should-v1, V1-36). Modules now subscribe to Revit events by hand in OnRevitStartup and must unsubscribe in OnUnload (EventTracker helps, but it is still manual). The goal is HUML-declared handlers: a module lists the events it handles in module.huml, and a Core dispatcher routes them to the module's handler, with no subscription boilerplate. pyRevit precedent: hooks/ scripts named after events (doc-opened, doc-synced, view-activated, command-before-exec and others). The prerequisite TASK-088 (unified manifest walk) is Done. Hooks add SDK and manifest surface, so they ship in a 1.x minor (versioning.md:18-25), and the 1.0 API baseline and manifest schema must not block them.

Design questions: handler exposure (named method, attribute or SDK interface); the first event set (doc-opened, doc-closed, view-activated, doc-synced); per-hook error isolation; hot-reload safety.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A design decision on handler exposure, the first event set, error isolation and unload safety is recorded in docs/decisions.
- [ ] #2 Modules declare event handler registrations in module.huml with no manual subscribe or unsubscribe in C#.
- [ ] #3 The Core dispatcher routes at least doc-opened, doc-closed and view-activated to registered handlers.
- [ ] #4 An exception in a hook handler is caught and logged without affecting Revit or other modules.
- [ ] #5 Hooks are unregistered when a module unloads, and a headless unload test proves the module ALC still collects.
- [ ] #6 The manifest reference and the module-authoring guide document hooks.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Route-to-V1 register: PY-06, milestone RV1-H (stretch — V1 can ship without it, but it is the last place module code still reads like vanilla C# ceremony: dual-cast OnRevitStartup, manual EventTracker plumbing). Report 01 recommends a design spike first: handler exposure (interface vs attribute vs named convention), first event set (doc-opened/closed, view-activated), per-hook error isolation, hot-reload safety. Do after TASK-088 lands so the hooks dispatcher builds on the unified manifest walk, not another hand-rolled one.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:40Z

---

P0b backlog rewrite (2026-12 audit): rescope to hooks only (AC#5-6 moved to TASK-039), m-3 -> m-21. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-011.

---
<!-- COMMENTS:END -->
