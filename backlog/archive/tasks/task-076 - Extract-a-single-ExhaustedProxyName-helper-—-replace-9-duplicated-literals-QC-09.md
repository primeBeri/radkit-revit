---
id: TASK-076
title: >-
  Extract a single ExhaustedProxyName helper — replace 9 duplicated literals
  (QC-09)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-03 15:30'
labels:
  - route-to-v1
  - refactor
milestone: m-15
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
modified_files:
  - src/RadKit.Revit.Core/Ribbon/ProxyNaming.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.SDK.Tests/ProxyNamingTests.cs
priority: medium
ordinal: 74000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The exhausted-placeholder composite name $"{moduleGuid:N}_Exhausted_{panel}_{name}" is written literally 9 times in RibbonBuilder.cs — the producer BuildExhaustedPlaceholder plus 8 consumer reconstructions in the icon/highlight maps. A format change silently breaks icon/highlight matching for exhausted buttons on hot-reload (no compile error, no test). Extract one static helper used by producer and all consumers.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One static helper produces the exhausted composite name; zero remaining inline string-template occurrences
- [x] #2 Behaviour byte-identical (same names produced); headless suite green
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Add Revit-free `internal static class ProxyNaming` (`Ribbon/ProxyNaming.cs`) with `ExhaustedProxyName(Guid moduleGuid, string panelName, string buttonName)` returning the existing `$"{moduleGuid:N}_Exhausted_{panelName}_{buttonName}"` format.
2. Replace the two remaining inline literals (RibbonBuilder.cs:438 `ResolveLeafProxyName`, :730 `BuildExhaustedPlaceholder` — the other 7 of the original 9 were already collapsed by TASK-064's `ResolveLeafProxyName`).
3. Headless test pinning the exact format (the failure mode QC-09 calls out is a silent format change breaking icon/highlight matching for exhausted buttons — a pinned test makes it loud). Keep `ProxyNaming` free of Autodesk.Revit/System.Windows types so it stays testable.
4. Build + full headless suite green.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Only 2 of the original 9 literals remained after TASK-064 (ResolveLeafProxyName had already collapsed the map-builder reconstructions): the producer `BuildExhaustedPlaceholder` (RibbonBuilder.cs:730) and `ResolveLeafProxyName` itself (:438). Both now call the new Revit-free `ProxyNaming.ExhaustedProxyName(guid, panel, button)` (`Ribbon/ProxyNaming.cs`). Format additionally pinned by headless `ProxyNamingTests` (exact-string + uniqueness) — the QC-09 failure mode (silent format drift) now fails a test instead. DoD: rules note folded into the TASK-088 ribbon.md write-up (same file family); no HUML changes; no deferred scope.
<!-- SECTION:NOTES:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude (RV1-A delivery)
created: 2026-07-03 08:45
---
Head start from RV1-A (TASK-064): `RibbonBuilder.ResolveLeafProxyName` already collapsed 4 of the 9 exhausted-name literals (both map builders now share it). The remaining literals are the producer (BuildExhaustedPlaceholder) and the other consumer reconstructions — the new helper is the natural home for the shared `ExhaustedProxyName(guid, panel, name)` format function.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Extracted `ProxyNaming.ExhaustedProxyName` (Revit-free, `src/RadKit.Revit.Core/Ribbon/ProxyNaming.cs`); replaced both remaining inline occurrences in RibbonBuilder (producer + ResolveLeafProxyName). Added `ProxyNamingTests` pinning the byte-exact format. Behaviour byte-identical; suite 258 green (+2). Commit on feat/rv1-b-ribbon-consolidation.
<!-- SECTION:FINAL_SUMMARY:END -->
