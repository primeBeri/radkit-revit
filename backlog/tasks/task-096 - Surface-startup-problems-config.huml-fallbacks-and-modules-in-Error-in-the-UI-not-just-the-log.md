---
id: TASK-096
title: >-
  Surface startup problems (config.huml fallbacks and modules in Error) in the
  UI, not just the log
status: To Do
assignee: []
created_date: '2026-07-03T08:47:00Z'
updated_date: '2026-12-07T09:14:38Z'
labels:
  - tech-debt
  - ux
  - config
  - post-v1
milestone: m-5
dependencies: []
priority: low
ordinal: 90900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Origin:** RV1-A / TASK-040 deliberately limited scope. `ConfigLoader.Load(path, out problems)` now reports parse failures and per-field fallbacks, and `App.OnStartup` logs them as warnings after `AppLog.Initialize` — but a user who never opens the Output window's Log pane will not know their `config.huml` edit was ignored and defaults are in effect.

**Outcome:** one once-per-session, never-blocking notice that surfaces (a) config.huml parse failures and per-field fallbacks (ConfigLoader.Load problems, which App.OnStartup only logs today, App.cs:125-131) and (b) modules in Error after startup (today the loaded/failed counts go only to the log, App.cs:179-180; absorbed from the old TASK-8 AC#4). Home: a standalone Output-window notice, or the unified settings dialog (TASK-203) once it exists. Post-v1 (docs/audit/2026-12/00-v1-definition.md:150); V1-06 needs only the logging, which is met.

**Recommendation recorded at creation:** defer — cosmetic-visibility only; the log already carries full detail and config problems no longer break load. Fold into the settings dialog work rather than building a bespoke surface now.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Config parse-failure and per-field fallback problems are visible in a UI surface without opening the log
- [ ] #2 The surface appears at most once per session and never blocks startup
- [ ] #3 Modules in Error after startup are named in the same notice, which points to Module Management.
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
created: 2026-12-07T09:12:46Z

---

P0b backlog rewrite (2026-12 audit): update (one startup-problems notice; absorbs the old TASK-8 AC#4). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
