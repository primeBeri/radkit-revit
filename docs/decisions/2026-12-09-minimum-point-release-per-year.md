# Decision record: the minimum Revit point release per year

**Date:** 2026-12-09 · **Status:** Decided (applies decision-010) · **Task:** TASK-147 (V1-01, N-27)

This is the one place the floor is written down. `README.md`, `tools/pack-bundle.ps1` and the release notes
(TASK-128) all point here.

## The floor

RAD·kit 1.0 supports the Revit builds that run add-ins on **.NET 10**:

| Year | Supported builds | RevitAPI assembly version of the floor |
|---|---|---|
| 2025 | **2025.5 and later** | `25.5.0.0` |
| 2026 | **2026.5 and later** | `26.5.0.0` |
| 2027 | **2027 from its first update, and later** | `27.0.10.0` |

Builds of 2025 and 2026 **before .5** are not supported: they run add-ins on .NET 8, whose support ended in
November 2026.

- **What happens below the floor.** The Bootstrap stays on .NET 8 for 2025 and 2026 (decision-023), so on
  such a build it still loads. It shows the "RAD·kit needs Revit 2025.5 / 2026.5 or later" dialog and leaves
  Revit running without RAD·kit (TASK-165). Nothing else is promised there.
- **Assembly versions.** RevitAPI's `AssemblyVersion` tracks the point release. Measured on 2026-12-09:
  - 2025.5.10 (25.5.10.17) ships `25.5.10.0`;
  - 2026.5 (26.5.0.55) ships `26.5.0.0`;
  - 2027.3 (27.3.0.28) ships `27.3.0.0`.

  A shipped DLL compiled against a newer RevitAPI than the floor's binds on the floor build only through
  Revit's own resolver. TASK-109 saw 27.4 references bind on a 27.3 host, but no recorded mechanism
  explains it, so RAD·kit does not rely on it. `pack-bundle.ps1` therefore fails when any DLL in a year's
  component references RevitAPI or RevitAPIUI above that year's floor, or from another year.

## Why 2027's floor is its first update, not 2027.0

decision-010 says "2027". The version numbers make it the first 2027.0 update:

- No release of Nice3point.Revit.Toolkit or Extensions references RevitAPI 27.0.0.0, the 2027.0 release
  (TASK-155, measured 2026-12-08). The lowest, 2027.0.0 of each, references **27.0.10.0**.
- Core's application derives from the Toolkit. So on 2027.0 itself, Core's start-up rests on that
  unexplained resolver behaviour.
- The Nice3point.Revit.Api packages mirror Revit's builds: 2027.0.0 is the release, and 2027.0.10 and
  2027.0.20 are its updates. So 27.0.10 is 2027's first update (its exact product name is inferred from
  that pattern).

The floor is stated where RAD·kit can stand behind it, which is RevitAPI 27.0.10. Whether 2027.0 works
anyway is a question for the RC floor run (below): run rc.3's 2027 floor on 2027.0 itself if a 2027.0
install is available, and record the result here.

## The policy (decision-010)

The floor follows the .NET LTS that Autodesk moves its supported Revit versions onto. When Autodesk moves
a Revit year to a new .NET LTS, raising RAD·kit's floor for that year is **reviewed as a release decision**:

- a new decision record;
- the table above, and the matching table in `pack-bundle.ps1`;
- the README and the release notes.

It is never a silent change.

## Testing it (decision-020)

Every release candidate runs each year's latest point release. Each year's floor runs at least once before
1.0.0, in rotation: rc.1 on 2025, rc.2 on 2026, rc.3 on 2027. If a year's floor is never run, the 1.0.0
release notes mark that floor *untested*. The steps are in `docs/release/rc-checklist.md`, and the results go
in the RC record (doc-008).

## Release-notes text

Every release's notes carry this paragraph (TASK-128):

> **Supported Revit versions:** Revit 2025.5 and later, 2026.5 and later, and 2027 with its first update
> (RevitAPI 27.0.10) or later. Builds of 2025 and 2026 before .5 run add-ins on .NET 8 and are not supported. RAD·kit's minimum version follows the .NET LTS
> that Autodesk moves Revit onto; each change is announced in these notes.
