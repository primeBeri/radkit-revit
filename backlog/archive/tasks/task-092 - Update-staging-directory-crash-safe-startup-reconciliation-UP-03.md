---
id: TASK-092
title: Update staging directory + crash-safe startup reconciliation (UP-03)
status: Done
assignee: []
created_date: '2026-07-02 21:25'
updated_date: '2026-07-05 10:37'
labels:
  - route-to-v1
milestone: m-4
dependencies:
  - TASK-081
references:
  - plans/route-to-v1/04-update-mechanism.md
priority: medium
ordinal: 90000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The design spec promises "the new version is staged but not loaded until the next Revit session" on failed unload — that staging path is documentation-only; the code sets Error and stops, and startup never looks for pending updates. Build the shared staging mechanism both the module updater and core self-update ride on: %APPDATA%\RadKit\Revit\{year}\Staging\{guid}\ plus a startup pass (before LoadAllWithoutStartup scans) that applies staged content into the modules directory crash-safely (extract-to-temp, validate manifest, rename-swap, journal so an interrupted apply never corrupts an installed module). Requires TASK-081 (year-scoped paths).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A staged module update is applied atomically at next startup before module scanning; the journal makes an interrupted apply recoverable (retry or rollback, never a half-written module dir)
- [x] #2 Staged content failing manifest validation is quarantined with a clear log, not applied
- [x] #3 The failed-unload path stages the new version and reports 'restart to complete the update' instead of a dead-end Error
- [x] #4 Headless tests cover apply, interrupted-apply recovery and quarantine paths (file-system logic is Revit-free)
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. New internal static ManifestHuml (Loader) — single source for module.huml HumlOptions (KebabCase + GuidConverter + LenientEnumConverterFactory); ModuleLoader switches to it (pure refactor).
2. New RadKit.Revit.Core/Updates/UpdateStaging.cs (Revit-free): DefaultRootFor(year) → %APPDATA%\RadKit\Revit\{year}\Staging; StageFromZip(expectedGuid, stream) with zip-slip containment via PathContainment + manifest validation + guid match, atomic tmp→{guid} swap; Reconcile(modulesDirectory) — sweep .tmp-*/.radkit-incoming-* leftovers, recover *.journal (step-line state machine: begin/backup-done/swap-done → retry/complete/rollback), then apply each staged {guid} dir: validate (else quarantine), locate installed dir by guid scan (else fresh-install under manifest id), journal-first backup→swap→cleanup. Cross-volume falls back to copy+delete with the .radkit-incoming staging hop.
3. Wire Reconcile into App.OnStartup step 3b (after modules-dir create, before LoadAllWithoutStartup), try/caught — never fails startup; per-result logging.
4. Headless tests UpdateStagingTests: stage+apply (install & update), quarantine, journal recovery per step state, rollback, zip-slip rejection, leftover sweep.
5. AC#3 (failed-unload stages + 'restart to complete') is wired by TASK-094's updater flow which stages before attempting the in-session swap — checked there; mechanism (staged dir + reconciler + message) delivered here.
6. Rules: new .claude/rules/updater.md section for the journal/quarantine/containment decisions.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#3 (failed-unload path stages + 'restart to complete') deliberately lands with TASK-094: the updater flow stages FIRST then attempts the live swap, so an unload timeout leaves the staged content for this task's reconciler — the mechanism (staged dir, journal, startup reconcile, quarantine) is fully delivered here. AC#3 will be checked when TASK-094 wires it. DoD: decisions captured in new .claude/rules/updater.md; no new tech debt beyond what the rules file records; no HUML schema change (ManifestHuml is a pure refactor of existing parse options).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Staging mechanism (Updates/UpdateStaging): year-scoped Staging root, StageFromZip/FromDirectory with zip-slip containment (4th PathContainment site) + manifest validation + GUID match, journal-first apply protocol (backup → swap → cleanup with step-line recovery: retry/complete/rollback), quarantine for invalid content, unconditional leftover sweeping (.tmp-* / .radkit-incoming-*), and the InSessionApply Commit/Rollback handle added for TASK-094. Wired into App.OnStartup step 3b (before the module scan, try/caught — never fails startup). AC#3 completed by TASK-094: UpdateModule stages first, and an unload timeout now leaves the staged content with record message "Update staged — restart Revit to complete the update" instead of the dead-end Error; the startup reconciler applies it next session. 19 headless tests in UpdateStagingTests. Decisions in .claude/rules/updater.md; ManifestHuml refactor keeps ModuleLoader and the reconciler on one module.huml parse configuration.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
