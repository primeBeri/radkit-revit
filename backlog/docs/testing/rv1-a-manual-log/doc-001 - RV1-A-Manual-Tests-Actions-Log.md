---
labels:
  - route-to-v1
  - testing
  - manual
id: doc-001
title: RV1-A Manual Tests & Actions Log
type: guide
created_date: '2026-07-03 08:05'
updated_date: '2026-07-03 13:19'
---
# RV1-A Manual Tests & Actions Log

Running log of every **manual action or in-Revit verification** required by the RV1-A (Hygiene & Correctness Sweep) delivery. All 15 milestone tasks are code-complete; the consolidated smoke session below was **completed 2026-07-03 — all items pass**.

Status legend: `DONE` (verified) · `N/A` (no manual verification needed).

## Consolidated smoke session checklist — COMPLETE (2026-07-03)

| # | Task | Action | Expected result | Status |
|---|------|--------|-----------------|--------|
| 1 | TASK-063 | Temporarily set `status: 2` in AlphaModule's `module.huml`, start Revit, then restore | Module loads normally, Status = Production; `status: 99` warns and falls back to Development | DONE (user) |
| 2 | TASK-064 | Normal Revit start — inspect the RAD·kit ribbon (Alpha/Beta) | All buttons, dropdown-item icons and highlight badges render exactly as before the refactor | DONE (user) |
| 3 | TASK-064 | Change a button's `icon:` in `module.huml`, rebuild module, accept reload prompt | New icon appears immediately; theme toggle keeps switching D/L variants | DONE (user) |
| 4 | TASK-064 | Add a push button with no `command:` to a test manifest, reload | Button warned + skipped, others build; no proxy slot consumed | DONE (user) |
| 5 | TASK-066 | Toggle Revit dark/light theme several times | Theme swaps normally, no log errors | DONE (user) |
| 6 | TASK-065 | Dev mode on; rebuild BOTH Alpha and Beta modules in one `dotnet build` | ONE combined prompt listing both modules; "Reload all" reloads both | DONE (user) |
| 7 | TASK-065 | Dev mode on; edit an icon PNG in Alpha AND Beta within ~1 second | Both modules' icons refresh within ~1s, no dialogs | DONE (user) |
| 8 | TASK-065 | Disable a module while a rebuild prompt is pending for it | No phantom prompt/refresh for the disabled module | DONE (user) |
| 9 | TASK-068 | Run `pwsh tools/run-integration-tests.ps1` | All in-Revit tests green — dispatch path exercises the new shared containment guard | DONE (user) |
| 10 | TASK-072 | With Revit OPEN, run `dotnet build RadKit.Revit.sln` | Build succeeds with the "Core deploy incomplete … restart Revit" warning | DONE — see note |

**Item 10 note (resolved):** the user's run showed a clean, warning-free successful build. That is the *correct* outcome for a build with no Core changes: `SkipUnchangedFiles` means the locked deployed DLL is never touched, so no copy failure occurs. The warning path was then verified deterministically without Revit by holding an exclusive file lock on the deployed `RadKit.Revit.Core.dll` and forcing a Core rebuild: the build **succeeded (0 errors)** and emitted MSB3026/3027 as warnings plus the custom warning *"RAD·kit: Core deploy incomplete — the Addins\2026 folder is locked (is Revit running?). The build succeeded, but restart Revit to pick up Core changes."* The fresh DLL was redeployed after the lock was released (deploy timestamps confirmed matching).

## Final automated status (2026-07-03)

- Headless suite: **256 passed / 0 failed / 0 skipped** (was 199 at baseline — +57 tests).
- In-Revit integration suite: green (user-run, item 9).
- Full solution build: 0 warnings / 0 errors (AnalysisLevel=latest, TreatWarningsAsErrors).
- `dotnet restore --locked-mode`: passes. `dotnet format --verify-no-changes`: passes.

## Actions log (chronological)

- **2026-07-03** — Milestone started on `feat/rv1-a-hygiene-sweep`. Baseline: 199 tests green.
- **2026-07-03** — Committed in-flight TASK-036/037/057/058/060/061 batch + route-to-v1 planning reorg.
- **2026-07-03** — TASK-063: lenient-enum integer branch fixed; 18 direct converter tests (217 green).
- **2026-07-03** — TASK-064: Revit-free `RibbonLeafWalker` shared by both map builders; highlight map once per module, fast-path before slot resolution (225 green).
- **2026-07-03** — TASK-066: theme-dict stream disposed; sweep also fixed the same leak in `App.LoadEmbeddedIcon`.
- **2026-07-03** — TASK-067/068: manifest `id` path-validated; shared `PathContainment` guards all three manifest-fed path sites (234 green).
- **2026-07-03** — TASK-065: dev-mode handlers queue pending targets; combined multi-module reload prompt.
- **2026-07-03** — TASK-043: `IDisabledModulesStore` seam + disabled-on-scan test + QC-19 store characterisation tests (241 green).
- **2026-07-03** — TASK-040: CoreConfig validation + safe fallback; schema doc `docs/conventions/core-config.md` (247 green).
- **2026-07-03** — TASK-075: `PanelOrdering` extraction, IconResolver test teardown, proxy-slot drift guard via `ProxySlotPoolSpec` (256 green).
- **2026-07-03** — TASK-072: DeployAddin warn-and-continue on Revit lock. TASK-073: stale self-check.ps1 removed. TASK-070: XML-doc gate on SDK.Testing (zero violations).
- **2026-07-03** — TASK-069: .editorconfig + AnalysisLevel=latest; one-time `dotnet format` normalisation; verify-no-changes passes.
- **2026-07-03** — TASK-071: NuGet lockfiles committed (9 sln projects + Alpha/Beta); locked-mode restore verified.
- **2026-07-03** — TASK-074: CLAUDE.md SDK/testing drift corrected; canonical Revit-version statement (RevitYear authoritative; V1 = 2025+2026).
- **2026-07-03** — Follow-on hand-offs recorded on TASK-076, TASK-088, TASK-090; deferred tech debt recorded as TASK-096.
- **2026-07-03** — **User completed the consolidated smoke session — items 1–9 confirmed.** Item 10 resolved via a deterministic lock simulation (see note above). **RV1-A verified end-to-end; merged to master and milestone archived.**
