---
id: TASK-064
title: >-
  Stop icon/highlight map builders reserving proxy slots for never-built buttons
  (QC-03)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:17'
labels:
  - route-to-v1
  - bug
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
priority: high
ordinal: 62000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
BuildProxyNameToHighlightMap assigns a proxy slot for every Push/ResourceLink leaf with no command/url presence gate (RibbonBuilder.cs:492-505); the icon map gates on Icon but not Command/Url. The build path and GetProxyNameForButton both gate. Since AssignCommandSlot/AssignLinkSlot permanently reserve slots from the finite pools (256/64), a soft-failed button (push without command — warned and skipped by the builder) still drains the pool toward the TASK-036 exhaustion threshold. ApplyModuleHighlight also rebuilds the map per panel (O(panels) walks) and before its None fast-path.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Icon map, highlight map and any other traversal assign slots only for buttons the build path materialises (command/url presence gates identical to RegisterButton's)
- [x] #2 A manifest containing a push button without a command consumes zero proxy slots — asserted via a ProxySlotCounter-level test
- [x] #3 ApplyModuleHighlight builds its map at most once per module apply, and the None fast-path is evaluated before any map building
- [x] #4 Hot-reload icon refresh and highlight matching behaviour unchanged for valid buttons and exhausted placeholders
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Extracted Revit-free RibbonLeafWalker (Ribbon/RibbonLeafWalker.cs) — single traversal yielding only leaves the build path materialises (Push+command / ResourceLink+url, Stack recursion, Pulldown/SplitButton items), projecting PanelName/Name/Kind/Icon/Highlight. Both map builders consume it via one ResolveLeafProxyName helper (also collapses 4 of the 9 exhausted-name literals — helps TASK-076). ApplyModuleHighlight: single-panel signature kept (delegates), new IReadOnlyList<RibbonPanel> overload used by both reload loops (map built once per module); None fast-path now evaluated on the walker BEFORE map building, so the no-highlight case performs zero ProxyTypePool.Assign* calls. AC#2 satisfied at the headless-testable level: RibbonLeafWalkerTests.PushWithoutCommand_YieldsNoLeaf pins that a command-less push is never enumerated, and map builders resolve slots exclusively for enumerated leaves (ProxyTypePool itself is behind the RevitAPIUI wall — documented in the test's doc comment). wpf.md TASK-037/058 sections updated. In-Revit ribbon/hot-reload/highlight behaviour queued in the consolidated smoke checklist (doc-001 items 2–4). Suite 225 green; full solution builds clean.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-03 fixed: icon/highlight map builders can no longer permanently reserve proxy slots for soft-skipped (never-built) buttons — both now share the Revit-free RibbonLeafWalker whose command/url gates are identical to the build path's and are pinned by 8 headless tests. Highlight application builds its map once per module and short-circuits (zero slot resolutions) when nothing is highlighted. Commit on feat/rv1-a-hygiene-sweep; in-Revit smoke items queued in doc-001.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
