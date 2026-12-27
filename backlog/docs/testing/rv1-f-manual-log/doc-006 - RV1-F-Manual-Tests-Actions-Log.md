---
labels:
  - route-to-v1
  - testing
  - manual-log
id: doc-006
title: RV1-F Manual Tests & Actions Log
type: other
created_date: 2026-07-05 09:55
updated_date: '2026-11-08T13:11:00Z'
---
# RV1-F Manual Tests & Actions Log

Running log of every manual (user-performed) test or action required by the RV1-F Updater milestone.
Convention mirrors doc-002 (RV1-B). Items are appended as work proceeds; the batched in-Revit smoke
session at the end of the milestone executes all PENDING items in one sitting to minimise user
interruption.

Status legend: **PENDING** (queued for the batched session) · **DONE** (user confirmed) · **PARTIAL** · **N/A** (superseded).

## Batched smoke session — round 1 results (user, 2026-07-15)

| # | Task | Action (abridged — full steps in git history of this doc) | Status | Result / notes |
|---|------|--------|--------|----------------|
| S5 | TASK-095 | Bootstrap regression gate: `.addin` entry = `RadKit.Revit.Bootstrap.dll`; RAD·kit must load as before. | **DONE ✅** | Loaded successfully via the bootstrap. |
| S1 | TASK-7 (UP-04) | Notify-only update check against a path source + 6 h throttle. | **DONE ✅** | Notification on first run; correctly suppressed on second run within the window. TASK-7 → Done. |
| S2 | TASK-106 | Coalesced non-modal ribbon-sync advisory on dev-reload; silence on clean removal. | **DONE ✅** | Button landed in the slideout (Alpha Panel declares one — expected TASK-104 constraint) with the advisory in the Output window. TASK-106 → Done. |
| S3 | TASK-094 (UP-05) | In-session module update end-to-end from a path source. | **PARTIAL ⚠** | The staged-fallback leg worked perfectly: unload timed out → "update is staged and will be applied when Revit restarts" → applied cleanly at next start, module Active at 1.1.0 (this also live-verifies TASK-092's reconciler + TASK-094 AC#2). The IN-SESSION swap did not happen because the ALC failed to collect within `WaitForUnload`'s ~0.45 s of back-to-back GC passes — while dev-reload unloads of the same module succeeded (S2), pointing at GC pacing, not a new leak. **Fix applied:** `WaitForUnload` now yields 100 ms between later passes (bounded ~1.3 s) and the false "5-second timeout" message is corrected. → retest R1. |
| S4 | TASK-094 | Poisoned update (wrong GUID) leaves the installed version untouched. | **DONE ✅** | Update rejected at stage time with a clear parse/GUID message; AlphaModule unaffected. |
| S6 | TASK-095 | Staged core update applies on restart. | **FAILED → FIXED 🔧** | Bug: `CoreUpdateStager` expected `Contents/{year}/` at the ZIP ROOT, but pack-bundle.ps1 zips the `.bundle` folder itself, so real entries are `RADkit.bundle/Contents/{year}/…` — staging found no payload. Fixed: the stager now accepts one leading root folder (+ backslash entry names), pinned by two new headless tests against the real bundle layout. Also silenced the misleading "unparseable name RADkit.bundle-…" debug line (core bundles are expected in module source dirs). → retest R2. |

## Retest round 2 — results (user, Revit 2026, 2026-11-08)

Setup (2026-11-07): Core 0.9.0 deployed; AlphaModule 1.0.0; `C:\Temp\RadKitStore` rebuilt with
`alpha-module-1.1.0-revit2026.zip` (single `AlphaModule/` root folder) + `RADkit.bundle-0.9.1.zip`;
July zips moved to `_superseded-2026-07\`.

| # | Task | Action | Status | Result / notes |
|---|------|--------|--------|----------------|
| A | baseline | Startup, ribbon, Module Management, update notice, Alpha command | **DONE ✅** (one finding) | All pass. PyRevit Tools modules refused by the compatibility gate ("requires RAD·kit Core 1.0.0 … installed Core is 0.9.0") — correct gate behaviour; the external repo declared `min-core-version: 1.0.0`. Fixed there (radkit-module-pyrevit-tools `c7d781d` → 0.9.0); migration of that repo filed as TASK-121. |
| R2 | TASK-095 | Core self-update 0.9.0 → 0.9.1 via Update Modules, restart | **DONE ✅** | Staged with "applies at the next Revit start"; `bootstrap.log` "Core update applied (14 file(s))" (Bootstrap.dll skipped by design); About = 0.9.1; `Staging\core` + `core.apply` gone. TASK-095 → Done. |
| R1a | TASK-094 | In-session module update, first attempt | **FAILED → FIXED 🔧** | "Staged update content is not a valid module: module.huml is missing" — the module stager only looked at the extraction root, so a zipped module FOLDER was rejected (the July S3 run used a flat zip). Fixed in `7fe226f`: `UpdateStaging.ResolveContentRoot` descends into one unambiguous root folder (zip + directory sources), 3 new headless tests. |
| R1b | TASK-094 | Retest with the fix (core bundle removed from the store so the pre-fix 0.9.1 Core could not be re-applied) | **PARTIAL ⚠** | Package validated and staged; the IN-SESSION swap again fell back: module `OnUnload` ran cleanly ("1 Revit event subscriptions released", "AlphaModule unloaded") but the ALC was not collected within the ~2 s `WaitForUnload` window → "update is staged and will be applied when Revit restarts". On restart the reconciler applied 1.1.0 cleanly and the module loaded. Same outcome as round 1 S3 despite the GC-pacing fix ⇒ a reference outside the module pins the ALC on the update path (dev-reload unloads of the same module succeed). Needs a diagnostic task. |

## Non-Revit manual actions

| # | Task | Action | Status | Result / notes |
|---|------|--------|--------|----------------|
| N1 | TASK-091 AC#5 | **GitHub-source end-to-end against a real radkit release.** `primeBeri/radkit-revit` is private — an unauthenticated updater source reads it as 404, so no live E2E is possible until a public release exists. When one does (or a public test repo is created): add a release with an asset named `{id}-{version}-revit{year}.zip`, configure `sources:: → type: "github-repo", repo: "<owner>/<repo>"` in `%APPDATA%\RadKit\Revit\config.huml`, start Revit, and confirm the check enumerates the release and Update Modules installs it. | PENDING | The HTTP/parse path is fully pinned headless (GitHubReleasesSourceTests, canned responses incl. ETag/304); only the live-network leg is outstanding. |
| N2 | TASK-091 AC#5 | **FileSystemSource end-to-end against a local folder.** | DONE (automated + live) | Pinned by `FileSystemSourceTests` and now ALSO exercised live by S1/S3/S4 against `C:\Temp\RadKitStore`. |
