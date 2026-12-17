---
id: TASK-289
title: A post-download identity conflict is offered again at every check
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T16:29:55Z'
updated_date: '2026-12-17T01:44:21Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: low
ordinal: 41700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-173 (Pass 1 O-2). A GitHub entry (no GUID) whose zip is another module fails with ModuleIdentityMismatchException and is named in the result (TASK-173 AC#2), but it is offered again at every start and every Update Modules run, and keeps hiding a genuine lower path entry with the right sidecar (the GitHub-wins direction of V1-31). Possible follow-up: remember (source, id, version) like CoreUpdateHistory's failed Cores and fall back to the next-best entry. Product call.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 When Update Modules refuses a download as another module (ModuleIdentityMismatchException), the entry is recorded in the year's Staging folder: its asset, id, version, the installed GUID it was refused for and the GUID it declared
- [x] #2 Later checks, at start-up and in Update Modules, drop a recorded entry while the installed module of its id still has the GUID it was refused for, before the highest version per id is chosen, so the next-best entry (another source's genuine one) is offered
- [x] #3 A dropped entry that would have been newer than the installed version gives one note naming the module, version, source and the record file to delete to try it again
- [x] #4 A record stops applying when the installed module of its id has another GUID, or the file is deleted; an unreadable line is skipped, and an unreadable file drops nothing
- [x] #5 Recording never fails the run: a busy staging lock or a failed write is logged, and the item is still reported as the identity conflict it is
- [x] #6 Docs: the update guide says a refused download is not offered again, and how to try it again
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
1. Updates/RefusedModuleEntries.cs (Revit-free, CoreUpdateHistory's pattern): file module.refused-entries in the staging root; one tab-separated line per entry (installed GUID, declared GUID, id, version, asset ref); Record dedupes by asset ref and keeps the newest 100, atomic write; Read skips bad lines and returns empty on an unreadable file.
2. CatalogueFilter.Partition gains refused: drops an entry whose AssetRef is recorded and whose id's owner GUID is the recorded installed GUID, before HighestPerId; a note when its version is above the owner's. CataloguePartition/SourceCheck carry the notes; UpdatePlanner adds them to the plan's notes.
3. UpdateCatalogue.CheckAsync, UpdatePlanner.CheckAndPlanAsync, StartupUpdateCheck.RunAsync gain a refused parameter; App.StartUpdateCheck and UpdateModulesFlow read the file beside failedCores.
4. UpdateModulesFlow's catch (ModuleIdentityMismatchException) records the entry under staging.TryLock; busy or failed is logged and the result row is unchanged but says it is not offered again.
5. Docs: installation.md (Update all / sources) and the updater convention if it lists Staging files.
6. TDD headless: RefusedModuleEntriesTests, CatalogueFilterTests, UpdatePlannerTests. Review inline (Standard x3 plus wiring) unless the diff grows; three-year verification.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (Claude, TASK-173 finish): Ideas, post-v1. TASK-173 AC#2 chose naming the source; remembering failed (source, id, version) and falling back is a product call with UI and state to design, and the trigger (a GitHub repo publishing another module under an installed id) is a misconfiguration the named result already explains.

Owner decision (2026-12-17, working through the decision tasks together): build it for 1.0. Remember a failed (source, id, version) as CoreUpdateHistory does for failed Cores, and fall back to the next-best entry. ACs to write at planning.

Pass 1 (Radberi-ProductionReadiness): no Critical or Important; 7 Minor, taken: a record no longer replaces a file it could not read (strict read in Record); recording catches everything and the result line says when the download was recorded; the note names %APPDATA%\RadKit\Revit\{year}\Staging\module.refused-entries and that deleting it re-offers every refused download; UpdateStaging's layout lists the file; tests for an entry needing a newer Core, another id with the same asset, and an unparseable installed version. Minor 5 (plan said atomic write): the write is a plain WriteAllLines under the staging lock, as CoreUpdateHistory's; a crash mid-write loses records that are refused again at their next download, and a temp file would leave a leftover no sweep removes. These follow-up tests were written before the code but not run red first.

Smoke: TASK-289 leg (Claude, 2026-12-17, Release builds of the TASK-289 branch), on 2025, 2026 and 2027, each 7/7 PASS: a path entry with no sidecar whose zip is another module (alpha-module 1.3.0 declaring another GUID) is offered, ticked; Update refuses it with the identity-conflict line saying the download is not offered again; Staging\module.refused-entries holds one line (installed GUID, declared GUID, id, version, asset path); the log has the warning and no 'could not record'; nothing is staged. In a second session (the Modules menu can be driven once per session), Update all offers the genuine 1.2.0 and a note names the refused 1.3.0 and the record's %APPDATA% path. Restored after each: the store, the record, the check stamp, the installed module (1.0.0). Out of scope, not drafted: a GitHub entry refused after download in Add from sources (AvailableModules.Downloaded) is listed again at every check; nothing downloads it unless the user picks it, so its impact is low (Pass 1's out-of-scope note).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A GitHub entry carries no GUID, so when its zip is another module under an installed id, Update Modules refuses it only after the download, and before this change the entry came back at every check, hiding another source's genuine, lower entry.

- Update Modules records the refusal in the year's Staging folder, module.refused-entries (RefusedModuleEntries): asset, id, version, the installed GUID it was refused for and the GUID the zip declared. Recorded under the staging lock (1 s at most on Revit's UI thread); a busy lock or a failed read or write is logged and never fails the run, and a record never replaces a file it could not read. The result line says when the download was recorded.
- Later checks, at start-up and in Update Modules (CatalogueFilter.Partition), drop a recorded entry while the installed module of its id still has the GUID it was refused for, before the highest version per id is chosen, so the next-best entry wins. A dropped entry that would have been newer than installed gives a note naming it and %APPDATA%\RadKit\Revit\{year}\Staging\module.refused-entries, whose deletion re-offers every refused download.
- A record stops applying when the module of that id is replaced by another, or the file is deleted; an unreadable line is skipped and an unreadable file drops nothing; the newest 100 are kept, one per asset. No sweep removes the file; UpdateStaging's layout lists it.
- Docs: installation.md, distribution.md.

Tests: RefusedModuleEntriesTests (16), one UpdatePlannerTests and one UpdateResultsTests case; the first 12 red first (7 failing against stubs), the review follow-ups written before the code but not run red.
Verification: R25, R26 and R27 each 2248/2248 headless, 0 warnings, samples built, format clean, docs no issues; fast loop after the rebase on master.
Review: Radberi-ProductionReadiness Pass 1, no Critical or Important, 7 Minor, six taken and one (the plan's 'atomic write') corrected in the plan's wording.
Revit smoke: the leg above, 7/7 on each of 2025, 2026 and 2027.
Drafts: none. Learning capture: nothing to record (updater.md is over budget, and the class's own doc says no sweep may remove the file).
<!-- SECTION:FINAL_SUMMARY:END -->
