---
id: TASK-350.01
title: 'pyRevit port: all Wipe commands'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:07:59Z'
updated_date: '2026-12-18T11:32:28Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: medium
type: feature
ordinal: 41710
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Part of the bundled pyRevit subset. Project › Wipe holds scripts that delete classes of unused or unwanted elements, behind selectors. Four are already ported (Unused View Templates, Unused Filters, Unused Views, All Constraints); this task ports the rest of the group.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every command in pyRevit's Project › Wipe group exists in the module, with pyRevit's behaviour, confirmations and undo as one transaction
- [x] #2 Each command's pure part (what it would delete) has a headless test; an in-Revit test or smoke covers the deletion on every year
- [x] #3 The gap analysis lists each command and any gap it exposed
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
Port each remaining pyRevit Project › Wipe command into radkit-module-pyrevit-tools (local repository, committed, never pushed: owner decision 2026-12-17), each as a command class over a Revit-free plan with headless tests, red first; record every command and deviation in that repository's docs/gap-analysis.md; build and test on 2025 and 2026 (the module has no 2027 configuration until TASK-129); a read-only Revit leg on 2025 and 2026 for the load and ribbon; in-Revit coverage of the deletions and 2027 follow TASK-129's move onto the module template (TASK-184's harness).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-17 overnight (Claude): every row of pyRevit's Project › Wipe group is ported, on branch feat/task-350.01-wipe-ports of the local radkit-module-pyrevit-tools repository (11 commits, not pushed). New: Empty Tags, Empty Elevation Tags, Arrowheads Types, SubCategories, Site Designer Line Styles, Data Schema, AVF, All Project Parameters, Selected Families, Unpurgable Viewport Types, Collab Cache, External Services, Model Components (pyRevit's 51 actions plus one per workset), Deep Purge. Each decision is a Revit-free plan with headless tests (97, red first, on 2025 and 2026); ManifestCommandsTests checks every module.huml command names a command class (metadata read, no Revit load). docs/gap-analysis.md (AC#3) lists every command and deviation. Undo: Model Components and Data Schema runs are one undo step (transaction group). ProductionReadiness Pass 1: 0 Critical, 3 Important (Project Parameters deleted more than pyRevit; Collab Cache could damage an open model's cache; Deep Purge rebuilt a usage set per pattern), 6 Minor; all fixed except one optional (Empty Tags message on a view that holds no elements, as pyRevit); re-review PASS. Revit: read-only legs on 2025 and 2026 (scratchpad run350.ps1, UIA): the module loads, the Wipe pulldown is on the ribbon, no warnings but the known missing icons. Open: AC#2's in-Revit coverage of the deletions on every year, and 2027, wait for TASK-129 (template move, TASK-184 harness); a Collab Cache check with a cloud model and cloud link open needs an ACC model (open models are left out by GUID); icons are not generated yet.

In-Revit tier (Claude, 2026-12-18, local commit f303735 on feat/task-350.01-wipe-revit-tests): 16 Wipe commands have an in-Revit test (RevitTests/WipeCommandTests.cs). Each seeds what its command deletes into a copy of the sample model, chooses only those rows through ScriptedUi, and checks they are gone and the rest is kept. Revit 2025.5, 2026.5 and 2027.3: 17/17 (with TASK-387's workaround). Red first: Unused Views threw on a null active view (fixed; it cannot happen under RAD·kit). Every Wipe test fails against mutants that choose nothing, decline every confirm or skip the delete. To make this possible the commands read Context (ActiveUiDocument, SelectedIds, UiApplication) instead of ExternalCommandData, which is the same object under RAD·kit. Wipe Empty Tags (active view only): smoke on 2025.5, 2026.5 and 2027.3, a label-less Multi-Category Tag seeded on a wall in Level 0 of the scratch smoke copy, deleted ('Deleted 1 empty tag(s) in Level 0.'), 16 walls kept. Wipe Collab Cache: deletes folders on the machine, so its deletion stays tested headless on temporary folders (WipeBatch5PlanTests). Revit.ini unchanged after the project-parameter test (no SharedParametersFile line on any year). Headless 149/149, 0 warnings on R25/R26/R27, format clean.

Review and close-out (Claude, 2026-12-18), local commits 1bfb761 and f99bc34 on feat/task-350.01-wipe-revit-tests. ProductionReadiness Pass 1: 0 Critical, 0 Important, 6 Minor. Fixed: the shared-parameter restore and the temporary file's delete now sit in separate finally blocks, and the test asserts the setting is restored; a failed close no longer hides the test's failure; survivor checks for SubCategories, DataSchema and DeepPurge; ListsShown is asserted. Deferred: a failures handler in the fixture (optional). Pass 2: applied Context.ActiveDocument everywhere a command needs only the document, an API-fact comment, a simpler WithSample, and read-once assertions; skipped a Seed(Action) overload. Then pyRevit's Shift-click for Empty Tags (AC#1's last gap): the plan views selected in the Project Browser, or chosen from a list (select_views with use_selection); a pure ViewSource decision (6 headless cases) and 2 in-Revit tests, both failing against a mutant that cleans every plan view. min-core-version raised to 0.9.1: Pick and Empty Tags read ModifierKeys (recorded on TASK-350.02). Verified: 0 warnings on R25/R26/R27, headless 155/155 on each, format clean, in-Revit 19/19 on 2025.5, 2026.5 and 2027.3; the plain click re-smoked on all three years after the change (seeded empty tag deleted, 16 walls kept, module loads under min-core 0.9.1). A real Shift-click is MANUAL-CHECKS item 3, step 8. Out of scope: DRAFT-003 (integration-testing rule: only an activated document cannot be closed; plus the session-setting restore learning), DRAFT-004 (SDK.Testing: run a command on an activated document), DRAFT-005 (proxy says 'No active document' when module services fail). Deferred scope: icons (TASK-350), the unload leg (TASK-350.02), the cloud Collab Cache check (TASK-350.06 AC).

2026-12-18, owner (MANUAL-CHECKS item 2, step 8): Pass on Revit 2026. A real Shift-click on Wipe › Empty Tags opened Select Views; with two plan views selected in the Project Browser it skipped the list and named both views.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-18T00:02:16Z

---

Paused (owner asked, 2026-12-18 00:02) at AC#2's in-Revit tier. Branch feat/task-350.01-wipe-revit-tests (local radkit-module-pyrevit-tools, stacked on 13fa0b2), UNCOMMITTED: the Wipe commands read Context instead of ExternalCommandData (behaviour-neutral under RAD·kit); Unused Views guards a null active view; new RevitTests ScriptedUi.cs and WipeCommandTests.cs (16 Wipe tests, seeded on the sample, only the seeded rows chosen). Revit 2026: red first (Unused Views NRE), mutants fail 16/16, green 17/17. 2025 and 2027 were running at the pause. Resume: read scratchpad integ35001-2025.log / -2027.log, commit, then the Empty Tags smoke leg (needs the active view: a label-less tag family from Metric Generic Tag.rft in the scratch smoke model, per year), Collab Cache stays headless (deletes real folders), check Revit.ini has no SharedParametersFile line, then ProductionReadiness Pass 1.

---

created: 2026-12-18T00:02:36Z

---

The run in flight at the pause finished: 17/17 in Revit 2025 and 17/17 in 2027 (R25/R27 built with 0 warnings). The deployed module is back in its folder on every year, and no Revit is left running. Still uncommitted.

---

created: 2026-12-18T00:12:43Z

---

Resumed 00:12: commit, Revit.ini check, Empty Tags smoke, then Pass 1.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Every command in pyRevit's Project › Wipe group is in the local radkit-module-pyrevit-tools repository (branches feat/task-350.01-wipe-ports and feat/task-350.01-wipe-revit-tests, local commits, never pushed), each over a Revit-free plan with headless tests. docs/gap-analysis.md lists each command and its deviations.

Deletion coverage on every year (AC#2):
- 16 commands have in-Revit tests (RevitTests/WipeCommandTests.cs) that seed what the command deletes into a copy of the sample model, choose only those rows through ScriptedUi, and check those rows are gone and the rest kept. Every test fails against a mutant that chooses nothing, declines or skips the delete.
- Wipe Empty Tags: its Shift-click (added here: the plan views selected in the Project Browser, or chosen from a list, as pyRevit's select_views with use_selection) has two in-Revit tests. Its plain click needs the active view, so it is smoke-tested on all three years.
- Wipe Collab Cache deletes folders on the machine, so its deletion stays tested headless on temporary folders.

Verified: 0 warnings on Release R25/R26/R27, headless 155/155 on each, format clean, in-Revit 19/19 on Revit 2025.5, 2026.5 and 2027.3, plain-click smoke on all three. To run the tests, the commands read IRevitCommandContext (ActiveDocument, ActiveUiDocument, SelectedIds, UiApplication), not ExternalCommandData; under RAD·kit both reach the same objects. min-core-version is 0.9.1 because Pick and Empty Tags read ModifierKeys.

ProductionReadiness: Pass 1, 0 Critical, 0 Important, 5 of 6 Minor fixed (a fixture failures handler deferred); Pass 2, 4 of 5 applied.

Owed: a real Shift-click of Empty Tags (MANUAL-CHECKS item 3, step 8). The module joins the smoke-window checklist when it is bundled (TASK-350.06).

Deferred: icons (TASK-350), the reload/unload leg (TASK-350.02), the cloud-model Collab Cache check (TASK-350.06 AC).

Found and placed: TASK-388 (integration-testing rule wording and the session-setting restore learning, Mop-up), TASK-389 (proxy message when module services fail, Bug Fixes), TASK-390 (SDK.Testing on an activated document, Ideas). The min-core-version slip is recorded on TASK-350.02.
<!-- SECTION:FINAL_SUMMARY:END -->
