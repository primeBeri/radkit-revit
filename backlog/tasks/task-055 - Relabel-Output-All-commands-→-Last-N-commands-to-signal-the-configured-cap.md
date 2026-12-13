---
id: TASK-055
title: Relabel Output "All commands" → "Last N commands" to signal the configured cap
status: To Do
assignee: []
created_date: '2026-06-29T20:09:00Z'
updated_date: '2026-12-07T09:14:41Z'
labels:
  - ui
  - output
  - enhancement
  - post-v1
milestone: m-21
dependencies: []
references:
  - src/RadKit.Revit.Core/UI/OutputCommandList.cs
priority: low
ordinal: 92000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The Output master-list view-mode row labelled **"All commands"** actually shows only the retained ring, which is capped at `CoreConfig.OutputHistorySize` (default 20; clamped [1, 1000] by `OutputHistory`). The label implies an unbounded transcript, which is misleading once older commands are evicted. Observed during the TASK-49 manual smoke (2026-06-29).

**Outcome:** The row label communicates the cap — e.g. **"Last 20 commands"** using the live configured size — so users understand older commands roll off. Keep the value in sync with the configured/clamped history size (and ideally a tooltip noting eviction).

**Handoff context:** The label literal is in `src/RadKit.Revit.Core/UI/OutputCommandList.cs:42` (`MakeViewModeRow("All commands", OutputViewMode.AllCommands)`). The configured size lives on `OutputState.Instance.History` (set via `OutputState.ConfigureHistorySize` from `CoreConfig.OutputHistorySize` in `App.OnStartup`); surface the effective ring size (the clamped value) to the row builder rather than re-reading config. Decide static-at-construction vs live-updating — the size is fixed at startup today, so static is acceptable, but read it from the history's capacity so it can't drift from the real cap. Update the matching code comments/doc that say "All commands" (`OutputCommandList.cs:12`, `OutputPane.cs:200/443/481`) only if you change the `OutputViewKind.AllCommands` identifier (prefer keeping the enum name and changing the **display string** only). WPF-bound — verify in the manual Revit Output smoke.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The Output master-list row formerly "All commands" displays the configured cap, e.g. "Last 20 commands"
- [ ] #2 The number reflects the effective (clamped) OutputHistory ring size, not a hard-coded 20
- [ ] #3 The OutputViewKind.AllCommands enum/identifier is unchanged — only the display string changes
- [ ] #4 Verified in the manual Revit Output smoke (label correct under default and a custom output-history-size)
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
created: 2026-12-07T09:12:44Z

---

P0b backlog rewrite (2026-12 audit): move (no milestone -> m-21; text unchanged; H-01). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
