---
id: TASK-107
title: >-
  Spike: AW-level within-panel repositioning of in-session ribbon adds (declared
  position without restart)
status: To Do
assignee: []
created_date: '2026-07-04T15:14:00Z'
updated_date: '2026-12-07T09:14:40Z'
labels:
  - ribbon
  - adwindows
  - spike
  - post-v1
milestone: m-21
dependencies:
  - TASK-038
  - TASK-106
references:
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - .claude/rules/ribbon.md
priority: low
ordinal: 91800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Post-v1 (docs/audit/2026-12/00-v1-definition.md, out-of-scope list: "AdWindows repositioning spike (TASK-107)"). Follow-on from TASK-104/106. In-session adds always append at the panel end, and land in the slideout when one is declared, because Revit's API has no insert-position and AddSlideOut is one-way (.claude/rules/ribbon.md:17-18). A small AdWindows operation could fix placement: after panel.AddItem, find the new AW item in awPanel.Source.Items (AdWindowsBridge.PanelContainsItem already proves it is there) and move it to its declared index, before the slideout's RibbonPanelBreak. That would upgrade TASK-106's ApproximatelyPlaced outcome to correct placement.

Spike questions (time-boxed, in-Revit, on both 2025 and 2026):

1. Can an AW RibbonItem be relocated within Source.Items after startup without breaking command routing, theming or the panel's layout state? Does the slideout boundary tolerate insertions before it?
2. Does the move survive panel Visible toggles, theme changes and further syncs?
3. On failure it must degrade to append plus the TASK-106 advisory, never a crash.

Constraints: keep the unsupported-API surface tiny and inside AdWindowsBridge, version-guarded per TASK-038. This is not a pyRevit-style parallel AW ribbon layer.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Spike verdict (go/no-go) recorded with in-Revit evidence for the three questions.
- [ ] #2 If GO: the new AW surface lives in AdWindowsBridge, is version-guarded per TASK-038, and degrades to append plus the TASK-106 advisory on any failure.
- [ ] #3 If NO-GO: rationale documented in .claude/rules/ribbon.md, and TASK-106's wording stays the permanent UX.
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
created: 2026-12-07T09:12:47Z

---

P0b backlog rewrite (2026-12 audit): update (Post-v1 spike), m-4 -> m-21. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->
