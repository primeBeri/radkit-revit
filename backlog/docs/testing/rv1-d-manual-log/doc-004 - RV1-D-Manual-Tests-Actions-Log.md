---
labels:
  - route-to-v1
  - testing
  - manual
id: doc-004
title: RV1-D Manual Tests & Actions Log
type: guide
created_date: '2026-07-04 19:31'
updated_date: '2026-07-04 20:34'
---
# RV1-D Manual Tests & Actions Log

Milestone: **RV1-D — Multi-Revit Build & Runtime** (m-17). Tasks: TASK-080 (MV-01 NuGet API refs), TASK-089 (MV-02 per-year configurations), TASK-081 (MV-03 year-scoped runtime state), TASK-041 (shadow-copy reload cleanup), TASK-038 (MV-08 AdWindows guard), TASK-082 (MV-11 isolation spike). **Status: COMPLETE — all ACs verified 2026-07-04.**

Sequencing principle: all code + headless verification first; every in-Revit check batched into **one smoke session at the end** (one integration run — one user click).

## Environment constraints (recorded 2026-07-04)

- Machine has **Revit 2024 and Revit 2026 (26.4.0.32)** installed — **no Revit 2025**.
- Consequence: the R25 build configuration is verified **build-only** on this machine. Live Revit 2025 runtime verification is tracked as **TASK-110** (m-18/RV1-E) — a release blocker for the "Revit 2025+2026" claim.
- Nice3point.Revit.Api reference packages pinned to the year-RTM floor: 2025.0.2 / 2026.0.4 (policy in `.claude/rules/build.md`).

## Manual actions performed (chronological)

- **2026-07-04 (agent, no user needed)** — TASK-080: verified no-Revit build via bogus `RevitDir`; no host assemblies in any bin/deploy dir; headless suite 340/340.
- **2026-07-04 (agent, no user needed)** — TASK-089: built all four R25/R26 configurations; per-year references proven by AssemblyRef inspection (RevitAPI 25.x vs 26.x); created `Addins\2025\` to exercise per-year deploy (left in place). Headless green on `Debug` and `Debug R25`; locked-mode restore green both years.
- **2026-07-04 (agent, no user needed)** — TASK-081/041: headless suite 351/351 (11 new tests); `dotnet format --verify-no-changes` green.
- **2026-07-04 21:04 (agent-initiated)** — integration run attempt #1: all 11 tests timed out — the unsigned-add-in trust prompt sat unclicked (user away; known TASK-046 limitation). No Revit process left behind.
- **2026-07-04 ~21:2x (USER)** — integration run attempt #2 with the **"Always Load" click: run succeeded**, but the runner script's output filter hid the evidence (only tests whose *names* contain "Error" printed). Filter bug found and fixed in `run-integration-tests.ps1`.
- **2026-07-04 ~21:3x (agent)** — integration run attempt #3 with the fixed filter (trust persisted, no click needed): **ALL 11 TESTS PASS** — loader ALC/reload/disable-enable, ribbon build + proxy-slot stability across reload, composite reload, cross-ALC dispatch, availability presets (sample.rvt opened), and `Harness_LaunchesConfiguredRevitYear` (TASK-089 AC#4 runtime proof).
- **2026-07-04 (agent)** — post-run evidence harvest + two findings (below); headless-test shadow-copy leak fixed; **877 debris dirs** swept from the real `%TEMP%` shadow root; post-run leak check = 0.

## Findings from the smoke evidence

1. **ricaun redirects `%TEMP%` per test run** — the production add-in loads in the test Revit and its year-scoped shadow work (CleanStale/Copy) lands in the per-run sandbox temp, not the real `%TEMP%`. So the real shadow tree shows no Alpha/Beta copies after a test run — expected, not a bug. Alpha/Beta reaching Active (they load *from* their copies) plus the year-scoped headless tests prove the mechanism.
2. **"2 active, 2 failed" in the production log is correct behaviour**: the two `PyRevit.Modules.Tools.*` modules declare `min-core-version: 1.0.0` and installed Core is 0.9.0 — the RV1-C compatibility gate rejects them with the intended clear message. **Action for the module repo (radkit-module-pyrevit-tools): set `min-core-version: "0.9.0"` (or omit) until Core 1.0.0 ships.**
3. **Headless tests leaked shadow copies** — production `CleanStale` is year-scoped now and never sweeps the un-scoped root, so test copies accumulated (877 found). Fixed: `ModuleLoaderTests.CleanUp` deletes each record's copy; the double-scan test cleans its first scan's copy explicitly.

## Optional confirmations (nice-to-glance in your next normal Revit 2026 session — not gating)

- `%TEMP%\RadKit\ShadowCopy\2026\` gains `alpha-module-*`/`beta-module-*` dirs on a normal (non-test) launch.
- Regenerating `config.huml` (rename it aside) produces the `{year}` token default; existing literal-path configs keep working.
- Dev-mode reload of AlphaModule leaves only ONE timestamped copy for it (TASK-041 visible in the real temp).

## Deferred manual actions

- **Revit 2025 runtime verification → TASK-110 (m-18)** — R25 deploy smoke, year-scoped state under `2025` subtrees, 2025+2026 side-by-side coexistence, 2025-format `sample.rvt`, integration-runner year switch. Requires a machine with Revit 2025. **Release blocker for the "Revit 2025+2026" claim.**

## Migration notes for existing installs (documented in docs/conventions/core-config.md)

- Existing `config.huml` files keep working (a literal `…\2026\Modules` path is still valid); delete or edit to adopt the `{year}` token.
- Pre-MV-03 disables in the legacy un-scoped `disabled-modules.txt` are honoured via read-fallback until the first save writes the year-scoped file (sunset tracked as TASK-111).
- Stale copies in the old un-scoped `%TEMP%\RadKit\ShadowCopy\` root are no longer auto-cleaned; this machine's were swept during the milestone.
