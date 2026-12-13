---
id: TASK-051
title: >-
  Fix Output element-link click-through — marshal selection via ExternalEvent
  (modeless window)
status: Done
assignee: []
created_date: '2026-06-26 19:53'
updated_date: '2026-06-26 22:13'
labels:
  - bug
  - ui
  - output-window
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/UI/RevitElementSelection.cs
  - src/RadKit.Revit.Core/App.cs
  - src/RadKit.Revit.Core/UI/OutputPane.cs
  - .claude/rules/wpf.md
priority: high
ordinal: 53000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Bug:** Clicking an element link in the Output window does nothing — it neither selects nor zooms to the element. Surfaced by the TASK-050 demo command (which creates persistent model lines); previously hidden because the only element-targeting demos deleted their elements.

**Root cause:** The Output window is **modeless** (`Show()`), so a `Hyperlink` click runs **outside Revit's API context**. `RevitElementSelection.SelectAndShow` called `Selection.SetElementIds` / `UIDocument.ShowElements` directly, which throws `Autodesk.Revit.Exceptions.InvalidOperationException` ("Cannot execute this API outside of the API context"). The exception was swallowed by the method's `catch`, so the click silently no-op'd. Pre-existing bug (the click-through path was never exercised against a live element).

**Fix:** Marshal the selection onto Revit's API thread via an `ExternalEvent`, mirroring the dev-reload bridge (`DevReloadHandler`). `RevitElementSelection` now holds an `IExternalEventHandler` + `ExternalEvent`; `SelectAndShow` records the target id and `Raise()`s it; the handler does the select/zoom in `Execute(UIApplication)`. `RevitElementSelection.Initialize()` creates the event in `App.OnStartup` (only phase where `ExternalEvent.Create` is permitted). Also fixes the SelectFromList Locate button (same helper).

This also corrects the TASK-30 AC #3 claim (the click "fired" but never actually selected/zoomed).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Element selection/zoom is marshalled onto the Revit API thread via an ExternalEvent (no direct API call from the modeless window)
- [x] #2 The ExternalEvent is created in App.OnStartup and reused by both the Output element link and the SelectFromList Locate button
- [x] #3 Clicking an Output element link selects and zooms the live element (manual Revit smoke)
- [x] #4 The SelectFromList Locate button still selects and zooms (manual Revit smoke)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-26 19:53
---
Fix implemented; full solution builds clean (0/0), headless suite 95/95. `RevitElementSelection` rewritten to a nested `SelectionHandler : IExternalEventHandler` + `ExternalEvent`; `SelectAndShow` sets the pending id and `Raise()`s; `Execute(UIApplication)` does `SetElementIds`+`ShowElements` on the API thread using the passed-in `UIApplication`. `RevitElementSelection.Initialize()` wired into `App.OnStartup` step 7e. Rules note added to `.claude/rules/wpf.md` (element-links section). AC #1/#2 verified in code; **AC #3/#4 need the manual Revit smoke** (rebuild already deployed Core + AlphaModule — restart Revit / reload, click a Create Demo link, and try a SelectFromList Locate button).
---

created: 2026-06-26 21:20
---
Second root cause found after the ExternalEvent fix: the SelectFromList Locate button worked but Output links still did nothing, which isolates the problem to the link Click never firing. Hyperlinks in a **read-only** `RichTextBox` are inert unless `IsDocumentEnabled = true` — added that flag in `OutputPane.MakeReadOnlyRichTextBox`. So there were two independent defects: (1) modeless API-context (ExternalEvent) and (2) read-only-RTB hyperlink inertness (`IsDocumentEnabled`). Both fixed; rules note updated. Full solution builds clean; Core redeployed. AC #3 still needs the manual smoke with this build.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Fixed Output-window element-link click-through, which silently did nothing. Two independent defects:

1. **Modeless API-context** — the Output window is shown with `Show()`, so a hyperlink click runs outside Revit's API context; `RevitElementSelection.SelectAndShow` called `Selection.SetElementIds`/`UIDocument.ShowElements` directly and threw `InvalidOperationException` ("Cannot execute this API outside of the API context"), swallowed by its `catch`. Fixed by marshalling onto the API thread via an `ExternalEvent` (nested `SelectionHandler : IExternalEventHandler`), created in `App.OnStartup` (step 7e) — mirroring the dev-reload `DevReloadHandler` bridge. Also fixed the SelectFromList Locate button (same helper).
2. **Read-only RichTextBox hyperlink inertness** — `Hyperlink.Click` never fires in a read-only `RichTextBox` unless `IsDocumentEnabled = true` is also set. Added that flag in `OutputPane.MakeReadOnlyRichTextBox`. (The Locate button is a real `Button`, so it was unaffected — the "Locate works but links don't" asymmetry isolated this.)

Both confirmed working in Revit. Files: `RevitElementSelection.cs`, `App.cs`, `OutputPane.cs`; both gotchas documented in `.claude/rules/wpf.md`. Full solution builds clean; headless suite 95/95.
<!-- SECTION:FINAL_SUMMARY:END -->
