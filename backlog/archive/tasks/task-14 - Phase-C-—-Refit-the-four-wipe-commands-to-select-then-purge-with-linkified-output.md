---
id: TASK-14
title: >-
  Phase C — Refit the four wipe commands to select-then-purge with linkified
  output
status: Done
assignee: []
created_date: '2026-06-20 23:02'
updated_date: '2026-06-21 21:03'
labels: []
milestone: m-8
dependencies:
  - TASK-12
  - TASK-13
priority: medium
ordinal: 16000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
In radkit-module-pyrevit-tools (PyRevit.Modules.Tools.Project/Wipe/): replace the Yes/No purge-all TaskDialog with IRadKitUiService.SelectFromList so the user picks which items to delete (PyRevit pattern: Wipe Unused View Templates uses SelectFromList button_name='Purge View Templates'). Emit one linkified row per deleted element (Output.WriteElementLink(t.Id, $"Purging View Template: {t.Id} — {t.Name}")), then a summary count; auto-show handles visibility. Keep Log.Info structured logging.

Apply to WipeUnusedViewTemplatesCommand, WipeUnusedFiltersCommand, WipeUnusedViewsCommand. WipeAllConstraintsCommand is document-wide with no natural per-item selection — route its confirm through IRadKitUiService.Confirm and emit linkified per-item output where feasible.

Note: confirm the repo is available locally before starting.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Each refit wipe command shows the SelectFromList dialog of candidates with a Delete/Purge button; cancel => Result.Cancelled; empty selection => no-op message
- [ ] #2 Only user-selected elements are deleted in one transaction
- [ ] #3 Each deleted item is printed as a clickable element link; window auto-opens
- [x] #4 Build of radkit-module-pyrevit-tools succeeds against the updated SDK
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Implemented in radkit-module-pyrevit-tools (PyRevit.Modules.Tools.Project/Wipe/). WipeUnusedViewTemplates/Filters/Views: replaced Yes/No TaskDialog with Services.GetService<IRadKitUiService>().SelectFromList (multi-select, custom button e.g. "Purge View Templates"); cancel→Cancelled, empty→no-op; delete only chosen in one transaction; per-item Output.WriteElementLink rows before deletion; summary count + Log.Info retained. WipeAllConstraints (document-wide): routed through IRadKitUiService.Confirm (Delete All/Cancel) + per-item linkified output. Module builds 0 warnings against updated SDK and deploys. AC#1/#2/#3 (dialog behaviour, selective deletion, clickable links + auto-open in Revit) require manual verification in Revit 2026 — pending.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
