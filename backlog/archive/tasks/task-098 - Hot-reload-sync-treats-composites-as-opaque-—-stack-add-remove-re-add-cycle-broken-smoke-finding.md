---
id: TASK-098
title: >-
  Hot-reload sync treats composites as opaque — stack add/remove/re-add cycle
  broken (smoke finding)
status: Done
assignee: []
created_date: '2026-07-04 10:14'
updated_date: '2026-07-04 10:22'
labels:
  - route-to-v1
  - bug
  - ribbon
milestone: m-15
dependencies: []
references:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - >-
    backlog/docs/testing/rv1-b-manual-log/doc-002 -
    RV1-B-Manual-Tests-Actions-Log.md
priority: high
ordinal: 96000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-B smoke session finding (doc-002). Symptoms: a new valid 3-stack in module.huml does not appear on dev-reload via the "Reload Modules" button; re-adding a previously-removed stack silently never appears ("The name already exists: RadKitProxy_00xx" caught+logged in SyncModuleButtons Step 7); a removed stack's children linger and dispatch fails ("no registry entry for key ...RadKitProxy_0014"); behaviour differs between the two reload paths.

Root causes (all PRE-EXISTING, confirmed not an RV1-B regression — GetProxyNameForButton returned null for composites before and after the refactor):
1. The diff (SyncModuleButtons Steps 3/7) resolves a top-level key to AT MOST ONE live panel item name and null for composites — so stacks/pulldowns are never hidden on removal and never restored on re-add; re-add falls through to BuildStack/AddItem, which collides with Revit's append-only session name registry.
2. ReloadAll → RebuildModule never adds NEW buttons at all (re-registers + re-shows only) — only ReloadModule → SyncModuleButtons diffs. Hence "sometimes it appears".
3. A removed composite's lingering children stay clickable but their proxies are (correctly) no longer registered → "Proxy dispatch failed".

Fix (this milestone, RV1-B branch): map each top-level button to the SET of live panel item names it owns (direct leaf name; stack → child slot/face names; pulldown/split → parent face name via ProxyNaming) and drive Step 3 (hide all) and Step 7 (restore-all / build-if-none / warn-if-partial with restart note) off that set. Composite faces move from "opaque, linger forever" to hide/restore like leaves. RebuildModule's no-new-buttons limitation is documented, not changed (it has no old-ribbon to diff against).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented on feat/rv1-b-ribbon-consolidation. `GetLivePanelItemNames` maps each top-level diff key to the SET of live panel item names it owns (direct leaf slot/exhausted name; stacked children all-or-nothing via the walker's `StackIsBuildable` gate, made internal; pulldown/split composite face names via new `ProxyNaming.PulldownFaceName`/`SplitFaceName`, format-pinned in ProxyNamingTests). SyncModuleButtons Step 3 hides every name in the set + drops tracking; Step 7 restores all-present (with `RestoreItemIconAndTracking` — re-icons + re-tracks, recursing into restored pulldown faces whose dropdown children lost tracking on removal), builds fresh when none present, warns "restart Revit" on a partial match instead of colliding with the append-only registry. `GetProxyNameForButton` deleted (subsumed). Known limitation documented in ribbon.md: ReloadAll→RebuildModule still cannot ADD new buttons (no old-ribbon snapshot). Headless: 268 green; awaiting user in-Revit re-verify (doc-002 re-verify checklist).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Hot-reload diff now handles composites: set-based hide/restore per top-level key (stacks + pulldown/split faces), partial-match warns restart instead of silently failing on Revit's append-only name registry, restored composites re-icon and re-enrol for live theming. Root causes were pre-existing (not an RV1-B regression); the walker consolidation made the fix tractable. Rules: ribbon.md §"Composites are diffable". Pending: user in-Revit re-verify.
<!-- SECTION:FINAL_SUMMARY:END -->
