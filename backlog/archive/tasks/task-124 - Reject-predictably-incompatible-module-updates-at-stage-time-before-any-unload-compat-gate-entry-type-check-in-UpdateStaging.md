---
id: TASK-124
title: >-
  Reject predictably-incompatible module updates at stage time, before any
  unload (compat gate + entry-type check in UpdateStaging)
status: Done
assignee:
  - '@claude'
created_date: '2026-11-08T17:17:00Z'
updated_date: '2026-11-08T17:25:00Z'
labels:
  - updater
  - loader
milestone: m-4
dependencies: []
references:
  - src/RadKit.Revit.Core/Updates/UpdateStaging.cs
  - src/RadKit.Revit.Core/Loader/ModuleCompatibilityGate.cs
  - docs/decisions/2026-07-05-update-sources-model.md
priority: high
type: bug
ordinal: 118000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found 2026-11-08 during TASK-122 AC#3 (user-raised design concern). ModuleCompatibilityGate (min-core-version, min/max-revit-version) runs ONLY in ModuleLoader.LoadModule. UpdateStaging validates manifest shape/GUID/assembly at stage time but never runs the gate on any of its three paths (StageFromZip/StageFromDirectory, BeginApplyStagedNow, Reconcile). Consequences: (1) in-session: an incompatible package is unloaded -> swapped -> rejected by the gate -> rolled back -> reloaded — the risky unload/rollback path taken for a failure knowable from one manifest line (observed: alpha-module 1.2.0 with min-core-version 1.2.0 on Core 0.9.0). (2) WORSE, restart path: if such a package is staged and the in-session unload falls back (the universal case before TASK-122), the startup reconciler applies it over the working version and the module loads into Error with no rollback — an update can replace a working module with a broken one. Principle (user): reject everything predictable before unloading; keep unload->swap->rollback only for unpredictable failures (OnLoad/OnRevitStartup throwing, dependency load failures). Implement AFTER PR #12 (TASK-122) merges.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Staging an update whose module.huml fails ModuleCompatibilityGate (min-core-version, min/max-revit-version, malformed gate value) throws a clear message naming both versions; nothing is staged and the installed module is never unloaded
- [x] #2 Staging an update whose declared entry-type is absent from the assembly (checked via metadata, without loading it) is rejected the same way
- [x] #3 The startup reconciler and the in-session apply re-run the same checks and quarantine an incompatible staged update instead of applying it — a working installed version is never replaced by an incompatible one
- [x] #4 Update Modules reports the rejection reason per module (e.g. 'requires RAD·kit Core 1.2.0, installed 0.9.0') and leaves that module Active and untouched
- [x] #5 Headless tests cover every gate failure, the null-running-year convention, the entry-type check, reconcile quarantine and the compatible happy path; R25+R26 suite green
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. UpdateStaging takes the gate inputs (running Revit year int?, Core SemVersion) via ctor — plain values, stays Revit-free; callers (App startup reconcile, UpdateModulesCommand) pass RunningRevitYear + CoreVersionInfo.Current.
2. Shared validation (ReadValidManifest, used by stage, in-session apply and reconcile) runs ModuleCompatibilityGate.Check; failure = clear 'requires RAD·kit Core X (installed Y)' problem: stage throws (nothing staged, installed untouched); reconcile/in-session apply quarantine instead of applying.
3. Entry-type pre-check without loading: read the staged assembly with System.Reflection.Metadata (PEReader/MetadataReader, no assembly load, no file lock) and confirm the manifest entry-type TypeDef exists.
4. Update Modules: per-module failure message surfaces the gate reason; optionally list skipped incompatible updates in the dialog/Output.
5. Tests first (headless UpdateStagingTests): stage rejects min-core > installed, min/max-revit outside running year, malformed min-core; null running year skips year checks (gate convention); missing entry-type rejected; reconcile quarantines an incompatible staged dir and leaves the installed version; compatible package still stages/applies.
6. Docs/rules: updater.md staging bullet; design note §post-download verification.

Refinements after research (2026-11-08):
- UpdateStaging ctor becomes (stagingRoot, int? runningRevitYear, SemVersion coreVersion) — required, so no caller can silently skip the gate. Callers: App.OnStartup reconcile (runningRevitYear, CoreVersionInfo.Current), UpdateModulesCommand (year, Current), LoaderIntegrationTests.
- New private CheckInstallable(dir, manifest) after ReadValidManifest + GUID check on all three paths: ModuleCompatibilityGate.Check + metadata entry-type check (PEReader/MetadataReader, nested types via '+'). Stage throws 'Update for {id} {version} rejected — {reason}'; reconcile + BeginApplyStagedNow quarantine.
- NEW public UpdateStaging.CheckStaged(guid, out problem) (non-mutating) — ModuleLoader.UpdateModule calls it BEFORE HideModulePanels/unload; a failing staged update returns NotApplied with the module untouched (defence in depth independent of command ordering). In-Revit test: incompatible content written straight into the staging dir -> UpdateModule NotApplied, module still Active with the SAME ALC (never unloaded).
- Test fixture refactor: UpdateStagingTests' fake text 'Test.dll' becomes a copy of the real HappyFixtureModule.dll (already staged in the unit-test output by TASK-122) with entry-type RadKit.Fixtures.HappyFixtureModule.HappyEntry; version markers move to marker.txt.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Verification 2026-11-08: headless 474/474 R25+R26 (14 new: UpdateStagingTests gate theory x4, null-year skip, compatible stages, entry-type missing, non-PE assembly, reconcile quarantine, in-session quarantine, CheckStaged x3; ModuleUnloadCollectionTests.UpdateModule_IncompatibleStagedUpdate_IsRejectedBeforeAnyUnload — red before = RevitAPIUI load, i.e. it went straight into hide/unload), 0 warnings, format clean; in-Revit 12/12 incl. in-session UpdateModule through the new pre-check. Fixture refactor: UpdateStagingTests now stage the real HappyFixtureModule.dll (versions told apart by marker.txt) — behaviour-neutral, 25/25 before any production change. AC#4: UpdateModulesCommand's existing per-module catch prints 'update failed — Update for '<id>' <ver> rejected — not compatible with this installation: <gate message> The installed version is untouched.' (stage-time throw, before UpdateModule; module stays Active) — verified by code path + headless message assertions, not yet watched live (optional manual: store a package with min-core-version above the installed Core and run Update Modules). Ordering check: bootstrap applies a staged Core before Core loads, so the reconciler gates against the NEW Core version. Learnings: updater.md (2 bullets) + design-note amendment; no deferred scope.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Predictable module-update failures are now rejected before anything is unloaded. UpdateStaging (ctor now takes the running Revit year + Core version) runs a shared CheckInstallable on every path — ModuleCompatibilityGate (min-core-version, min/max-revit-version; unknown year skips year checks, as at load) and an entry-type check read from the assembly's metadata without loading it: staging throws a clear 'rejected — not compatible…' message (nothing staged, installed module untouched), in-session apply and the startup reconciler quarantine instead of applying (the reconciler can no longer replace a working module with an incompatible one — it has no rollback). ModuleLoader.UpdateModule calls the new non-mutating CheckStaged before hide/unload, so unload → swap → rollback is reserved for unpredictable failures. Tests first (14 new headless incl. a real-ALC loader test proving no unload occurs); UpdateStagingTests now use a real assembly. Verified R25+R26 474/474, in-Revit 12/12. Rules: updater.md; design note amended.
<!-- SECTION:FINAL_SUMMARY:END -->
