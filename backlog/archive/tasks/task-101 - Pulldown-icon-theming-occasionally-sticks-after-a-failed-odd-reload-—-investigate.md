---
id: TASK-101
title: >-
  Pulldown icon theming occasionally sticks after a failed/odd reload —
  investigate
status: To Do
assignee: []
created_date: '2026-07-04T10:15:00Z'
updated_date: '2026-12-07T09:13:35Z'
labels:
  - bug
  - ribbon
  - theming
  - needs-repro
dependencies: []
references:
  - src/RadKit.Revit.Core/Icons/ThemeManager.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
priority: medium
ordinal: 99000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-B smoke session observation (doc-002), inconsistent repro: after some reloads — possibly ones involving a module error (e.g. the invalid 4-child stack experiment) — a PULLDOWN button's icon stops switching dark/light variants and stays stuck on one theme. Successful clean reloads are fine; all other button types unaffected.

Working hypothesis: a reload that fails partway (module lands in Error, or SyncModuleButtons aborts) runs ThemeManager.ClearModule (untracks everything) but never reaches the re-tracking steps (RebuildModule tracked-buttons loop / SyncModuleButtons Steps 7–8), leaving the pulldown FACE and/or its dropdown children untracked — the face is also never re-tracked because composite faces are not individually addressable in the icon map (only dropdown ITEMS are tracked, TASK-057). Once untracked, theme toggles skip it permanently until restart.

Next steps: reproduce with a deliberate bad-manifest reload; audit which tracking entries survive an Error-state reload; consider re-tracking from ribbonState.TrackedButtons on EnableModule/next successful reload (partially covered by TASK-037 fix) and whether the TASK-098 composite hide/restore work changes the picture.

Recommendation: DEFER but re-observe during the TASK-098 re-verify session — if it reproduces there, promote to the next milestone; if the TASK-098 restructure makes it vanish, close with a note.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude (RV1-B delivery)
created: 2026-07-04 12:44

---

Re-verify round 3 V2 (2026-07-04): dropdown item rename + reload — icons kept theme-toggling correctly; the stuck-theming symptom did NOT reproduce. The TASK-102 RestoreItemIconAndTracking path (re-enrols restored composites and their dropdown children) plausibly fixed the composite-face class of this. Keep deferred; close if it doesn't resurface during normal dev use over the next milestone.

---

created: 2026-12-07T09:13:35Z

---

P0b backlog rewrite (2026-12 audit): archived, not deleted. Not reproduced in re-verify round 3, and its own exit condition has passed. The hypothesised path cannot occur: ThemeManager.ClearModule runs only after the module is Active again. Replaced by TASK-105 AC#6 (the failed-reload re-check: pulldown icons still switch with the theme after an Error-to-Active reload) and, for the separate PushButton-only theme-tracking mechanism (03 CQ-42), the task created from docs/audit/2026-12/06-roadmap.md N-54. Sources: 02-backlog-triage.md (Remove) and 06-roadmap.md §5.

---
<!-- COMMENTS:END -->
