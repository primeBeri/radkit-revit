---
id: TASK-059
title: Add a setting to suppress New/Updated ribbon highlight badges
status: To Do
assignee: []
created_date: '2026-07-01T07:23:00Z'
updated_date: '2026-12-07T09:14:39Z'
labels:
  - ui
  - ux
  - settings
  - post-v1
milestone: m-5
dependencies:
  - TASK-203
references:
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.SDK/Config/ModuleHighlightMode.cs
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
priority: low
ordinal: 91100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** RAD·kit ribbon buttons can be flagged with a "New" or "Updated" highlight badge (`ModuleManifest.Highlight`/`ModuleHighlightMode`, applied via `AdWindowsBridge`; see also the task to make this settable per-button, TASK-058). Over time, as more modules/commands accumulate badges, some users will want to turn these badges off entirely rather than have them clutter the ribbon. This needs a global, user-controlled suppression setting.

**Depends on the unified settings dialog task (TASK-203)**: this setting has nowhere to live until the unified settings dialog exists — today configuration is either manual `config.huml` editing or the Module Management dialog. This task should be picked up once the settings dialog lands. AC#1 may ship on its own as a config.huml key in any 1.x minor (an additive schema change).

**Outcome:** A user can globally suppress all New/Updated ribbon highlight badges (module-level today, and per-button once TASK-058 lands) via a persisted setting surfaced in the unified settings dialog.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A persisted config setting can disable all New/Updated ribbon highlight badges regardless of any module.huml highlight value
- [ ] #2 The setting is surfaced as a toggle in the unified settings dialog (TASK-203, split from TASK-8)
- [ ] #3 Default behaviour is unchanged (badges shown) — suppression is opt-in, not opt-out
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
created: 2026-12-07T09:12:45Z

---

P0b backlog rewrite (2026-12 audit): update (repointed from TASK-8 to the settings dialog task). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
