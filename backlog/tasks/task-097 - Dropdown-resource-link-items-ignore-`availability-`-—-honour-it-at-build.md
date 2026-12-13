---
id: TASK-097
title: Dropdown resource-link items ignore `availability:` — honour it at build
status: Done
assignee:
  - '@claude'
created_date: '2026-07-03T15:38:00Z'
updated_date: '2026-12-09T08:02:53Z'
labels:
  - ribbon
  - route-to-v1
  - bug
  - should-v1
milestone: m-19
dependencies: []
references:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - .claude/rules/ribbon.md
priority: low
type: bug
ordinal: 22600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
An `availability:` preset on a pulldown/split-button dropdown ResourceLink item is silently ignored. BuildPulldownItem's link case sets no AvailabilityClassName (RibbonBuilder.cs:1305-1312), unlike top-level links (:987) and dropdown push items (:1275). RegisterModuleButtons still reserves an availability slot for the item on every reload. Fix option (a): honour the field at build, so authoring behaves the same everywhere. Settle it before the module.huml schema freezes at 1.0 (V1-27) and the manifest reference is written (V1-40); as a behaviour fix it could also land in 1.0.x.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 BuildPulldownItem's ResourceLink case sets AvailabilityClassName through ResolveAvailability, as the push case does. Slot registration is unchanged (one availability slot per item).
- [x] #2 In every supported Revit year, a dropdown link item with an `availability:` preset is greyed when the condition is false and enabled when it is true, including after a hot-reload.
- [x] #3 The "Known quirk" section in .claude/rules/ribbon.md is removed, and the manifest reference (TASK-085, V1-40) says that `availability:` applies to dropdown link items.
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
1. Red: RibbonFixtureModule's split button gains a resource-link item with availability no-document. Ribbon_CompositeButtons_SurviveReloadWithoutErrors asserts that item's PushButton.AvailabilityClassName is its pooled availability slot and that the registry holds NoDocument, before and after reload (in-Revit tier; today it is empty).
2. Green: BuildPulldownItem's ResourceLink case sets AvailabilityClassName = ResolveAvailability(...), as the push case does. Slot registration is unchanged. An absent key resolves to DocumentOpen, which matches Revit's default for an empty class, so unannotated links behave as before.
3. Remove the ribbon.md Known quirk; check the manifest reference (TASK-085) for the dropdown wording.
4. Verify: standard verification, plus the in-Revit tier on every year the runner can reach.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude).

AC#1: BuildPulldownItem's ResourceLink case sets AvailabilityClassName = ResolveAvailability(...), as the push case does. Slot registration is unchanged: the slot RegisterModuleButtons already reserved on reload is the one now used. An absent key resolves to DocumentOpen, which matches Revit's default for an empty class (greyed with no document), so unannotated dropdown links behave as before.

AC#2 (TDD, in-Revit tier):
- RibbonFixtureModule's split button gained a resource-link item, SplitLink, with availability no-document.
- RibbonIntegrationTests.AssertDropdownLinkAvailability checks, after build and after reload, that the item's AvailabilityClassName is its pooled availability slot and that the registry holds NoDocument.
- Red on 2026: Expected RadKitAvail_0037, but was empty. Green on 2026 (26.5), 2025 (25.5) and 2027 (27.3), 23/23 each.
- Greying per preset is the proxy's job, already pinned by Availability_GatesPerPreset_AcrossDocumentState.

AC#3: the ribbon.md Known quirk is removed (history logged). The manifest reference doesn't exist yet, so TASK-085 gained an AC to state it.

Note: the 2025 and 2027 runs hit Revit's unsigned-publisher prompt for the rvt-mcp bridge's own plugin (RvtMcp.Plugin.dll, unsigned), not RAD·kit (Bootstrap and Core are validly signed). Answered with the Load Once poll loop.

Verification: standard R25/R26/R27 759/759, 0 warnings, format clean.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:46Z

---

P0b backlog rewrite (2026-12 audit): update (ACs added; typed bug; H-01, H-03, H-08), no milestone -> m-19. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Dropdown (pulldown/split) resource-link items now honour `availability:`, as push items and top-level links always did. Unannotated links keep their behaviour: the absent default, document-open, matches Revit's own default. Pinned by an in-Revit test, red then green, on 2025, 2026 and 2027. The ribbon.md quirk is removed, and TASK-085's manifest reference will state it.
<!-- SECTION:FINAL_SUMMARY:END -->
