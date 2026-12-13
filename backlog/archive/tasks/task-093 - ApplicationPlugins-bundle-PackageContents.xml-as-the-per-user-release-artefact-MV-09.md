---
id: TASK-093
title: >-
  ApplicationPlugins bundle (PackageContents.xml) as the per-user release
  artefact (MV-09)
status: Done
assignee:
  - Claude (RV1-E delivery)
created_date: '2026-07-02 21:25'
updated_date: '2026-07-05 09:40'
labels:
  - route-to-v1
milestone: m-18
dependencies:
  - TASK-089
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: high
ordinal: 91000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
There is no distributable install today — only the developer post-build copy. Decision from the route-to-v1 review: per-user install (self-update needs elevation-free writes; the all-user Addins folder becomes admin-only Program Files in Revit 2027), packaged as an ApplicationPlugins .bundle whose PackageContents.xml declares per-year Components (RevitPlatform/SeriesMin/SeriesMax) pointing at the R25/R26 outputs — one artefact serving both years, one folder for the updater to own (%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle), and the format an eventual Autodesk App Store listing needs. The raw Addins\{year} post-build copy remains the developer loop. Document the enterprise all-user path (IT-managed deploy of the same bundle to ProgramData\Autodesk\ApplicationPlugins, updates disabled) without productising it. Requires TASK-089 (per-year outputs); pairs with TASK-046 (signing).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A packaging step produces RADkit.bundle with PackageContents.xml gating per-year components; dropping it in %APPDATA%\Autodesk\ApplicationPlugins loads the right build in Revit 2025 and 2026
- [x] #2 Install/uninstall/upgrade-in-place are documented; uninstall leaves no orphaned load
- [x] #3 The bundle is produced by script/CI (release artefact), not hand-assembled
- [x] #4 Enterprise all-user guidance (ProgramData path, updates disabled) is documented as guidance only
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Plan (RV1-E delivery, 2026-07-04)

1. **`tools/pack-bundle.ps1`** — the release packaging step:
   - Per year (2025, 2026): locked restore + `Release R2x` build (build already generates `RadKit.addin` and, when a signing cert is configured, signs Core — TASK-046 composes for free).
   - Copy the runtime set (same as DeployAddin: `*.dll`, `*.json`, `RadKit.addin`) → `artifacts/bundle/RADkit.bundle/Contents/{year}/`.
   - Write `PackageContents.xml` at bundle root: `ApplicationPackage` with per-year `<Components>` gated `SeriesMin/SeriesMax = R2025 / R2026`, each `ComponentEntry.ModuleName = ./Contents/{year}/RadKit.addin`, `LoadOnRevitStartup=True`; `AppVersion` read from `Directory.Build.props <Version>`. Fixed ProductCode/UpgradeCode GUIDs (stable identity across upgrades).
   - Zip → `artifacts/RADkit.bundle-{version}.zip` (the release artefact).
   - **Automated validation** in-script: per-year `.addin` + Core.dll present; Core.dll AssemblyRef check (PEReader) confirms RevitAPI 25.x in Contents/2025 and 26.x in Contents/2026 (the build.md verification trick, now enforced at packaging time).
2. **CI**: a `bundle` job (needs both years, so separate from the matrix) runs the script and uploads the zip as a workflow artifact — AC#3's "script/CI" both satisfied and rot-guarded.
3. **Docs**: `docs/installation.md` — per-user bundle install (`%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle`), uninstall (delete folder; no orphaned load — the .addin lives inside the bundle), upgrade-in-place (replace folder), the dev-loop coexistence warning (the post-build `Addins\{year}` copy is a SECOND load of the same ClientId — remove one before running with the other), and enterprise all-user guidance (`%PROGRAMDATA%\Autodesk\ApplicationPlugins`, updates disabled) as guidance only (AC#4).
4. **Manual smoke (batched → doc-005)**: user drops the bundle in ApplicationPlugins, temporarily removes the dev `Addins\2026\RadKit.addin`, launches Revit 2026 → RAD·kit tab appears; delete bundle → clean unload on next start. (Only 2026 verifiable locally — no Revit 2025 on the dev machine; R25 component is structurally validated only.)
5. Rules: build.md gains a bundle section (layout, GUID stability, the double-load trap).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-07-04 (RV1-E delivery): tools/pack-bundle.ps1 builds both years, assembles RADkit.bundle (fixed ProductCode {5B936411-547E-476D-9CDC-DA054FD1734F} / UpgradeCode {6DE0EFDC-7CBD-4251-B3D1-EFE2D7E392AE} — never regenerate), validates the payload (per-year RevitAPI AssemblyRef via PEReader: 25.0.0.0 / 26.0.4.0 confirmed; no host-assembly leaks; Wpf.Ui present) and zips artifacts/RADkit.bundle-0.9.0.zip. CI 'bundle' job produces + uploads it as a workflow artifact (AC#3). docs/installation.md covers install/uninstall/upgrade-in-place, the dev-loop double-load trap, and enterprise ProgramData guidance (AC#2, #4).

**Found + fixed a real fresh-install crash:** WPF-UI's ExcludeAssets=runtime Private=false meant Wpf.Ui.dll never reached ANY build output — the dev machine ran on stale pre-flag copies in Addins\2026, and a fresh (bundle) install would have crashed on the first WPF-UI control. Reference is now a plain PackageReference; bundle validation pins Wpf.Ui.dll as required. Rules: build.md (bundle section), wpf.md (ALC whitelist section). Follow-on tech debt: TASK-112 (deploy never removes orphans — the masking mechanism).

AC#1 remains: the in-Revit load smoke (bundle in %APPDATA%\Autodesk\ApplicationPlugins → RAD·kit loads) is a manual step — batched in doc-005 §4; Revit 2025 half needs a 2025 install (TASK-110).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
`tools/pack-bundle.ps1` builds both years and assembles `RADkit.bundle` (PackageContents.xml with per-year SeriesMin/Max-gated components, fixed ProductCode/UpgradeCode GUIDs — never regenerate), validates the payload (per-year RevitAPI AssemblyRef via PEReader, no host-assembly leaks, Wpf.Ui.dll present) and zips `RADkit.bundle-{version}.zip`. CI `bundle` job produces + uploads it per push. `docs/installation.md`: install/uninstall/upgrade-in-place, dev-loop double-load trap, enterprise ProgramData guidance (ACs #2–#4).

**AC#1 verified 2026-07-05 (user smoke, Revit 2026):** bundle dropped into `%APPDATA%\Autodesk\ApplicationPlugins` loaded RAD·kit correctly — recorded in doc-005. The Revit 2025 runtime half remains structurally validated only (RevitAPI 25.x AssemblyRef enforced at packaging time); its live smoke rides TASK-110 with the rest of the R25 runtime verification (no Revit 2025 on the dev machine).

**Notable fix riding this task:** WPF-UI's `ExcludeAssets="runtime" Private="false"` meant Wpf.Ui.dll never reached any build output — dev machines ran on stale pre-flag copies in Addins\{year}; a fresh install would have crashed on the first WPF-UI control. Now a plain PackageReference, regression-guarded by the bundle's required-file validation. Follow-on tech debt: TASK-112 (deploy never removes orphans — the masking mechanism).

Rules: build.md (bundle section), wpf.md (Wpf.Ui ships with Core). No HUML changes.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
