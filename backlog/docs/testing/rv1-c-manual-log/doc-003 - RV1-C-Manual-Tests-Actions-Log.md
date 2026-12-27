---
labels:
  - route-to-v1
  - testing
  - manual
id: doc-003
title: RV1-C Manual Tests & Actions Log
type: guide
created_date: '2026-07-04 16:40'
updated_date: '2026-07-04 19:21'
---
# RV1-C Manual Tests & Actions Log

Running log of every **manual action or in-Revit verification** required by the RV1-C (Versioning & Compatibility Gates) delivery — TASK-078 (central 0.9.0 version + SemVersion/CoreVersionInfo), TASK-079 (min/max-revit-version gate), TASK-062 (min-core-version gate).

**Status: COMPLETE — smoke session run 2026-07-04, all 9 items passed.** Implementation on `feat/rv1-c-versioning-gates`; headless suite 340/340 green; merged to master and milestone m-16 archived.

Automated coverage already in place (no manual re-check needed): SemVer parse/precedence matrix, gate unit matrix (below/above/in-range/unset/impossible-range/unknown-year; min-core satisfied/unsatisfied/malformed/omitted), loader-level Error-before-activation with messages naming both sides, CoreVersionInfo reads 0.9.0 from the assembly. The smoke session below covered only what headless cannot: the real Revit year reaching the gate, dialog rendering, and the About display.

## Smoke session checklist — COMPLETE (2026-07-04, all passed)

Prep: build the solution (post-build deploys Core + sample modules), start Revit 2026.

| # | Task | Action | Expected result | Status |
| --- | --- | --- | --- | --- |
| S1 | 078 | RAD·kit ribbon → **About** | Dialog shows **"Version 0.9.0"** (not 1.0.0), module counts correct | Passed |
| S2 | 062-regress | Normal startup, open Module Management | Alpha + Beta modules **Active** (their manifests now declare `min-core-version: "0.9.0"`; Beta's old malformed `"1.0.0a"` was fixed) | Passed |
| S3 | 079 | Edit deployed `alpha-module\module.huml`: `min-revit-version: 2027`, click **Reload Modules** | Alpha in **Error**; Module Management shows message naming **2027** (required) and **2026** (running) | Passed |
| S4 | 079 | Same file: remove min, add `max-revit-version: 2025`, Reload Modules | Error naming **2025** (max) and **2026** (running) | Passed |
| S5 | 062 | Same file: restore revit bounds, set `min-core-version: "1.0.0"`, Reload Modules | Error: "requires RAD·kit Core 1.0.0 or newer … installed Core is 0.9.0" | Passed |
| S6 | 062 | Set `min-core-version: "1.0.0a"`, Reload Modules | Error naming the malformed value (not silently ignored) | Passed |
| S7 | 079/062 | Restore `min-core-version: "0.9.0"`, Reload Modules | Alpha back to **Active**; buttons dispatch (recovery via full rescan works) | Passed |
| S8 | regress | Dev-mode reload: rebuild AlphaModule DLL, accept dev prompt | Hot-reload still works (loader ctor seam change didn't disturb reload paths) | Passed |
| S9 | 079/062 | Integration suite: `pwsh tools\run-integration-tests.ps1` + one **Always Load** click | All in-Revit tests pass (fixture manifests migrated to `min-core-version: "0.9.0"`) | Passed |

Notes:
- S3–S7 edited the **deployed** manifest (`%APPDATA%\RadKit\Revit\2026\Modules\alpha-module\module.huml`) — Reload Modules re-parses manifests without a rebuild.
- Session residue: the source `AlphaModule/module.huml` keeps `min-revit-version: 2025` (still in range — deliberate).
- Reload Modules (full rescan) is the right recovery path for an Error-state module — single-module reload from the dialog refusing Error records is the known TASK-105 DX gap, unchanged by RV1-C.

## Exploratory findings — triage

No new findings from the smoke session.

| # | Finding | Verdict | Action | Recommendation |
| --- | --- | --- | --- | --- |
| — | *(none)* | | | |
