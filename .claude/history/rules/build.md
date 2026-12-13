# History: .claude/rules/build.md

## Rules condensation · narrative moved here
- **Date / task:** 2026-11-08 · rules-plus-history harness adoption
- **Rule now:** `.claude/rules/build.md` (130 lines). The "Integration harness year" section moved to
  `.claude/rules/integration-testing.md`; the "Runner scripts" section was dropped (the
  `-Configuration` parameter is documented in `tools/run-tests.ps1`'s header); the CI job listing was
  dropped (derivable from `.github/workflows/ci.yml`).
- **Why:** 210 lines / 14 KB, much of it narrative.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Per-year matrix · configuration-driven, not TFM-driven
- **Date / task:** RV1-D · TASK-080 (MV-01), TASK-089 (MV-02)
- **Rule now:** `build.md` § Per-year matrix.
- **Why:** Revit 2025 and 2026 both run .NET 8, so multi-version is a configuration matrix on one
  `net8.0-windows` TFM. TFM multi-targeting only enters with Revit 2027 (`net10.0-windows`).
  `RevitYear` derives from the configuration suffix (`EndsWith(' R25')`); plain configurations fall
  through to 2026. `REVIT$(RevitYear)` constants exist though no year-forked code was needed at the
  time — both years compiled from identical sources.
- **Evidence:** `Directory.Build.props`.
- **Rejected:** TFM multi-targeting for 2025/2026.
- **Superseded entries:** the single TFM became `net10.0-windows` for every year (below).

## Per-year lockfile and obj · both load-bearing
- **Date / task:** TASK-089
- **Rule now:** `build.md` § Per-year lockfile AND per-year obj.
- **Why:** `packages.lock.json` and `project.assets.json` are per-project, not per-configuration.
  Without the per-year obj split, whichever year was restored last won: an R26 build after an R25
  restore compiled against 2025 packages with no error. Year-agnostic projects also commit both
  lockfiles — harmless duplication beats a special case. `BaseIntermediateOutputPath` must be set
  before `Microsoft.Common.props` so `MSBuildProjectExtensionsPath` follows it. Default item globs
  exclude only the current `$(BaseIntermediateOutputPath)`, hence `obj/**` in `DefaultItemExcludes`.
- **Evidence:** verified by inspecting AssemblyRefs in the output (`PEReader`/`MetadataReader`).
- **Rejected:** a single shared obj/lockfile.
- **Superseded entries:** —

## Revit API pins · year-RTM floor
- **Date / task:** TASK-080
- **Rule now:** `build.md` § Revit API package pins.
- **Why:** compiling against the oldest surface guarantees Core never calls an API missing on an
  un-updated install; newer runtimes bind fine (.NET Core resolves the already-loaded `RevitAPI` by
  simple name, so a 26.0.4 reference binds against a live 26.4). `Nice3point.Revit.Toolkit`/
  `.Extensions` follow their own per-year lines.
- **Evidence:** pins `2025.0.2` / `2026.0.4` in `Directory.Packages.props`.
- **Rejected:** tracking the latest point release.
- **Superseded entries:** —

## Host assemblies · never-copy, not delete-after-copy
- **Date / task:** TASK-080, TASK-089
- **Rule now:** `build.md` § Revit API package pins (second bullet).
- **Why:** with `ExcludeAssets="runtime"` the old `DeployAddin` delete-block was removed. A Revit DLL
  reappearing in output means something re-referenced it without the flag.
- **Evidence:** bundle validation also checks no host assemblies leak.
- **Rejected:** restoring the delete-block.
- **Superseded entries:** —

## RadKit.addin · generated, entry point is Bootstrap
- **Date / task:** TASK-089; entry point changed by UP-06 / TASK-095
- **Rule now:** `build.md` § `RadKit.addin` is generated.
- **Why:** the bootstrap applies staged Core updates then loads Core (see `updater.md` § Core
  self-update); pointing the manifest at Core silently disables core self-update. Bootstrap deploys
  with Core via the `$(TargetDir)*.dll` copy (Core `ProjectReference`s it) and is signed by its own
  `SignRadKitBootstrap` target — the publisher check inspects the entry assembly, so an unsigned
  bootstrap resurrects the trust prompt even with a signed Core. ClientId
  `3E7A2B1C-9F4D-4E8A-B2C3-6D0E5F1A9B7C`. The template was year-agnostic at the time; per-year fields
  would go in the target's property. The semicolon risk is a future field value containing `;` (the
  template is XML).
- **Evidence:** `GenerateAddinManifest` / `DeployAddin` in the Core csproj.
- **Rejected:** a checked-in `.addin`.
- **Superseded entries:** earlier wording "its csproj has the same sign target" — the Bootstrap target
  is named `SignRadKitBootstrap`, not `SignRadKitAssembly`.

## Integration harness year
- **Date / task:** TASK-089
- **Rule now:** moved to `integration-testing.md` § Ribbon / dispatch / availability tests (last bullet).
- **Why:** the ricaun adapter launches the Revit matching the test assembly's `RevitAPI` AssemblyRef,
  which follows the configuration's pin; the smoke test derives `2000 + major` (verified for both
  package lines). `sample.rvt` is 2026-format, so R25 runs Ignore document-dependent tests.
- **Evidence:** `RevitSmokeTests`.
- **Rejected:** a `"2026"` literal.
- **Superseded entries:** —

## Hosted CI
- **Date / task:** QC-13 · TASK-090
- **Rule now:** `build.md` § Hosted CI.
- **Why:** per-year matrix job (locked restore with `/p:RevitYear={year}`, `Release R25`/`R26` build,
  headless suite, SDK pack validation, sample-module restore/build) + `bundle` job + `dotnet format
  --verify-no-changes` job, all on `windows-latest` with no Revit. The in-Revit tier needs signing
  (TASK-046) and then a self-hosted or Revit-provisioned runner — a separate decision;
  CONTRIBUTING.md states this. The README badge points at `primeBeri/radkit-revit`, though other
  docs then named a different owner.
- **Evidence:** `.github/workflows/ci.yml`; `git remote -v` = `primeBeri/radkit-revit` (2026-11-08).
- **Rejected:** —
- **Superseded entries:** —

## NuGet packaging · year-first, centrally derived
- **Date / task:** MV-10 · TASK-034
- **Rule now:** `build.md` § NuGet packaging.
- **Why:** `PackageVersion = $(RevitYear).$(Version)` (→ `2026.0.9.0`, normalised to `2026.0.9`).
  With the pack PropertyGroup above the RevitYear derivation, `PackageVersion` became `.0.9.0` and pack
  failed (hit during TASK-034). SDK.Testing's ProjectReference to the SDK becomes a package dependency
  at the same version automatically. CI packs both years as validation on every push. Trusted
  Publishing: `NuGet/login@v1` exchanges the job's OIDC token (`id-token: write`) for a 1-hour
  single-use API key; requires a nuget.org policy (owner `primeBeri`, repo `radkit-revit`, workflow
  `release.yml`) and the `NUGET_USER` secret. `pack-sdk.ps1 -Publish` uses `--skip-duplicate`.
- **Evidence:** verified consumption (TASK-034): an out-of-repo module referenced `RadKit.Revit.SDK` +
  its own `Nice3point.Revit.Api.*` pins; its test project referenced `RadKit.Revit.SDK.Testing` and ran
  `FakeRadKitLogger`-style fakes headless.
- **Rejected:** long-lived NuGet API-key secret.
- **Superseded entries:** —

## Module build plumbing in the SDK package
- **Date / task:** PY-02 · TASK-084
- **Rule now:** `build.md` § Module build plumbing.
- **Why:** an unconditional deploy target would copy test assemblies into Modules (test projects
  reference the SDK package). Package `build/` props exist only after the first restore
  (chicken-and-egg), which plus the non-transitivity rule is why modules declare their own Nice3point
  refs and targets only validate (RADKIT000–003). `GenerateRadKitSdkYearProps` runs BeforeTargets
  `_GetPackageFiles`. The target was named `RadKitDeployModule` rather than `DeployModule` because
  package targets import after the project body, so a same-named target in a migrating csproj would be
  silently overridden.
- **Evidence:** deploy output hashed before/after with a `RadKitModulesDir` override, both years;
  out-of-repo build against a locally packed SDK with a unique prerelease version and isolated
  `NUGET_PACKAGES`.
- **Rejected:** injecting PackageReferences from package props.
- **Superseded entries:** —

## ApplicationPlugins bundle
- **Date / task:** MV-09 · TASK-093; Bootstrap check added by TASK-095
- **Rule now:** `build.md` § ApplicationPlugins bundle.
- **Why:** `tools/pack-bundle.ps1` builds both years into `artifacts/bundle/RADkit.bundle/`
  (`PackageContents.xml` + `Contents/{year}/`), zipped as `RADkit.bundle-{version}.zip`; CI's `bundle`
  job uploads it. Install docs: `docs/installation.md`. The `RevitAPI` major check is the PEReader trick
  enforced at packaging time so year cross-contamination can't ship. A bundle without
  `RadKit.Revit.Bootstrap.dll` does not load at all.
- **Evidence:** the bundle validation found the Wpf.Ui bug: the old `ExcludeAssets="runtime"
  Private="false"` on WPF-UI meant `Wpf.Ui.dll` never reached any build output; dev machines worked only
  off stale pre-flag copies in `Addins\{year}` and a fresh install crashed on the first WPF-UI control.
  Modules resolve Wpf.Ui from the Default ALC (`DelegateToDefaultPrefixes`), which probes beside
  Core.dll.
- **Rejected:** excluding Wpf.Ui runtime assets.
- **Superseded entries:** —

## Authenticode signing · opt-in
- **Date / task:** MV-07 · TASK-046; carrier change 2026-07-04
- **Rule now:** `build.md` § Authenticode signing.
- **Why:** TreatWarningsAsErrors is compiler-scoped; the MSBuild `Warning` task passes (same as the
  existing DeployAddin warning), and an unsigned release is a mistake worth surfacing.
  `sign-radkit.ps1` uses `Set-AuthenticodeSignature`, SHA256, DigiCert timestamp by default,
  `-AllowUntrusted` for self-signed test certs — one seam to swap for signtool / Azure Trusted Signing.
- **Evidence:** see "Signing config carrier" below; testing history "Unattended runs".
- **Rejected:** inlining signing into MSBuild; Windows-SDK signtool dependency.
- **Superseded entries:** the old line "a self-signed cert does NOT suppress Revit's prompt — that
  needs a trusted chain" conflicted with testing.md's 2026-07-04 verification (a self-signed cert
  trusted in CurrentUser Root + TrustedPublisher ran the suite 11/11 unattended). Reconciled: a
  self-signed cert suppresses the prompt only where it is locally trusted.

## Signing config carrier · radkit.signing.local.props
- **Date / task:** TASK-046 follow-up, 2026-07-04
- **Rule now:** `build.md` § Authenticode signing.
- **Why:** originally user-level environment variables, which failed in practice: they only reach
  processes started after they were set, so an already-open IDE/terminal rebuilt Core unsigned and
  redeployed it — resurrecting the prompt and silently undoing the signed state. The props file
  (holding `RadKitSigningThumbprint` + `RadKitTimestampUrl=none`, mapped to `-NoTimestamp`) works in
  every shell.
- **Evidence:** hit on the dev machine 2026-07-04.
- **Rejected:** user-level env vars.
- **Superseded entries:** —

## Byte-identical deploy proof at one commit · package-consumer build
- **Date / task:** TASK-126, 2026-12-08
- **Rule now:** `build.md` § module plumbing, "Changing these files".
- **Why:** a before/after hash taken an hour apart differed in every module DLL and PDB (PDB +4 bytes)
  although the targets change did not alter module output: each build stamps HEAD's SHA into
  `AssemblyInformationalVersion` (`0.9.1+<sha>`), so any commit in between changes the bytes. The first
  "identical" result only held because nothing had been committed yet. Swapping master's targets and
  package pins into the same tree and building gave the branch's exact bytes, on both years.
  Separately, Pass 1 found that turning on `CopyLocalLockFileAssemblies` made RADKIT005 fail every
  external module referencing the SDK *package*: the in-repo modules and fixtures reference the SDK by
  `ProjectReference` with `Private=false`, which never becomes copy-local, so no in-repo build could show it.
- **Evidence:** `ProductVersion` of AlphaModule.dll from three builds carried three SHAs; the reviewer's
  scratch package consumer reproduced RADKIT005 on `RadKit.Revit.SDK.dll`.
- **Rejected:** comparing against a baseline captured before the first commit.
- **Superseded entries:** —

## One TFM, net10, for every year · the Bootstrap the exception (2026-12-08)
- **Date / task:** TASK-155 · decision-023 (TASK-109's spike)
- **Rule now:** `build.md` § SDK is pinned; the TFM is not the SDK, and § Per-year matrix.
- **Why:** Nice3point's 2027 packages ship only `net10.0-windows`, and Revit 2025.5+, 2026.5+ and 2027 all
  run add-ins on .NET 10, so one TFM still serves every year; the year stays a configuration axis
  (`R27` joins `R25`/`R26`). The Bootstrap stays `net8.0-windows` on 2025/2026 because it is the one file
  self-update never replaces, and on a host below the floor it must still load to say so (TASK-165).
  The old rule ("every project stays net8; don't raise the TFM to follow the SDK") was right for two
  years on .NET 8 and is replaced, not annotated.
- **Evidence:** 0 warnings on R25/R26/R27 with no source change; AssemblyRefs read from the built
  output (Core/SDK `System.Runtime` 10 every year; Bootstrap 8 on 2025/2026, 10 on 2027); the headless
  suite on .NET 10 surfaced only test-side assumptions (a "2025 else 2026" year helper, a newer-runtime
  test asset, a tight GC loop).
- **Rejected:** TFM multi-targeting (two TFMs for one year buys nothing; NU1202 forbids net8 on 2027);
  a global `/p:TargetFramework` (restore and project references ignore it: NU1202); a permanent
  net8-built fixture module (a net8 project cannot reference the net10 SDK, so it would mean committed
  binaries; checked once in TASK-155's smoke instead).
- **Superseded entries:** Per-year matrix's "one `net8.0-windows` TFM".

## 2026-12-09: split into build.md and build-release.md (TASK-209)

- build.md had grown to 9.8 KB against the ~8 KB budget. Following CLAUDE.md's "split by `paths:`", the release side
  (NuGet packaging, the module build plumbing the SDK ships, the bundle, signing) moved verbatim to build-release.md,
  scoped to the pack/sign scripts, release.yml, the SDK's build/ folder, Directory.Build.props and the Core/SDK
  csproj. build.md keeps the per-year matrix, lockfiles and CI. This history file covers both.
- Added at the same time, under CI: raise tools/ci/test-count-floor.psd1 when a PR adds tests (TASK-152), because the
  gate passes without it.

## CI on a self-hosted runner (TASK-254, 2026-12-09)

GitHub stopped starting Actions jobs: December's CI had used about 2,620 billed minutes. That was 1,306 Windows
job-minutes, counted double on a private repository, against the Free plan's 2,000. The owner works alone at one
desktop and chose a self-hosted runner there over raising the spending limit.
- **Runner selection:** every job reads `runs-on` from the repository variable `CI_RUNS_ON`. Unset means
  `windows-latest`, so the fresh public seed (TASK-148) uses free hosted runners and never this machine.
- **Isolation:** the runner is a `NETWORK SERVICE` service. Its profile is separate, so the Core deploy
  (`Addins\{year}`) and the module deploy (`%APPDATA%\RadKit`) cannot reach the owner's Revit, which they would as
  the owner's account. The throwaway `%APPDATA%` step is the second guard, in case the service account ever changes.
- **The secret scan** moved from Ubuntu to Windows so it can run here. It uses Git Bash, put first on the PATH,
  because `C:\Windows\System32\bash.exe` (WSL) comes first otherwise. It uses the windows_x64 zip; its SHA-256 came
  from the release's `checksums.txt`, whose linux_x64 line matched the hash pinned before. The fixtures pass under
  Git Bash, and its CRLF checkout of `check.sh` is harmless.
- **Concurrency:** `cancel-in-progress` was already on, keyed by ref.
