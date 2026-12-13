---
paths:
  - "**/*.csproj"
  - "**/*.props"
  - "**/*.targets"
  - ".github/**"
  - "tools/*.ps1"
---

# Build rules — RadKit

Multi-Revit build matrix and CI. Packaging, module build plumbing, the bundle and signing: [`build-release.md`](build-release.md).
Revit-assembly load wall: [`testing.md`](testing.md).
Rationale: `.claude/history/rules/build.md`.

## SDK is pinned; the TFM is not the SDK

- `global.json` pins SDK **10.0.404** (`latestPatch`); CI's `setup-dotnet` reads it, so an SDK bump is a
  `global.json` edit, never a workflow edit (unpinned, local and CI analysers disagree). Edit **both**
  `global.json` files (below); `GlobalJsonPinTests` fails if their `sdk` blocks differ.
- **Two test runners, chosen by the cwd's `global.json`:** root = Microsoft.Testing.Platform (headless
  xunit.v3); `src/RadKit.Revit.SDK.IntegrationTests/global.json` = VSTest (ricaun), so run the in-Revit
  suite from that folder (`run-integration-tests.ps1` does).
- Every project targets `net10.0-windows` (decision-023) except the IconHelper CLI (`net10.0`) and **the Bootstrap on 2025/2026**:
  `net8.0-windows`, so a host below the .NET 10 floor still loads it (TASK-165); `pack-bundle.ps1` checks
  it. Switch a TFM per csproj, never with a global `/p:TargetFramework` (NU1202).

## Per-year matrix is configuration-driven, not TFM-driven

- The year comes from the configuration (`Debug R25` … `Release R27`), never the TFM; plain
  `Debug`/`Release` = dev default (2026). `/p:RevitYear=` still overrides. Don't multi-target.
- Year-forked code uses `#if REVIT2025` / `REVIT2026` / `REVIT2027`. Per-year package pins are conditional
  `ItemGroup`s in `Directory.Packages.props`.
- **Adding a project:** map all eight configurations in the sln (copy an existing project's block);
  `<Configurations>` is already declared centrally.

## Per-year lockfile AND per-year obj — never remove either

- `NuGetLockFilePath = packages.$(RevitYear).lock.json`: commit **every** year's lockfile for every
  project, year-agnostic ones included. After any package change, regenerate **every** year locally or
  CI's `--locked-mode` restore fails.
- `BaseIntermediateOutputPath = obj\$(RevitYear)\` must stay in `Directory.Build.props` (before
  `Microsoft.Common.props`): without it the last-restored year silently wins and an R26 build compiles
  against 2025 packages **with no error**.
- Keep `obj/**` in `DefaultItemExcludes`, or the other year's generated `AssemblyInfo.cs` is swept into
  `Compile` (CS0579).
- Restore per year: `dotnet restore /p:RevitYear={year} --locked-mode`.
- **Verify any change here** by reading the built DLL's AssemblyRefs (`PEReader`/`MetadataReader`):
  `RevitAPI 25.x` for R25, `26.x` for R26, `27.x` for R27.

## Revit API package pins

- `Nice3point.Revit.Api.*` pins sit on each year's **lowest stable line** (`2025.0.2`, `2026.0.4`,
  `2027.0.0`) so Core never calls an API missing on an un-updated install. Raising one raises the minimum supported
  Revit point release — a product decision: change the pin comment, the floor record and `$RevitApiFloor` together.
- Every Revit API reference carries `ExcludeAssets="runtime" PrivateAssets="all"` (details in
  [`testing.md`](testing.md)). If `RevitAPI`/`RevitAPIUI`/`AdWindows` ever appears in `bin` or a deploy
  folder, fix the offending reference — never add a delete-after-copy step.

## `RadKit.addin` is generated — no source file

- `GenerateAddinManifest` (Core csproj) writes it from an inline template; `DeployAddin` copies it with
  the runtime files to `%APPDATA%\Autodesk\Revit\Addins\$(RevitYear)\` (skipped when that folder is
  absent). Never reintroduce a checked-in `.addin`; the `ClientId` lives only in that target.
- **The manifest's entry assembly is `RadKit.Revit.Bootstrap.dll`** (`RadKit.Revit.Bootstrap.Bootstrap`),
  never Core — pointing it at Core silently disables core self-update (see `updater-core.md`).
- Bootstrap must be signed like Core (its own `SignRadKitBootstrap` target): Revit's publisher check
  inspects the entry assembly.
- Keep the template semicolon-free: `WriteLinesToFile` splits `Lines` on `;`.

## CI (`.github/workflows/ci.yml`)

- Jobs run where the repository variable `CI_RUNS_ON` says; unset (always, on a public repository), `windows-latest`.
  Set, on a private repository only, the owner's self-hosted runners (`tools/ci/Install-SelfHostedRunner.ps1`, which
  refuses a public one; `NETWORK SERVICE`; Revit is installed). Write
  every step for Windows on a machine that is not clean, and give any new job that builds the throwaway `%APPDATA%`
  step, so no build reaches a real Revit.

- AlphaModule/BetaModule are deliberately **outside the sln**; CI restores/builds them in an explicit
  step. A new module project must go into that step or the sln, or its lockfile isn't enforced.
- `DeployAddin` skips (the throwaway `%APPDATA%` has no `Addins\{year}`); `RadKitDeployModule` writes into it —
  both are expected.
- The in-Revit integration tier is **not** in CI (needs signing plus a Revit-provisioned runner).
- The `secrets` job scans the pushed or PR range with betterleaks (pinned version and the windows_x64 zip's SHA-256)
  and `.betterleaks.toml`, in Git Bash: put it first on the PATH, as a desktop finds WSL's `bash.exe` first.
  Its exclusions go in each rule's `filter`, because `[extend]` drops a global `prefilter`. Every new rule needs
  fixtures in `.github/secrets-fixtures/` (TASK-143).
- CI guards (`tools/ci/`, TASK-152): a PR that adds tests raises `test-count-floor.psd1` to the new count (the gate
  passes without it, so nothing else will). Regenerate `coverage-floor.psd1` with `Test-CoverageRatchet.ps1 -Update`
  from the PR's CI coverage artifact, never a local run.
- The git remote is `primeBeri/radkit-revit` (README badge points there).
