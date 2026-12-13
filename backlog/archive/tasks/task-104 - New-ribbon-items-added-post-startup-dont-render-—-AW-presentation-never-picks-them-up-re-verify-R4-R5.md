---
id: TASK-104
title: >-
  New ribbon items added post-startup don't render — AW presentation never picks
  them up (re-verify R4/R5)
status: Done
assignee: []
created_date: '2026-07-04 11:56'
updated_date: '2026-07-04 12:44'
labels:
  - route-to-v1
  - bug
  - ribbon
  - adwindows
milestone: m-15
dependencies: []
references:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
priority: high
ordinal: 102000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-B re-verify round 2 finding (doc-002 R4/R5). A genuinely NEW top-level button added on hot-reload logs "SyncModuleButtons: added new button 'PushHello5'" — panel.AddItem SUCCEEDED at the Revit API level — but the button never renders; restart required. Same for a renamed pulldown (old face hides correctly, new face added-but-invisible). Everything else (hide/restore, new PANELS via BuildModuleRibbon) renders fine — the gap is specifically "new item in an EXISTING panel post-startup": Revit's API model accepts it but the AdWindows presentation is not refreshed.

Fix attempt 1 (delivered): SyncModuleButtons Step 7c toggles owning-panel Visible false→true after any in-session add to force an AW re-layout, and logs an AdWindowsBridge.PanelContainsItem probe ("AW panel contains new item ... : True/False") so the next smoke round is a definitive experiment:
- Button appears → fixed, close.
- Probe True but still invisible → AW layout refresh insufficient; escalate to AW-level UpdateLayout / panel Source refresh.
- Probe False → Revit never propagates post-startup AddItem into AW; escalate to AW-level item injection (mirror of RemoveButtonFromPanel), or document add-needs-restart as a platform limitation and surface a clear "restart to apply" prompt instead of a silent nothing.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Fix attempt 1 verified in re-verify round 3 (V1): the Step 7c panel Visible false→true toggle forces the AW re-layout and the new button RENDERS (probe logged True and the item was visible). Residual, ACCEPTED platform limitation: Revit has no insert-position API — in-session additions always append at the panel end, and AddSlideOut is a one-way switch, so on a panel that declares a slideout the new button lands IN the slideout (exactly the user's V1 observation and their hypothesis, confirmed); declared position applies after restart. Step 7 now logs an explicit note when this happens so the button doesn't read as missing. V2 also passed (dropdown item rename reconciles live; TASK-101 did not reproduce). Documented in ribbon.md ("In-session adds need a forced AW re-layout…") and huml.md's hot-reload note.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Post-startup adds now render: forced AW re-layout via panel-visibility toggle after in-session adds (Step 7c) + PanelContainsItem diagnostic probe. Verified in smoke round 3. Accepted platform limitation documented: adds append at the panel end (in the slideout when one is declared) until restart; explicit log note emitted.
<!-- SECTION:FINAL_SUMMARY:END -->
