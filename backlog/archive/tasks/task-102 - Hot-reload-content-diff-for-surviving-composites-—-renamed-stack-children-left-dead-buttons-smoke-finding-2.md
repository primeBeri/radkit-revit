---
id: TASK-102
title: >-
  Hot-reload content-diff for surviving composites — renamed stack children left
  dead buttons (smoke finding #2)
status: Done
assignee: []
created_date: '2026-07-04 11:10'
labels:
  - route-to-v1
  - bug
  - ribbon
milestone: m-15
dependencies: []
references:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonLeafWalker.cs
priority: high
ordinal: 100000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-B re-verify finding (doc-002). Renaming a stack child (e.g. TestHello1→TestHello3) and reloading produced no errors but the OLD button stayed visible and clicking it gave "Proxy dispatch failed — no registry entry for RadKitProxy_0014". Root cause: the diff operates on TOP-LEVEL keys; a composite whose key ("TestStack") is unchanged is treated as untouched, so its internals are never reconciled — the old child's proxy was (correctly) not re-registered but its live button was never hidden, and the new name never materialised.

Fix (delivered on the RV1-B branch): SyncModuleButtons Step 7b content-diffs keys present in BOTH manifests by comparing old vs new live-item-name sets. Stale panel items are hidden + untracked; re-appearing names restored + re-tracked; genuinely new stack children warn "restart Revit" (append-only registry, AddStackedItems all-or-nothing). Dropdown contents of surviving pulldown/split faces are reconciled INSIDE the live face via SyncDropdownContents — stale dropdown items hidden, new ones built with PulldownButton.AddPushButton (which works post-startup), appended at the end. New walker surface: EnumerateButtonLeaves(panel, button).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
