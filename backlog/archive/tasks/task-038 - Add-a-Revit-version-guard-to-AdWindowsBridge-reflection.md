---
id: TASK-038
title: Add a Revit-version guard to AdWindowsBridge reflection
status: Done
assignee: []
created_date: '2026-06-21 21:08'
updated_date: '2026-07-04 20:34'
labels: []
milestone: m-17
dependencies: []
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: low
ordinal: 40000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `AdWindowsBridge` reflects into unsupported `Autodesk.Windows` internals to remove buttons/panels. A future Revit could change those field names, and today that would fail opaquely deep in a reload. (Distributed here — touches ribbon internals.)

**Outcome:** Detect when the reflected fields are absent and degrade gracefully (log + disable removal) instead of throwing.

**Estimate:** ~1 ideal-dev-day.

Ref: `.Analysis/Review_20260621.md` §1.2, §8.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Missing reflected AdWindows fields are detected and logged clearly, including the Revit version
- [x] #2 Button/panel removal degrades gracefully (no throw) when the internals are incompatible
- [x] #3 Normal operation on Revit 2026 is unchanged
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Route-to-V1 register: MV-08. Cross-version robustness of the AdWindows reflection becomes load-bearing once RV1-D ships Revit 2025 support — the 2026-specific field names must degrade gracefully with a version-attributed log, not fail opaquely mid-reload.

Delivered on feat/rv1-d-multi-version. RevitVersionLabel (2000 + RevitAPIUI assembly major, plus the full assembly version) is baked into: the m_RibbonPanel-missing warning, the GetValue-failure warning, the new whole-walk catch in RemoveButtonFromPanel (degrade contract: button stays visible until restart, Warning logged, returns false), and the panel-cache exhaustion warning. Happy path byte-identical — guards only add catch/attribution. Rule in .claude/rules/ribbon.md. AC#3 (normal op on 2026 unchanged) verified in the batched end-of-milestone smoke: hot-reload + disable/enable exercise RemoveButtonFromPanel/RemovePanel/highlight paths.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
AdWindowsBridge reflection now degrades gracefully with version-attributed logging: RevitVersionLabel (2000 + RevitAPIUI assembly major + full version) in the m_RibbonPanel-missing/read-failure warnings, a whole-walk catch in RemoveButtonFromPanel (degrade = button visible until restart, returns false), and the panel-cache exhaustion warning. AC#3 proven by the in-Revit run on Revit 2026: both ribbon reload tests (proxy-slot stability, composite survival) pass — the removal/highlight paths behave identically on the supported host. Rule in .claude/rules/ribbon.md.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
