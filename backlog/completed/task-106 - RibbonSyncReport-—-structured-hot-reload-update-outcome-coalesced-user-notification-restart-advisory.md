---
id: TASK-106
title: >-
  RibbonSyncReport — structured hot-reload/update outcome + coalesced user
  notification (restart advisory)
status: Done
assignee: []
created_date: '2026-07-04 15:13'
updated_date: '2026-07-15 19:57'
labels:
  - route-to-v1
  - ribbon
  - ux
  - updater
milestone: m-4
dependencies: []
references:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - .claude/rules/ribbon.md
  - >-
    backlog/docs/testing/rv1-b-manual-log/doc-002 -
    RV1-B-Manual-Tests-Actions-Log.md
  - plans/route-to-v1/04-update-mechanism.md
priority: medium
ordinal: 104000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
From the RV1-B smoke discussion (doc-002; pyRevit comparison 2026-07-04). `RibbonBuilder.SyncModuleButtons` currently reports its outcomes only as log lines, which module END USERS never see — and after RV1-B, "new commands added on reload/update" has three distinct outcomes that deserve different messaging:

1. **Applied cleanly** — new top-level buttons, new/renamed dropdown items (no notice needed).
2. **Applied, placed approximately** — appended at the panel end / in the slideout (TASK-104 platform constraint: no insert-position API; AddSlideOut is one-way). Message: "X was added at the end of panel Y — its declared position applies after a restart." The button WORKS now; do not overstate as restart-required.
3. **Genuinely restart-bound** — new children inside an existing stack (append-only registry + all-or-nothing AddStackedItems), dropdown reordering, removed dropdown separators, partial-composite mixes, and ANY add via the Reload Modules button (RebuildModule has no diff snapshot).

Design (agreed direction):
- `SyncModuleButtons` returns a structured `RibbonSyncReport` (added / approximately-placed / restart-required, each with button + panel names and reason) instead of only logging. Keep the POCO Revit-free so the classification logic is headless-testable.
- Presentation belongs to the CALLER: the dev-reload prompt shows ONE coalesced, non-modal notice per reload batch (TASK-065 lesson — never per-button dialogs; multi-module batches aggregate). Developers retain the Log pane detail.
- The RV1-F updater (UP-04 notify-only, UP-05 in-session update) consumes the same report for end users: "Update installed — N new tools; the ribbon fully reflects them after Revit restarts", optionally with a restart-now/later affordance. This task should land with/before UP-05 so the updater UX has it from day one.

pyRevit parity note (verified against pyrevitlib/pyrevit/coreutils/ribbon.py): pyRevit uses the same official RibbonPanel.AddItem, updates-in-place (`update_if_exists`), and deactivates orphans — it does NOT circumvent the platform constraint; RadKit post-RV1-B is at mechanism parity. The report/notification is the honest UX layer over the shared limitation.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 SyncModuleButtons returns a Revit-free RibbonSyncReport classifying every diffed button as applied / approximately-placed / restart-required, with button+panel names and reasons; classification logic headless-tested
- [x] #2 Dev-reload shows ONE coalesced non-modal notice per reload batch (multi-module aggregated), only when tier 2 or 3 items exist; wording distinguishes 'works now, position after restart' from 'appears after restart'
- [x] #3 The report is consumable by the updater flow (UP-04/05) without ribbon-layer changes — presentation fully caller-owned
- [x] #4 Log-pane detail unchanged (existing Information/Warning lines preserved)
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Ribbon/RibbonSyncReport.cs (Revit-free): RibbonSyncTier {Applied, ApproximatelyPlaced, RestartRequired}, RibbonSyncItem(tier, panel, button, reason), RibbonSyncReport(moduleId) with Add + HasAdvisories, static ComposeNoticeLines(reports) → null when only Applied (AC#2 'only when tier 2/3 exist'), aggregating multi-module batches, wording distinguishing 'works now, position after restart' from 'appears after restart'. Headless-tested (RibbonSyncReportTests).
2. RibbonBuilder.SyncModuleButtons returns RibbonSyncReport; classification at each existing site (Step 3 removals→Applied; Step 7 restored→Applied, partial composite→RestartRequired, fresh build→ApproximatelyPlaced(end|slideout), build failure→RestartRequired; Step 7b hid/restored→Applied, unbuildable stack children→RestartRequired; SyncDropdownContents hid/restored/added→Applied, add failure→RestartRequired; Step 9 new panels→Applied or RestartRequired without UIApplication). ALL existing log lines preserved (AC#4).
3. ModuleLoader.ReloadModule returns RibbonSyncReport? (null on failed reload); ReloadAll returns List<RibbonSyncReport>.
4. Ribbon/RibbonSyncNotice.cs presenter: Publish(reports) → one Output-window block via CoreOutputChannel Begin/End when advisories exist. Callers own presentation (AC#3): DevReloadHandler batch, App.ReloadModule (management dialog), ReloadModulesCommand.
5. Smoke item in doc-006 (dev-reload advisory visible once, aggregated).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Delivered: Revit-free RibbonSyncReport (3 tiers) + ComposeNoticeLines (headless-pinned, 8 tests: silent-when-clean, tier wording separation, tier-2-first ordering, multi-module prefixes, panel-level wording); SyncModuleButtons returns the report with classification at every existing outcome site (all log lines preserved); ModuleLoader.ReloadModule returns RibbonSyncReport?/ReloadAll returns list; RibbonSyncNotice.Publish presenter (one Output block per batch, nothing when clean); callers wired: DevReloadHandler (aggregates batch, publishNotice:false per module), App.ReloadModule (management dialog default publish), ReloadModulesCommand (ReloadAll batch). Suite 428/428; integration project compiles. Rules: ribbon.md TASK-106 section. AC#2 queued as doc-006 smoke item S2 (in-Revit visual). No new tech debt; no HUML change. Note: TASK-094's updater flow will consume the same report (AC#3 verified by construction — presenter takes any report list).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
RibbonSyncReport delivered and smoke-verified (doc-006 S2, 2026-07-05): a mid-panel button add on dev-reload produced the button (in the slideout — Alpha Panel declares one, the TASK-104 constraint) plus exactly ONE coalesced non-modal "Ribbon update" Output block with the tier-2 wording; the clean removal on revert produced NO advisory. Implementation: Revit-free RibbonSyncReport (3 honesty tiers) + ComposeNoticeLines (headless-pinned), classification at every SyncModuleButtons outcome site (all log lines preserved), ReloadModule/ReloadAll return reports, RibbonSyncNotice presenter, batch suppression via App.ReloadModule(publishNotice:). Consumed by the TASK-094 updater flow. Rules: ribbon.md TASK-106 section.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
