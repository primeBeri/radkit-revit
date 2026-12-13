---
id: TASK-156
title: >-
  Revit-free update plan shared by the startup notice and Update Modules; the
  throttle is stamped only after a successful check
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:32Z'
updated_date: '2026-12-08T21:40:02Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-145
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 20800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The startup notice and Update Modules work out the offered updates separately and can disagree (V1-07, V1-08), and the 6-hour throttle is stamped even when no source answered, so a failed check suppresses the next one.

- **Tier (after decisions):** must-v1 (bug) · V1-07, V1-08 · Size M · Phase P1 · Owner legs: AC#5
- **Depends on:** N-24 (the App half lands on N-24 AC#3's `CoreStartup`, D-16)
- **Decisions applied:** decision-004 (AC#5 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-01 (04 T-04, UL-07; 03 CQ-05, CQ-36; 02 G-01; 01 P-E03)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A Revit-free `UpdatePlanner` in `Core/Updates/` takes the catalogue, the installed modules in all states, the running Core and the staged Core, and returns the offered rows and the default selection; `App.StartUpdateCheck` and `UpdateModulesCommand` both use it, and headless tests cover Active, Error and Disabled modules and exclude parse errors
- [x] #2 For the same inputs, the startup notice and the command list the same set (headless)
- [x] #3 The stamp decision moves into Revit-free code, and no stamp is written when no source answered; with all-throwing fakes, `ShouldCheck` stays true (headless)
- [x] #4 When any source fails, the log line and the notice name it instead of saying ‘all … up to date’ (`App.cs:293-296`)
- [x] #5 Smoke-window leg, listed in N-26's checklist (decision-018), on 2025, 2026 and 2027: an update is listed at startup, and a second start within 6 h makes no source call (verified with `developer-mode: true` or an unchanged `last-check.stamp`)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. UpdateCatalogue.CheckAsync: one pass over the sources returns module entries, Core bundles, and the names of the sources that answered and failed (replaces GatherAsync/GatherCoreBundlesAsync). Headless, with fake sources.
2. UpdatePlanner (Core/Updates, Revit-free): InstalledModule snapshots in every state (Active, Disabled, Error; no manifest or an invalid manifest excluded), the running Core and the staged Core version (CoreUpdateStager.ReadStagedVersion), giving offered rows (Core first) with SelectedByDefault. Headless.
3. StartupUpdateCheck (Revit-free): throttle, check, stamp decision, failure wording. Stamp only when at least one source answered and the module scan succeeded; when the scan failed, compare Core only. Headless: all-throwing fakes leave ShouldCheck true.
4. Wire App.StartUpdateCheck and UpdateModulesCommand to the planner; both name failed sources; non-Active rows are staged for the next start (Reconcile applies them) until TASK-159 swaps them in session.
5. Docs: updater.md, decision record note.
6. Validation: standard verification x3; smoke on 2025/2026/2027 (startup notice lists an update; a second start within 6 h makes no source call).
7. End-of-plan review (Radberi-ProductionReadiness), learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented (1dc78bc, e55e99c): UpdateCatalogue.CheckAsync + SourceCheck; UpdatePlanner (+UpdateRow/UpdatePlan, CheckAndPlanAsync) used by App.StartUpdateCheck and UpdateModulesCommand; StartupUpdateCheck (throttle, stamp decision); UpdateCheckText; InstalledModuleVersion.From; CoreUpdateStager.ReadStagedVersion. 20 headless tests in UpdatePlannerTests; a mutation (ShouldStamp => true) fails the two stamp tests.

Minor calls (recorded per delegation):
- Stamp when at least one source answered and the LoadModules step finished (TASK-145 M-4 comment): after a failed scan the Core is still compared, unstamped. Rejected: stamp only when all answered (a dead share would re-query GitHub every start).
- Offered modules need a GUID and an id, not a full Validate(): an update can fix an invalid ribbon entry.
- Until TASK-159, Update Modules stages Disabled/Error rows; Reconcile applies them at the next start.
- The startup notice opens the Output window, so it is written only when rows exist (naming failed sources); a failure alone is a log Warning. Found in the smoke: the first build popped the window on every start with a dead share.

Smoke AC#5 (2026-12-08, final build), 2025/2026/2027: (1) only a missing path source -> "No update source could be checked (...)", no stamp; (2) a path source offering alpha-module 9.9.0 + the missing one -> "1 update(s) available. Could not check ...", stamp written; (3) third start within 6 h -> no source call, stamp unchanged. 2027 needed AlphaModule deployed temporarily (its Modules folder is empty); removed after. 2026 notice read in-process via rvt-mcp (OutputHistoryText.All): alpha-module 1.2.0 -> 9.9.0 row, failed source named.

Verification: R25/R26 654/654, R27 653/654 (PrivateMicrosoftPackage_ModuleAlcStillCollectsAfterUnload, flaky, unrelated: DRAFT-002), 8/8 reruns green; 0 warnings each year; format clean.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T23:26:26Z

---

From TASK-145 Pass 1 (M-4): when the LoadModules startup step fails or was skipped, StartUpdateCheck still runs with an empty or partial installed snapshot, and MarkChecked then suppresses the real check for 6 h. Consider it when reworking throttle stamping: skip the module comparison (keep the Core check) when the scan did not succeed.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The startup notice and Update Modules now take the offered updates from one Revit-free planner, so they list the same set. The 6-hour throttle is stamped only after a check that counts.

Changes:
- `UpdateCatalogue.CheckAsync` asks each source once and returns module entries, Core bundles, and the names of the sources that answered or failed (`SourceCheck`). It replaces `GatherAsync` and `GatherCoreBundlesAsync`.
- `UpdatePlanner` (`Core/Updates`) gives the offered rows, Core first, and a default selection:
  - modules: Active, Disabled and Error, each needing a GUID and an id;
  - Core: offered only above both the running and the staged Core (`CoreUpdateStager.ReadStagedVersion`).
  - `App.StartUpdateCheck` (through `StartupUpdateCheck`) and `UpdateModulesCommand` both call `CheckAndPlanAsync`.
- `StartupUpdateCheck.ShouldStamp` stamps only when at least one source answered and the LoadModules step finished. After a failed scan only the Core is compared, and nothing is stamped (TASK-145 M-4).
- `UpdateCheckText` never says "up to date" past a failed source; the log, the notice and the command name it. The notice opens the Output window, so it is written only when rows exist. A failure with nothing to offer is a log Warning; otherwise a dead share would open the window at every start.
- Until TASK-159, Update Modules stages Disabled and Error rows; Reconcile applies them at the next start. Rows say "applies at the next Revit start". A no-rows result returns Succeeded, so Revit adds no failure dialog.
- Docs: `updater.md` (condensed, history entry) and the update-sources decision record.

Verification:
- Standard verification on R25, R26 and R27: 657/657 each, 0 warnings, format clean.
- 21 new headless tests. A mutation forcing the old always-stamp behaviour fails 2 of them.
- Smoke (AC#5) on 2025, 2026 and 2027, three starts each:
  - a missing source only: the failure is named, no stamp;
  - an update plus the missing source: the update is listed, the failure named, the stamp written;
  - a third start within 6 h: no source call, stamp unchanged.
  - The 2026 notice was read in-process.
- Review Revit checks on 2026:
  - Update Modules over Active, Error and Disabled modules, followed by a restart: Reconcile applied all three. The Error module is now Active; the Disabled one stays Disabled.
  - All sources unreachable: one dialog, Result Succeeded.

Review: Pass 1 found no Critical or Important issues; its minors are fixed or sent to TASK-159. Pass 2's three simplifications are applied.

Follow-ups:
- TASK-225 (flaky collect test; Bug Fixes, should-v1).
- TASK-226, archived as a duplicate of TASK-179.
- Notes on TASK-159 (parse-error manifest; committing a Disabled update), TASK-223 (an unload timeout seen while the command ran inside rvt-mcp) and TASK-179.
<!-- SECTION:FINAL_SUMMARY:END -->
