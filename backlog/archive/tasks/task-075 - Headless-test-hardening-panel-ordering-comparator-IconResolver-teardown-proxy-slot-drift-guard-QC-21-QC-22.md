---
id: TASK-075
title: >-
  Headless test hardening: panel-ordering comparator, IconResolver teardown,
  proxy-slot drift guard (QC-21, QC-22)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-03 08:36'
labels:
  - route-to-v1
  - testing
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: low
ordinal: 73000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Three small headless-coverage gaps: (1) the user-visible panel-ordering sort ((Tab, Order, Name)) is inlined in the Revit-bound RibbonBuilder — extract it Revit-free and unit-test ties/tiebreaks; (2) IconResolverTests never reset the process-wide static caches — latent order-dependence; add teardown; (3) add a unit test asserting ProxyTypePool's prefix/count constants match the generated RadKitProxySlots.cs so generator drift fails fast in the headless suite rather than at Revit static-init.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The (Tab, Order, Name) panel-ordering comparator lives in a Revit-free type with unit tests covering equal-weight ties and cross-tab grouping; RibbonBuilder consumes it unchanged in behaviour
- [x] #2 IconResolver tests are order-independent (static caches reset in teardown)
- [x] #3 A headless test fails if RadKitProxySlots.cs slot counts/prefixes drift from ProxyTypePool's constants
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
(1) PanelOrdering.Sort<T> (generic selectors, default comparers, stable LINQ sort — behaviour-identical to the inline OrderBy chain) extracted from RibbonBuilder.BuildAll; PanelOrderingTests: tab-first, order-ascending, name tiebreak, stable full-tie (shared-panel scenario), cross-tab contiguity. (2) IconResolver.ResetCachesForTests clears both ConcurrentDictionaries; IconResolverTests : IDisposable resets after every test. (3) ProxySlotPoolSpec (Revit-free constants: namespace + 3 prefixes + 256/64/256) consumed by ProxyTypePool's cctor; the generated RadKitProxySlots.cs is linked into the test project as TestData/RadKitProxySlots.generated.txt (None + CopyToOutputDirectory — robust against bin-layout changes vs relative-path hacks) and ProxySlotDriftTests regex-asserts exactly 0000..N-1 per prefix + the namespace line. commands.md documents the spec/generated-file pairing rule (relevant to TASK-056 pool resize). Suite 256 green; solution builds.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-21/QC-22 closed plus the ARCH-08 drift guard: panel ordering is a pinned Revit-free rule, IconResolver tests are order-independent, and proxy-slot generator drift now fails in the fast headless suite instead of at Revit startup. 9 new tests; suite at 256 green.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
