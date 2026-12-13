---
id: TASK-065
title: Queue pending targets in dev-mode reload/icon-refresh handlers (QC-02)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:25'
labels:
  - route-to-v1
  - bug
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
  - src/RadKit.Revit.Core/Commands/DevReloadHandler.cs
  - src/RadKit.Revit.Core/Icons/IconRefreshHandler.cs
priority: medium
ordinal: 63000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
DevReloadHandler and IconRefreshHandler each hold a single pending target (one Guid / one icon-dir field); DeveloperModeWatcher debounces per module but funnels all timers into that one slot, and ExternalEvent.Raise() coalesces. A solution rebuild touching several modules fires the timers together — the last SetPending wins and the other modules' reload prompts / icon refreshes are silently dropped. Degrades the headline hot-reload loop exactly when a family mono-repo rebuilds multiple modules at once.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Rebuilding N modules in one batch offers a reload for every changed module (individually or as one combined prompt) — none silently dropped
- [x] #2 Icon refresh applies to every module whose PNGs changed in a batch
- [x] #3 DeveloperModeWatcher.CancelPendingTimer still cancels both pipelines for a disabled module, including queued entries
- [x] #4 Handler pattern (SetPending + lock + ExternalEvent) stays consistent between the two handlers
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Both handlers now hold a locked HashSet (Guid set / OrdinalIgnoreCase dir set) with SetPending/RemovePending; Execute drains the batch. DevReloadHandler shows ONE combined TaskDialog for multi-module batches (bulleted module list, "Reload all"), single-module wording unchanged; INT-01 guard defers without draining (modules remain rebuilt-on-disk, prompting on next raise is correct — previously the pending target was dropped). IconRefreshHandler refreshes each queued dir with per-directory catch. DeveloperModeWatcher.CancelPendingTimer additionally purges queued handler entries (RemovePending on both) on top of the Active re-checks in both Executes. Not headless-testable (Revit-bound ExternalEvent handlers) — batch rebuild + batch icon edit + disable-during-pending queued as smoke items 6–8 in doc-001. wpf.md dev-watcher section updated with the pending-SET rule.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-02 fixed: multi-module rebuilds no longer silently drop reload prompts or icon refreshes. Both dev-mode handlers queue targets in locked sets and drain the batch on the API thread; a multi-module rebuild yields one combined reload prompt. Manual verification queued in doc-001 (dev-mode is Revit-bound).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
