---
id: TASK-168
title: 'Module Management: ‘Install from file…’ with identity checks (first install)'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:54Z'
updated_date: '2026-12-10T10:53:15Z'
labels:
  - must-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: feature
ordinal: 30900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-17: today a user installs a module they do not have by copying it into the Modules folder by hand. decision-005 makes ‘Install from file…’ the Must route for a first install; the catalogue list (N-18) is Should.

- **Tier (after decisions):** must-v1 · V1-17 · Size L · Phase P2 · Owner legs: AC#5
- **Depends on:** none (OD-4 is decided by decision-005). It shares the identity rule with N-23, and `CheckInstallable` with TASK-125: whichever of N-13 and TASK-125 lands second adds the fresh-install case (D-17). AC#7 lands first, because N-05 AC#5, N-15 and TASK-105 AC#9 build on it (D-18)
- **Decisions applied:** decision-005 (Must confirmed); decision-004 (AC#5 on 2025, 2026 and 2027)
- **Source:** 06 §3 N-13 (04 T-12, DS-09, UL-17; 02 G-07; 05 P-10; 01 P-C04)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The action accepts a module zip, flat or with one leading folder, from a local, UNC or downloaded location
- [x] #2 Before staging, the manifest is checked with `Validate`, the compatibility gate (including the RevitAPI major) and the entry type, and a failure names the reason; the stage path calls TASK-125's gate through `CheckInstallable`
- [x] #3 A zip is rejected when its GUID is installed under another id, or its id is installed with another GUID, and the message names both (headless)
- [x] #4 A zip whose GUID and id are both installed follows the update path, with no duplicate folder
- [x] #5 A new module is staged through a `StageFromZip` variant with no expected GUID and is Active after the next restart; smoke-window leg (N-26's checklist, decision-018), on 2025, 2026 and 2027: from a folder, a UNC share and a GitHub asset
- [x] #6 Headless tests cover fresh-install staging and every identity rejection
- [x] #7 Before any new row action, a WPF-free `ModuleRowModel` (state, versions, failure reason, available actions) backs the Module Management rows, with headless tests; it lands first in this task
- [x] #8 Identity checks call ModuleIdentity.FindConflict (the rule TASK-179 introduced at scan), so install and scan cannot disagree
- [x] #9 From TASK-160 (its former AC#5): a Module Management row shows 'Update available x.y.z' and an Update action that opens the Updates window with only that module checked (UpdateModulesFlow.Run with onlyModule), built on this task's ModuleRowModel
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
## Minor calls (recorded on the task)

- **AC#9's data:** a row shows "Update available x.y.z" from the latest check in this session (the startup check or
  an Update Modules run), which App keeps. When the startup check was throttled and no Update Modules ran, rows show
  nothing. The Update action always runs a fresh check.
- **AC#4:** a zip whose GUID and id are both installed applies in-session through the same per-module apply as Update
  Modules (`UpdateModule` if Active, `UpdateInactiveModule` otherwise), shared from one helper. A module whose
  module.huml no longer parses can be reinstalled this way (TASK-159's note points to it).
- **Folder guard (found in research, in scope because it protects AC#3):** a new module's folder `Modules\{id}`
  may already hold another module. Install refuses that case. Reconcile quarantines a fresh install whose target
  folder declares another GUID. An unparseable target stays replaceable, so a repair can still go through.
- **The picker:** `Microsoft.Win32.OpenFileDialog`, filtered to *.zip. TASK-087's UI-service pickers are not built
  yet. The flow takes a path, so the legs drive it without the picker.

## Tasks

**Task 1:** ModuleRowModel (AC#7), first
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `src/RadKit.Revit.Core/UI/ModuleRowModel.cs`, WPF-free: Guid, Name, Version, State, StateText,
FailureReason (ErrorMessage, and the parse-failed note), CanReload (Active), CanToggle (not Error), ToggleLabel,
CanOpen, UpdateVersion (string?), CanUpdate. Built by `From(ModuleRecordState, string? offeredVersion)`.
ModuleManagementDialog builds and refreshes its rows from it (texts, enabled flags); there is no other behaviour
change. Headless tests go in `ModuleRowModelTests`. Rules: wpf.md, testing.md (no System.Windows type in the
model).
**Acceptance Criteria:**
- The headless tests were seen failing, then passing, for each state (Active, Disabled, Error, Discovered, parse-failed), with and without an offered update
- The dialog takes every row text and enabled flag from the model

**Task 2:** RevitAPI major in CheckInstallable (AC#2)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `UpdateStaging.CheckInstallable` also calls `ModuleCompatibilityGate.CheckRevitApiReference`, so
stage, in-session apply and reconcile all refuse a wrong-year build before any unload. Tests that stage the real
fixture use `TestAssets.RevitYear` rather than a fixed 2026. Rules: loader-gate.md, updater.md.
**Acceptance Criteria:**
- A staged module built for another year is refused at stage with a message naming both versions (headless, seen failing first)
- The existing staging and lifecycle tests pass on every year

**Task 3:** The install identity rule (AC#3, AC#8)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** `ModuleIdentity.ClassifyInstall(candidate, installed, modulesDirectory)` returns New, Update(record)
or Refused(message). Update: one record has both the GUID and the id. Otherwise `FindConflict` decides, and the
message names both identities (the zip's id and GUID, and the installed module's). New: also refused when
`Modules\{id}` exists. The GUID message of `FindConflict` also names the owner's id (scan text improves too).
**Acceptance Criteria:**
- Headless: a GUID installed under another id, an id installed with another GUID, an existing folder, a match on both (Update), and New
- Install and scan share FindConflict

**Task 4:** Stage without an expected GUID; a guard at reconcile (AC#5 headless, AC#6)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** `UpdateStaging.StageFromZipForInstall(Stream, IReadOnlyList<ModuleRecordState> installed,
string modulesDirectory)` does the following under the lock: extract (zip-slip-guarded), read and validate the
manifest, classify, then promote under the manifest's GUID through CheckInstallable. It returns the manifest
and whether this is an update; a refusal throws with the reason and stages nothing. `ApplyStaged`: for a fresh
install whose target folder's module.huml declares another GUID, quarantine. Rules: updater.md, loader-gate.md
(path containment).
**Acceptance Criteria:**
- Headless: a fresh zip, flat or with a leading folder, is staged under its GUID, and Reconcile installs it
- Every identity refusal stages nothing
- The reconcile guard quarantines and leaves the other module untouched

**Task 5:** The Install-from-file flow and button (AC#1, AC#4)
**Complexity:** Complex
**Skills:** None
**Description:** `Commands/InstallFromFileFlow.cs`: `Install(App, UIApplication, string zipPath)` opens the file,
stages it, then either applies an update through a helper shared with UpdateModulesFlow, or reports "installed when
Revit next starts". It writes one Output block and holds `IsOperationInProgress`. An "Install from file…" button in
the Module Management top bar opens the picker. The button calls the flow outside RunOperation, then rebuilds rows
from a fresh snapshot. Rules: commands.md, updater.md, wpf.md.
**Acceptance Criteria:**
- New, update and refusal each give one Output block with the reason
- No duplicate folder on update
- Refused while another operation is in progress

**Task 6:** Update available on the row (AC#9)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:** App keeps the latest UpdatePlan (from the startup check and from Update Modules) as a GUID →
offered version map, and ModuleRowModel shows it. The row's Update action calls `UpdateModulesFlow.Run(app,
uiapp, onlyModule: guid)` outside RunOperation, then rebuilds rows. Rules: updater-sources.md.
**Acceptance Criteria:**
- Headless: the map is built from a plan's module rows (installable now only)
- The row shows "Update available x.y.z" and an Update action

**Task 7:** Docs
**Complexity:** Standard
**Skills:** None
**Description:** Cover Install from file, its refusals and the reinstall route in installation.md (and any module
management page). TASK-159's note in UpdateChecker.Compare points to Install from file. Add this task's leg to the
RC checklist (TASK-146's list).
**Acceptance Criteria:**
- The docs say how to install, what is refused, and how to reinstall

**Task 8:** Validation
Run the standard verification, then the Revit legs on 2025, 2026 and 2027, which I run myself. Each year: install
from a local folder, from a UNC share (`\\localhost\C$\…`), and from a downloaded asset (a zip carrying the Mark of
the Web); restart; the module is Active. Also an identity refusal, and the update path with no duplicate folder.
The flow is called in-process with a path; the picker and the nested Updates window are human checks in
MANUAL-CHECKS.md.

**Task 9:** End-of-plan review: Pass 1 by Radberi-ProductionReadiness (the plan has Complex tasks), and Pass 2
above about 200 lines.
**Task 10:** Learning capture (may be empty), then finish: draft triage and a PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09 (Claude), from TASK-159 AC#1: UpdateChecker.Compare skips a module whose module.huml stopped parsing, with the note "'{id}': its module.huml could not be read, so no update is offered. Fix or reinstall the module." When Install from file lands, point that note at it (Module Management › Install from file…).

Gains TASK-160's former AC#5, because the row builds on this task's ModuleRowModel (D-18). The window, and its single-module selection, landed in TASK-160.

From TASK-160 Pass 1: the row's Update action calls UpdateModulesFlow.Run(app, uiapp, onlyModule: guid). ModuleManagementDialog.RunOperation sets App.IsOperationInProgress before its action, and Run refuses while that flag is set ('Another module operation is in progress'), so call Run outside RunOperation (the flow holds the flag itself), or the action always refuses.

Minor call (Direction Check, Task 5 note 4): Install from file applies a zip of an installed module whatever its version, the same or older included: it is an explicit user action, and reinstalling the same version is the repair route. The result line names both versions.

AC#5 Revit leg, this branch deployed (Release R25/R26/R27), run by me on 2025, 2026 and 2027 (scratch leg168.ps1 + in-process calls of InstallFromFileFlow.Install via rvt-mcp; Beta set aside as a first install): an id clash, a GUID clash and another year's build are refused naming both sides ('Nothing was installed'); a local zip with a leading folder, the same from \\localhost\C$ (UNC) and a copy carrying the Mark of the Web (ZoneId=3) each stage ('Staged for restart — 1.0.0 is installed when Revit {year} next starts'); after the restart Beta is Active from Modules\beta-module; a 1.0.1 zip of it then takes the update path and, after the restart, Modules\beta-module is 1.0.1 with no second folder; the operation flag is released after every call; no new log errors (2025's GammaModule gate refusal is the known fixture). In-session unload was not measurable: a session where rvt-mcp ran a script pins the module, so the update staged for restart (as designed for an unload that fails). Human-only: the picker, the dialog's rows (AC#9's Update available + Update) -> MANUAL-CHECKS.

Pass 1 (Radberi-ProductionReadiness): no Critical. Fixed: I1 a fresh install whose folder holds no module.huml is quarantined at reconcile (it was the backup the commit deletes); M2 refused while the same id is staged under another GUID; M3 assembly path through ResolveContained in CheckInstallable; M4 RefreshRow redraws detail lines; M5 ReloadModules uses SnapshotModules; M8 note text; M9 busy-lock test; M10 trust-model.md line. No change: M7 (the offers map is replaced whole; a reference store is atomic, and IsAbove hides stale offers). Noted (M6): the zip is opened and extracted on Revit's UI thread with no progress UI; module zips are small, as for Update Modules' downloads (a progress-pumped download is TASK-116). Out of scope -> drafts.

Owner manual check, 2026-12-10 (MANUAL-CHECKS §3 item 4): Pass. Log: 'Install from file: beta-module is installed; applying 1.0.1 as an update', unload, 'Module loaded: beta-module v1.0.1', no errors; one BetaModule folder. Owner suggestion (installing the version already installed reinstalls without asking): TASK-278.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

Module Management can now **install a module from its zip** (Install from file…), with the same identity and compatibility checks as an update. Each row also shows **Update available x.y.z** and an **Update** action.

- **Row model (AC#7):** `ModuleRowModel` is WPF-free and holds the row's title, state, failure reason, repair hint, offered update and available actions. The dialog draws every row text and enabled flag from it; tests run headless.
- **Identity (AC#3, AC#8):** `ModuleIdentity.FindOwner` is shared by the scan's `FindConflict` and the new `ClassifyInstall` (New, Update or Refused), so install and scan cannot disagree. A refusal names both the zip's identity and the installed module's. A new module's folder is refused if a module or any other folder holds it; the exception is a module whose manifest did not read, which is the repair route.
- **Checks before staging (AC#2):** `CheckInstallable` now also checks the RevitAPI major the assembly was built against, through path containment. Staging, in-session apply and reconcile therefore all refuse a wrong-year build before any unload.
- **Staging (AC#1, AC#5):** `StageFromZipForInstall` extracts a flat zip or one with a leading folder, validates and classifies under the staging lock, then promotes under the manifest's GUID. It refuses a second id staged under another GUID.
  - At the next start, reconcile never lets a fresh install take a folder holding another module, or a folder with no module.huml, which the commit would delete as the backup.
- **Flow (AC#1, AC#4):** `InstallFromFileFlow` holds `IsOperationInProgress` and writes one Output block. A new module is staged for the next start. An installed one takes the update path (`ApplyStagedModule`, now shared with Update Modules), so no duplicate folder is left. A busy lock after the apply starts reports "stays staged".
- **Update available (AC#9):** App keeps the latest check's offers (from the startup check and from Update Modules). The row's Update action opens the Updates window with only that module checked.
- **Docs:** installation.md's Modules section, a trust-model line (a zip you install is trusted; the Mark of the Web does not reach the extracted files), and RC-43 in the RC checklist.

**Minor call:** a zip of an installed module applies whatever its version, the same or older included. It is an explicit action, and reinstalling is the repair route.

## Verification

- **Standard verification on R25, R26 and R27:** 1022/1022 each, 0 warnings, format clean.
  - One R27 run failed `StagingLockTests.AHolderThatEndsWithoutReleasing…`, a test this change doesn't touch. It passed 5 isolated reruns and a second full run; the flake is tracked as TASK-266.
  - Test-count floor raised to 1022.
- **Revit legs on 2025, 2026 and 2027, run by Claude** (in-process via rvt-mcp):
  - an id clash, a GUID clash and another year's build are refused, naming both sides;
  - local (with a leading folder), UNC (`\\localhost\C$`) and Mark-of-the-Web zips each stage;
  - after a restart the module is Active from `Modules\{id}`;
  - a 1.0.1 zip takes the update path, and after the restart there is one folder at 1.0.1;
  - the flag is released every time, and no new log errors appear.
  - In-session unload could not be measured, because rvt-mcp pins the module; the update staged for restart, as designed.
- **Owed (human, MANUAL-CHECKS):** the picker, the result dialog and row refresh, an in-session update, and the row's Update button opening Updates in front.

## Review

- **Pass 1** (Radberi-ProductionReadiness): no Critical findings.
  - Important: a non-module folder could become the deleted backup. Fixed, with a test.
  - Minor findings fixed: a second id staged under another GUID, path containment, row detail refresh, the snapshot, a busy-lock test, the note text and the trust model.
- **Pass 2:** two-phase try blocks in the flow, `FreshInstallBlocker`, the toggle tooltip from the model, and smaller tidy-ups.

## Drafts triaged

- **TASK-264** (zip extraction bound): should-v1 bug, ordinal 33590. A user-picked zip now reaches the extractor.
- **TASK-265** (a repair beside a folder not named by its id): post-v1 bug, ordinal 90600. Only hand-copied folders are affected.
- **TASK-266** (flaky staging-lock test): should-v1 bug, ordinal 33595. A flake can block CI.

CI's coverage ratchet then failed on Commands (10.7%, floor 12.0): the flow names Revit types, so none of it ran headless. The staging step moved to a Revit-free InstallFromFileStage with four headless tests (new with and without a known year, update, refusal, missing file); Commands is 13.6%. 1027 tests per year; floor 1027.
<!-- SECTION:FINAL_SUMMARY:END -->
