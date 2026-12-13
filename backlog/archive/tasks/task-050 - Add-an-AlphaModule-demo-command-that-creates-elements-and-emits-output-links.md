---
id: TASK-050
title: Add an AlphaModule demo command that creates elements and emits output links
status: Done
assignee: []
created_date: '2026-06-26 19:31'
updated_date: '2026-06-26 22:13'
labels:
  - demo
  - module
  - alpha
dependencies: []
modified_files:
  - src/modules/AlphaModule/AlphaModule.cs
  - src/modules/AlphaModule/module.huml
priority: low
ordinal: 52000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** The output-link click-through (select + zoom on click) added in M2.5 could not be demonstrated against live elements during the TASK-30 smoke — the only existing element-targeting demo commands delete the elements they reference. A demo command that *creates* a few persistent elements and writes their ids as `Output.WriteElementLink` links lets the click-through be exercised end-to-end.

**Outcome:** A new `CreateDemoElementsCommand` in AlphaModule that creates a few model lines inside a named transaction and writes a clickable element link per created element; a ribbon button wires it up.

**Handoff context:** Model on `ThrowTestCommand` (`src/modules/AlphaModule/AlphaModule.cs`). Use `Context.RunTransaction` to create the elements (view-independent model lines on a sketch plane through the origin, so it works regardless of the active view type), capture the ids, then write `Output.WriteElementLink(id, label)` after commit. Register in `module.huml` as `AlphaModule.CreateDemoElementsCommand`.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A new AlphaModule command creates a few persistent elements inside a named transaction (undoable)
- [x] #2 The command writes one clickable Output element link per created element
- [x] #3 A ribbon button in module.huml invokes the command
- [x] #4 Clicking a link selects and zooms the live element in Revit (manual smoke)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-26 19:33
---
Implemented `CreateDemoElementsCommand` in AlphaModule (builds clean). It guards on `Context.HasActiveDocument`, then `Context.RunTransaction("Create demo model lines", …)` creates 3 model lines forming a triangle on a sketch plane through the origin (XY plane, normal BasisZ) — view-independent so it works in any active view. Created ids are captured and, after commit, written as one `Output.WriteElementLink(id, label)` per line. Added a "Create Demo" push button to `module.huml` (`AlphaModule.CreateDemoElementsCommand`, icon `sync`, availability `document-open`, existing schema fields only → no huml.md change). DoD #1 skipped (decision is obvious from the code comment); #2 nothing deferred; #3 no HUML schema change.

AC #1/#2/#3 done in code. **AC #4 (click selects + zooms the live element) needs the manual Revit smoke**: rebuild AlphaModule (auto-deploys), reload the module in Revit, click "Create Demo" on the RAD·kit Test tab, then click a link in the Output window.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added `CreateDemoElementsCommand` to AlphaModule: guards on `Context.HasActiveDocument`, then `Context.RunTransaction` creates 3 model lines (a triangle on a sketch plane through the origin — view-independent), captures their ids, and after commit writes one `Output.WriteElementLink(id, label)` per line. Wired a "Create Demo" push button into `module.huml` (existing schema fields only). Confirmed in Revit: the command creates the lines and the Output links now select+zoom the live elements (the click-through itself needed the two fixes tracked in TASK-051). Files: `src/modules/AlphaModule/AlphaModule.cs`, `module.huml`. DoD: rules note skipped (obvious from code); no deferred scope; no HUML schema change.
<!-- SECTION:FINAL_SUMMARY:END -->
