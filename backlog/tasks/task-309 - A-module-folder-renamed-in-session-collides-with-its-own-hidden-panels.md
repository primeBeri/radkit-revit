---
id: TASK-309
title: A module folder renamed in session collides with its own hidden panels
status: Done
assignee:
  - '@claude'
created_date: '2026-12-11T05:32:08Z'
updated_date: '2026-12-16T06:21:07Z'
labels:
  - bug
  - ribbon
  - post-v1
milestone: m-19
dependencies: []
priority: low
type: bug
ordinal: 90240
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-192 (review out-of-scope a; predates it). ModuleRibbonRegistry keys state by folder, so a renamed folder gets a fresh ModuleRibbonState; BuildModuleRibbon then reuses the old hidden panel via GetRibbonPanels without setting Visible = true, and re-adding its buttons throws 'The name already exists' (the registry is per panel). Fix: key by GUID plus folder, or show and diff a reused panel instead of building into it.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module folder renamed while Revit runs shows its panel again on Reload all: its button built once, visible and dispatching, nothing reported RestartRequired (in-Revit test)
- [x] #2 ModuleRibbonRegistry keys a module's state by its GUID (RibbonStateKey), its folder only when it has no manifest or GUID (headless tests)
- [x] #3 loader.md and the registry's comments say GUID
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Task 1 (Standard, TDD): RibbonStateKey.Of(record) (Revit-free, headless-tested): the GUID, else 'folder:'+path; ModuleRibbonRegistry.GetOrCreate(record) keyed by it; the five Core callers and the integration tests pass the record. In-Revit test: load, build, rename the folder (shadow copies allow it), ReloadAll; red with the key forced back to the folder, then green. Chosen over 'show and diff a reused panel in BuildModuleRibbon' because the live items are named after the GUID, so the state describing them belongs to it; it also covers a reinstall under another folder name. Duplicates share the GUID but stay in Error and never build or hide panels (the loader's OwnsGuid guards). Task 2: validation R25/R26/R27 + format; in-Revit on 2026. Review: inline against loader.md and ribbon.md. Self-approved (standing delegation).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validation: R25/R26/R27 0 warnings, headless 2060/2060 each (floor 2060); format clean; in-Revit on 2026.5: red (key forced back to the folder) failed only the new test (69/70), green 70/70 (no other test leaned on the folder key). Smoke on 2025, 2026 and 2027: 349-1, 349-2 and 346-1 PASS (Reload all and start-up). Inline self-review against loader.md and ribbon.md. Learning capture: loader.md's key line rewritten (the old statement was wrong for renames); swept: no other copy outside history. No drafts.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module folder renamed while Revit runs, or reinstalled under another folder name, now gets its panel back on Reload all. Before, the panel stayed hidden and every button failed with "The name already exists".

## What changed
- **The fault.**
  - `ModuleRibbonRegistry` keyed a module's ribbon state (its panels, what they were built from, its tracked buttons) by folder.
  - A renamed folder started with no state, so the sync planned its panel as new.
  - `BuildModuleRibbon` then reused the old, hidden panel and built into it. Every button failed, because live items are named after the module's GUID and Revit's name registry lasts the session. The panel was never shown.
- **The fix.**
  - The state is keyed by the module's GUID: `RibbonStateKey.Of(record)`, which is Revit-free and headless-tested.
  - A record with no manifest or no GUID, which never builds a ribbon, is keyed by its folder.
  - `GetOrCreate` takes the record. Its five Core callers and the integration tests pass it.
  - A renamed folder now finds the panels it built, so the sync shows and diffs them, as any reload does.
- **Why GUID and not "show a reused panel".** The task offered both. The live items are named after the GUID, so the state that describes them belongs to it. The GUID key also covers a reinstall under another folder name.
- **Duplicates.** A duplicate folder (TASK-179) shares the GUID, but stays in Error and never builds or hides panels: the loader's `OwnsGuid` guards. The registry's remarks say so.
- **Docs and rule.** `loader.md`, the registry's comments and `ReloadAll`'s comment say GUID.

## Tests
- **Headless** (`RibbonStateKeyTests`):
  - the same module in another folder has the same key;
  - another module has another key;
  - a record with no manifest or no GUID is keyed by its folder, apart from any GUID.
- **In-Revit:** `AModuleFolderRenamedInSession_ShowsItsPanelAgain_OnReloadAll` loads, builds, renames the folder and runs Reload all.
  - Expected: the panel shown, its button built once, visible and dispatching, and nothing RestartRequired.
  - With the key forced back to the folder, it failed with "the panel should be shown again, not left hidden" (69/70). With the fix, 70/70 on 2026.5.
<!-- SECTION:FINAL_SUMMARY:END -->
