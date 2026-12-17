---
id: TASK-289
title: A post-download identity conflict is offered again at every check
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-10T16:29:55Z'
updated_date: '2026-12-17T01:17:02Z'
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
- [ ] #1 When Update Modules refuses a download as another module (ModuleIdentityMismatchException), the entry is recorded in the year's Staging folder: its asset, id, version, the installed GUID it was refused for and the GUID it declared
- [ ] #2 Later checks, at start-up and in Update Modules, drop a recorded entry while the installed module of its id still has the GUID it was refused for, before the highest version per id is chosen, so the next-best entry (another source's genuine one) is offered
- [ ] #3 A dropped entry that would have been newer than the installed version gives one note naming the module, version, source and the record file to delete to try it again
- [ ] #4 A record stops applying when the installed module of its id has another GUID, or the file is deleted; an unreadable line is skipped, and an unreadable file drops nothing
- [ ] #5 Recording never fails the run: a busy staging lock or a failed write is logged, and the item is still reported as the identity conflict it is
- [ ] #6 Docs: the update guide says a refused download is not offered again, and how to try it again
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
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
<!-- SECTION:NOTES:END -->
