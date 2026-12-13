---
id: TASK-174
title: List and install modules that configured sources offer but are not installed
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:06Z'
updated_date: '2026-12-13T03:43:44Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-168
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: feature
ordinal: 40500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-48: a module that exists only on a configured source cannot be discovered from inside Revit (‘Module-Store territory (post-V1)’, `UpdateChecker.cs:16-21`). decision-005 keeps this Should; N-13's install from file is the Must route.

- **Tier (after decisions):** should-v1 · V1-48 · Size M · Phase P3 · Owner legs: none
- **Depends on:** N-13 (OD-4 is decided by decision-005)
- **Decisions applied:** decision-005 (Should confirmed)
- **Source:** 06 §3 N-18 (04 T-20, DS-10; 02 G-22; 01 P-C04, P-C08)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A list shows the modules that the configured sources offer for the running year and that are not installed, with version, source and notes
- [x] #2 Installing one downloads it and checks the manifest after download (GitHub entries carry no GUID beforehand), then stages a fresh install through N-13's identity checks
- [x] #3 Two cases are rejected with a message naming the sources: the same id from two sources with different GUIDs, and a GUID that clashes with an installed module
- [x] #4 Headless tests cover the listing and the identity rules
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
Self-approved (owner delegation). 1. SourceCheck.AllModules: every module entry the answering sources listed, before reduction (Standard). 2. AvailableModules (Updates/, headless, Complex): List(check, installed) -> the modules offered for the running year whose id is not installed, highest version, with version, source, notes; a refusal on (a) the same id from two sources whose known GUIDs differ (names both sources), (b) a known GUID that is an installed module's under another id (names the source and the module). Downloaded(entry, manifest, check) -> refusal when the zip holds another id, or its GUID differs from a GUID another source declares for the id (GitHub entries carry none until download). 3. Post-download hook: UpdateStaging.StageFromZipForInstall and InstallFromFileStage.Stage take an optional refusal callback run on the validated manifest before anything is staged; InstallFromFileFlow.Install takes it and an origin label (Standard). 4. InstallAvailableFlow (Commands/) + AvailableModulesWindow (UI/): policy as Install from file (a new module is Install from file's decision-032 policy), no-sources message, check under ModalProgress, a window of rows (id, version, source, notes toggle shared with UpdatesWindow, Install or the refusal), download one under ModalProgress to a temp zip named by the asset rule, install through Install from file with the hook, temp removed; Module Management's 'Available modules…' button (Standard). 5. Validation: standard verification, Revit 2026 smoke with a path source offering a module that is not installed (listed, installed, staged for next start), a GUID-clash refusal; end-of-plan review by Radberi-ProductionReadiness (Complex task); learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Review (Radberi-ProductionReadiness Pass 1): ready with fixes. Fixed: updates off now also turns Available modules off (minor call: under notify with install-from-file allow the list stays usable — an explicit allow is the admin's say for installs); staged modules listed but not re-offered (StagedIds); one-source GUID conflict worded separately; duplicated 'nothing was installed' removed; header covers every source failing and modules awaiting a newer Core; download buffer freed after the copy. Residual GitHub-vs-GitHub no-GUID gap noted in updater-sources.md. Out of scope: TASK-342 (Bug Fixes, should-v1, low) — the listed version is not checked after download. Smoke 2026 (Light): the check listed smoke.available (Install) and smoke.clash (refused: GUID of installed beta-module); download -> Install from file with refuse -> 'Staged for restart'; the window painted Install #0277BD/white, refusal #666666 on #F5F5F5. Staging, store zips and temp removed afterwards.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Module Management gains **Available modules…**: it lists the modules the configured update sources offer for the running Revit year that are not installed, with version, source and release notes, and installs the one chosen.

**How it works**
- `SourceCheck.AllModules` keeps every listed entry before the reduction to one per id. `AvailableModules.List` returns the uninstalled ids, refusing up front when two sources declare different GUIDs for an id (worded separately when one source contradicts itself) or when a GUID belongs to an installed module under another id. A module staged by an earlier install is listed but not offered again.
- Install downloads the entry under ModalProgress to a temporary zip named by the asset rule, and installs it through Install from file. A new optional `refuse` hook in `UpdateStaging.StageFromZipForInstall` runs on the validated manifest under the staging lock, before anything is staged: it refuses a zip that is not the listed id, and the GUID rules again. That second pass matters for GitHub entries, which carry no GUID until download. The temporary folder is always removed.
- Policy: `updates: "off"` turns it off. `install-from-file` must also allow it, since installing a new module is that decision (decision-032).
- The release-notes toggle is now a shared `ReleaseNotesView`, used by the Updates window and this one.

**Docs:** installation, distribution, module-publishing, CHANGELOG, and updater-sources.md (the identity rule and the residual GitHub-vs-GitHub gap).

**Tests:** headless 1938/0 (17 new). Format clean. Core builds R25/R26/R27 with 0 warnings.

**Smoke, 2026 (Light):** a path source offering an uninstalled module and one with an installed module's GUID. The check listed the first with Install and refused the second, naming beta-module. Download → Install with `refuse` → "Staged for restart". Window colours: Install #0277BD on white text, refusal #666666 on #F5F5F5. Staging, the store's zips and temp files were removed afterwards.

**Review:** Radberi-ProductionReadiness Pass 1 and a re-check. All findings are fixed. The one out-of-scope finding is now TASK-342 (Bug Fixes, should-v1, low): a downloaded zip's version is not checked against the listing.
<!-- SECTION:FINAL_SUMMARY:END -->
