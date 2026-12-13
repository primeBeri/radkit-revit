# Plan 006: Centralise the Revit year and install path into MSBuild properties

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- Directory.Build.props src/RadKit.Revit.Core/RadKit.Revit.Core.csproj src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj src/modules`
> If any of those changed since this plan was written, compare the "Current
> state" excerpts against the live code before proceeding; on a mismatch, treat
> it as a STOP condition.

## Status

- **Priority**: P3
- **Effort**: S
- **Risk**: LOW
- **Depends on**: plans/001 (green test gate)
- **Category**: dx / migration
- **Planned at**: commit `1fac21d`, 2026-06-19

## Why this matters

The Revit install path and version year are hard-coded as literals in **every**
project and several deploy targets:

- `C:\Program Files\Autodesk\Revit 2026\RevitAPI.dll` (and `RevitAPIUI.dll`,
  `AdWindows.dll`) appears as a `<HintPath>` in `RadKit.Revit.Core.csproj`,
  `RadKit.Revit.SDK.csproj`, `AlphaModule.csproj`, `BetaModule.csproj` (and, after
  plan 001, the test csproj).
- The literal `2026` appears in deploy paths:
  `RadKit.Revit.Core.csproj` (`…\Addins\2026\`) and each module csproj
  (`RadKitModulesDir … \RadKit\Revit\2026\Modules`).

Two costs follow: (1) the build breaks on any machine where Revit 2026 is not at
the default path (enterprise/custom installs, different drive), and (2) moving to
Revit 2027 means a manual, error-prone edit across many files. Centralising the
year and base path into MSBuild properties in `Directory.Build.props` makes the
next version bump a one-line change and lets a machine override the path without
editing tracked csproj files.

This is a build-system refactor with **no runtime behaviour change** — the produced
binaries and deploy locations must be byte-for-byte equivalent for Revit 2026.

## Current state

- `Directory.Build.props` (repo root) — currently only sets `LangVersion`,
  `Nullable`, `TreatWarningsAsErrors`. This is the right place for the new
  properties (it is imported by every project).
- `src/RadKit.Revit.Core/RadKit.Revit.Core.csproj:38-54` — Revit references:
  ```xml
  <Reference Include="RevitAPI">
    <HintPath>C:\Program Files\Autodesk\Revit 2026\RevitAPI.dll</HintPath>
    <ExcludeAssets>runtime</ExcludeAssets>
    <Private>false</Private>
  </Reference>
  <!-- …RevitAPIUI, AdWindows identical shape… -->
  ```
  and the deploy target (`:68-81`) copies to `$(AppData)\Autodesk\Revit\Addins\2026\`.
- `src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj:12-21` — RevitAPI / RevitAPIUI with
  the same hard-coded HintPath.
- `src/modules/AlphaModule/AlphaModule.csproj:11-18` + deploy target `:21-34`:
  ```xml
  <RadKitModulesDir Condition="'$(RadKitModulesDir)'==''">$(APPDATA)\RadKit\Revit\2026\Modules</RadKitModulesDir>
  ```
  `src/modules/BetaModule/BetaModule.csproj` — same shape.

**Conventions to match:**
- Central config already lives in `Directory.Build.props` (LangVersion, Nullable)
  and `Directory.Packages.props` (versions). Add the Revit properties to
  `Directory.Build.props`.
- Keep `ExcludeAssets`/`Private` flags on each reference exactly as they are — only
  the **path string** becomes a property. (These flags are load-bearing for ALC
  identity; do not change them.)

## Commands you will need

| Purpose       | Command                                  | Expected               |
|---------------|------------------------------------------|------------------------|
| Build all     | `dotnet build RadKit.Revit.sln`          | `Build succeeded`, 0 warnings |
| Tests         | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` | `Passed! - Failed: 0` |

## Scope

**In scope** (the only files you should modify):
- `Directory.Build.props` (add properties)
- `src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`
- `src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj`
- `src/modules/AlphaModule/AlphaModule.csproj`
- `src/modules/BetaModule/BetaModule.csproj`
- `src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` — **only if plan 001
  has landed** and added literal Revit HintPaths there; migrate them to the new
  property. If plan 001 is not yet merged, skip this file and note it.
- `plans/README.md` (status row)

**Out of scope** (do NOT touch):
- Any `2026`/`2025` literal in **C# source** (e.g. the `ConfigLoader` default
  string — that is plan 002) or in docs. This plan is csproj/props only.
- The `Nice3point.Revit.Toolkit` package version (`2026.1.0`) — that is a NuGet
  version, not a path, and tracks the Revit line separately (see `.claude/rules/huml.md`
  note on deferred Nice3point updates). Leave it.
- Changing `ExcludeAssets`/`Private` semantics on any reference.

## Steps

### Step 1: Define the properties in Directory.Build.props

Add a `PropertyGroup` with the year and derived paths, each overridable from the
environment/command line:

```xml
<PropertyGroup>
  <!-- Revit target version + install location. Override RevitDir on machines where
       Revit is not at the default path, e.g. /p:RevitDir="D:\Autodesk\Revit 2026". -->
  <RevitYear Condition="'$(RevitYear)'==''">2026</RevitYear>
  <RevitDir  Condition="'$(RevitDir)'==''">C:\Program Files\Autodesk\Revit $(RevitYear)</RevitDir>
</PropertyGroup>
```

Keep the existing `LangVersion`/`Nullable`/`TreatWarningsAsErrors` PropertyGroup as
is (either add a second PropertyGroup or extend the existing one).

**Verify**: `dotnet build RadKit.Revit.sln` still succeeds (no consumer yet; this
just introduces the properties).

### Step 2: Replace the HintPaths with `$(RevitDir)`

In `RadKit.Revit.Core.csproj`, `RadKit.Revit.SDK.csproj`, `AlphaModule.csproj`,
`BetaModule.csproj` (and the test csproj if plan 001 landed), replace each
`C:\Program Files\Autodesk\Revit 2026\X.dll` HintPath with `$(RevitDir)\X.dll`,
leaving the surrounding `<ExcludeAssets>`/`<Private>` exactly as they were. Example:

```xml
<Reference Include="RevitAPI">
  <HintPath>$(RevitDir)\RevitAPI.dll</HintPath>
  <ExcludeAssets>runtime</ExcludeAssets>
  <Private>false</Private>
</Reference>
```

**Verify**:
- `grep -rn "Program Files\\\\Autodesk\\\\Revit" --include=*.csproj src` → no matches.
- `dotnet build RadKit.Revit.sln` → `Build succeeded`, 0 warnings.

### Step 3: Replace the `2026` literals in deploy paths with `$(RevitYear)`

- In `RadKit.Revit.Core.csproj`, the deploy target copies to
  `$(AppData)\Autodesk\Revit\Addins\2026\`. Replace `2026` with `$(RevitYear)`
  (there are two `Addins\2026\` references in that target — the `HostProvidedAddinFiles`
  item group and the two `Copy` destinations; update all).
- In `AlphaModule.csproj` and `BetaModule.csproj`, replace `2026` in
  `RadKitModulesDir … \RadKit\Revit\2026\Modules` with `$(RevitYear)`.

**Verify**:
- `grep -rn "Revit\\\\Addins\\\\2026\|Revit\\\\2026\\\\Modules" --include=*.csproj src`
  → no matches (the literal year is gone from deploy paths).
- `dotnet build RadKit.Revit.sln` → succeeds.

### Step 4: Confirm deploy output is unchanged for Revit 2026

Build the Core project and confirm the addin still deploys to the 2026 Addins
folder (since `RevitYear` defaults to 2026, the resolved paths are identical to
before).

**Verify**:
- `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` →
  `Build succeeded`; the build's `DeployAddin` messages reference
  `…\Addins\2026\` (unchanged).
- `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` → green.

### Step 5: Document the override in CLAUDE.md

Add one line to the "## Build & Deploy" section of `CLAUDE.md` noting the override:

```markdown
- Revit version/path are centralised in `Directory.Build.props` (`RevitYear`,
  `RevitDir`). Override on a non-standard install, e.g.
  `dotnet build /p:RevitDir="D:\Autodesk\Revit 2026"`. Bump `RevitYear` to target a
  new Revit release.
```

**Verify**: `grep -n "RevitYear" CLAUDE.md` → matches.

## Test plan

- This is a build-system change with no runtime/logic delta; the regression check
  is "everything still builds and tests pass with the default `RevitYear=2026`".
- Optional confidence check (do not commit any change from it): run
  `dotnet build src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj /p:RevitDir="C:\Program Files\Autodesk\Revit 2026"`
  to confirm the override flows through.
- Verification: `dotnet build RadKit.Revit.sln` + `dotnet test …` both green.

## Done criteria

- [ ] `Directory.Build.props` defines `RevitYear` and `RevitDir`, both overridable
- [ ] `grep -rn "Program Files\\Autodesk\\Revit" --include=*.csproj src` → no matches
- [ ] No literal `2026` remains in csproj deploy paths (`grep` per Step 3 → none)
- [ ] `dotnet build RadKit.Revit.sln` → `Build succeeded`, 0 warnings
- [ ] `dotnet test …` exits 0; deploy still targets the 2026 Addins folder
- [ ] CLAUDE.md documents the override
- [ ] No files outside the in-scope list modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report if:

- The csproj Revit references no longer match the "Current state" excerpt (drift —
  e.g. they were already migrated to a NuGet Revit-API package).
- After Step 2/3, `dotnet build` fails to resolve `$(RevitDir)` — verify the
  property is defined in `Directory.Build.props` (imported by all projects) and not
  shadowed by a project-local definition.
- Plan 002's `ConfigLoader` work tempts you to also parameterise the C# `2026`
  literal — that is a source change, out of scope here; report the coupling, don't
  cross the boundary.

## Maintenance notes

- After this lands, migrate the literal Revit HintPaths that **plan 001** added to
  the test csproj (Step 3 of plan 001) to `$(RevitDir)\…` too. If 001 has not
  merged yet, do it as part of 001's rebase.
- Bumping to Revit 2027 is now: set `<RevitYear>2027</RevitYear>` in
  `Directory.Build.props`, verify the Revit 2027 assemblies are at
  `C:\Program Files\Autodesk\Revit 2027\`, and bump `Nice3point.Revit.Toolkit` /
  `Extensions` to the `2027.x` line in `Directory.Packages.props` (a separate
  decision — see `.claude/rules/huml.md`).
- A reviewer should diff the resolved deploy path before/after for Revit 2026 to
  confirm byte-identical output (the change must be a pure refactor at the default).
</content>
