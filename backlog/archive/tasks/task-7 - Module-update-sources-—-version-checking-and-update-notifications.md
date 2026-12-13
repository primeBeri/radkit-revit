---
id: TASK-7
title: Module update sources — version checking and update notifications
status: Done
assignee: []
created_date: '2026-06-15 21:47'
updated_date: '2026-07-15 19:57'
labels:
  - framework
  - distribution
milestone: m-4
dependencies:
  - TASK-091
  - TASK-078
references:
  - plans/route-to-v1/04-update-mechanism.md
priority: medium
ordinal: 5000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Simple, incremental first step toward a module distribution system — without building a full store UI.

**Model:** A module (or the core config) declares a source URL pointing to a version manifest file (HUML or JSON). On startup, RADkit fetches each declared source URL and compares the remote version against the locally installed version. If a newer version exists, the user is notified via the Output window or a toast message.

**Scope (intentionally limited — full store is M7):**
- Version manifest format: define a simple HUML schema (id, version, download-url, changelog?)
- Source declaration: either per-module in module.huml or a sources list in config.huml
- Startup check: async, non-blocking; does not delay Revit startup
- Notification: message in Output window ("Update available: PyRevitTools.Project 1.2.0 → 1.3.0") and/or a ribbon badge
- Manual download: user clicks a link that opens the download URL in the browser (no in-app download yet)

**Not in scope here:** In-app download, auto-install, store UI, catalog browsing — those are M7.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Module source URL can be declared in module.huml or config.huml
- [x] #2 RADkit performs an async version check on startup for each declared source
- [x] #3 Startup time is not meaningfully increased (checks run in background after Revit is ready)
- [x] #4 If a newer version is available, the Output window displays a clear notification with the current and available version
- [x] #5 Version manifest format is documented in the HUML schema reference
- [x] #6 No update is applied automatically — user is informed only
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. New Updates/UpdateChecker.cs (Core): orchestrates the notify-only startup check — throttle (one check per source-set per 6h via a last-checked stamp file under UpdateCache), gather via UpdateCatalogue.GatherAsync, compare against installed module manifests (match by id, SemVersion.TryParse both sides; unparseable installed version → skip with debug log) and Core's own version vs the core repo bundle asset (deferred to TASK-095's check — module notify only here unless cheap), produce a Revit-free UpdateCheckReport.
2. Wire into App.OnStartup after DispatchRevitStartup: if config.CheckForUpdates && Sources.Count > 0 → Task.Run the check; on completion marshal the notification into the Output window via CoreOutputChannel/OutputState (must be UI-thread-safe — check how OutputState.InvokeOnUiThread works for background writers) with one line per available update; fail-silent (catch-all → Log.Warning).
3. Headless tests: UpdateCheckerTests for the comparison logic (installed vs catalogue → newer/equal/older/unparseable) and throttle stamp behaviour.
4. Output notification wording: "Update available: {id} {installed} → {remote} ({source})" + release-notes presence hint; no auto-download (AC#6).
5. Manual smoke item queued in doc-006 (Output window notification visible in Revit).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Route-to-V1 register: UP-04 — the notify-only slice ships first, before any in-app download executes. Build on TASK-091's IModuleSource catalogue (don't hand-roll source polling here) and TASK-078's Core version for the self-update check. Check must run off the UI thread, fail silently to a logged warning, and be switchable via a check-for-updates config flag.

Delivered: Updates/UpdateChecker (pure compare: id case-insensitive match, sidecar-GUID identity conflict guard, unparseable-version skip notes, strictly-newer only, installed-modules only) + UpdateCheckThrottle (6h stamp, fails open) + App.OnStartup step 9 (snapshot on UI thread, Task.Run, fail-silent, single-dispatcher-hop Output notification as a real command block — AppendEntry is a no-op without BeginCommand). 13 new headless tests; suite 420/420. AC#1: declared in config.huml (sources::); per-module module.huml override deliberately deferred post-V1 per the TASK-083 design note. AC#5: format documented in core-config.md + huml.md + the decision note (the design superseded the old 'version manifest file' concept with asset naming + optional sidecar). AC#4 (visible notification in Revit) queued as doc-006 smoke item S1 — checked after the batched smoke session.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Notify-only startup update check (UP-04) delivered and smoke-verified (doc-006 S1, 2026-07-05): Output-window notification appeared on first run against a live path source ("alpha-module: 1.0.0 → 1.1.0"), no startup slowdown, and the 6-hour throttle correctly suppressed the check on the second run. Implementation: Updates/UpdateChecker (pure compare) + UpdateCheckThrottle (stamp file, fails open) + App.OnStartup step 9 (UI-thread snapshot, background Task, fail-silent, atomic single-dispatcher-hop Output block — AppendEntry is a no-op without BeginCommand, see .claude/rules/updater.md). Core-update notify line added by TASK-095. 13 headless tests. Per-module module.huml source override deliberately deferred post-V1 (TASK-083 design note).
<!-- SECTION:FINAL_SUMMARY:END -->
