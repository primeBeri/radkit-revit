---
paths:
  - "tools/pack-*.ps1"
  - "tools/sign-radkit.ps1"
  - ".github/workflows/release.yml"
  - "src/RadKit.Revit.SDK/build/**"
  - "src/RadKit.Revit.SDK.Testing/build/**"
  - "src/modules/Directory.Build.*"
  - "Directory.Build.props"
  - "radkit.signing.local.props"
  - "**/RadKit.Revit.Core.csproj"
  - "**/RadKit.Revit.SDK*.csproj"
---

# Release build rules — RadKit

SDK packaging, the module build plumbing the SDK package ships, the ApplicationPlugins bundle and Authenticode
signing. Split from [`build.md`](build.md) (the per-year matrix, lockfiles and CI), which also loads for most of
these files. Rationale: `.claude/history/rules/build.md`.

## NuGet packaging (SDK, SDK.Testing, Templates)

- Only `RadKit.Revit.SDK`, `RadKit.Revit.SDK.Testing` and `RadKit.Revit.Templates` pack (`IsPackable=true` opt-in;
  default `false`). `PackageVersion = $(RevitYear).$(Version)` — see `docs/conventions/versioning.md` — except the
  templates: one package, plain `$(Version)`, packed once by `pack-sdk.ps1` after the years (`templates.md`).
- **Keep the pack `PropertyGroup` in `Directory.Build.props` BELOW the `RevitYear` derivation** —
  properties evaluate top-down; above it `PackageVersion` becomes `.0.9.0` and pack fails.
- Revit API references stay out of the package dependency list (`PrivateAssets="all"`); consumers
  declare their own `Nice3point.Revit.Api.*` pins.
- Pack with `tools/pack-sdk.ps1` (per-year locked restore + pack).
- **Never pack a local or spike feed under a published version number**: the global cache keeps the first copy it
  sees, so it then shadows nuget.org's for every restore. Use a distinct prerelease (`-p:Version=0.9.2-local.1`)
  and a private `NUGET_PACKAGES` folder.
- Release only through `release.yml` (TASK-128): dispatched from master, `publish` off is a dry run. Keep its
  order: guard (`tools/ci/Get-ReleaseInfo.ps1`, self-tested in `Test-CiGuards.ps1`) → the whole of `ci.yml`
  (`workflow_call`) → pack → tag + GitHub release → NuGet **last** (its versions are immutable). Keep the tag's
  creation in `gh release create` at the checked SHA, never earlier. A publish runs only from the public repository
  (decision-021) and only after `Test-PackagesUnpublished.ps1` finds none of its packages on nuget.org.
- In this private repository `release.yml` stays disabled (`gh workflow disable`): a dispatch runs the file on the
  chosen ref, and older branches carry an unguarded one. Enable it only for a dry run on master, then disable it.
- NuGet uses **Trusted Publishing** (OIDC via `NuGet/login`, `NUGET_USER` secret; the policy names the file
  `release.yml`) — never add a long-lived NuGet API-key secret. Log in just before the push (the key lives one
  hour). `pack-sdk.ps1 -Publish` (`NUGET_API_KEY` env var) is the CLI fallback.

## Module build plumbing ships in the SDK package

`src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.props/.targets` own module deploy + validation (author doc:
`docs/conventions/module-csproj.md`); in-repo modules import them via `src/modules/Directory.Build.*`.

- **Opt-in only (`RadKitModule=true`)** — headless test projects reference the SDK package too; an
  unconditional deploy would copy test assemblies into Modules.
- **Never inject `PackageReference`s from these files**: package `build/` props exist only after the
  first restore, so a fresh clone's first build would compile without them. Modules declare their own
  Nice3point refs; the targets only validate (RADKIT000–005, 008–011, 013; 004 is a warning, and 011 is one for a NuGet package's file).
- Pack bakes the year and version into `build/RadKit.Revit.SDK.Year.props` (`$(RadKitSdkRevitYear)`,
  `$(_RadKitSdkPackageVersion)` for RADKIT004), and SDK.Testing's year into `build/RadKit.Revit.SDK.Testing.props`
  (RADKIT012). In-repo the root `$(RevitYear)` wins; `src/modules/Directory.Build.props` sets the version from the root
  `Version`. Never name it `RadKitSdkVersion`: generated repositories set that for their package pin.
- `src/modules/Directory.Build.props` must chain the root one (`GetPathOfFileAbove`) — a nested
  Directory.Build.props stops the upward search and silently drops RevitYear, per-year obj/lockfile
  and Version.
- Keep the target named `RadKitDeployModule` (frozen, `compatibility.md`): the later definition of a target wins, so
  a same-named one in a consuming csproj is silently replaced by the package's, and one in `Directory.Build.targets` replaces it.
- **Changing these files:** prove deploy output byte-identical at ONE commit, every year (SourceLink
  stamps HEAD's SHA into every DLL): swap master's files in, hash a `RadKitModulesDir` build, swap back.
  Also run `tools/ci/Test-ConsumerModule.ps1` per year: a *PackageReference* consumer (in-repo modules hide
  copy-local) that CI runs and the standard verification does not.
- **A pack never ships the build machine's paths** (TASK-280): pack-only deterministic source paths plus a project- and obj-folder
  `PathMap` (no git, no source root), set in the targets because `RadKitPackModule` may come from the csproj;
  `RadKitPack`'s children build `--no-incremental -p:ContinuousIntegrationBuild=true` (a global, so helper projects
  get it too); double `,`/`=` in a `PathMap` key (CS8101); RADKIT011 scans the payload as text, and
  `tools/ci/MachinePaths.ps1` reads PDB documents exactly (a portable PDB stores them split).
- **A path an `<Exec>` hands to a child build goes in `EnvironmentVariables`** (`[MSBuild]::Escape`d), never a
  `-p:` argument: `-p:` splits on `,` `;` and Exec's cmd on `&` `^` `%`, quoted or not (`Test-ModulePack.ps1`'s odd folder).

## ApplicationPlugins bundle (release artefact) — `tools/pack-bundle.ps1`

- **Never regenerate the ProductCode/UpgradeCode GUIDs** in the script — they are the bundle's stable
  identity across upgrades.
- Build it with `-p:ContinuousIntegrationBuild=true --no-incremental`, and keep the machine-path checks: RAD·kit DLLs'
  PDB paths mapped (`/_/`), no file holding the repository folder or the user profile (TASK-280).
- Keep the per-year payload validation: required files (incl. `Wpf.Ui.dll`,
  `RadKit.Revit.Bootstrap.dll` and the owned-file manifest, which must list exactly the payload), no host assemblies, every DLL's RevitAPI ref in the year and ≤ its floor, the Bootstrap's runtime,
  and LICENSE + THIRD-PARTY-NOTICES.txt at the root naming every third-party DLL.
- **Wpf.Ui must deploy with Core** — keep it a plain `PackageReference`; never re-add
  `ExcludeAssets="runtime"`/`Private="false"`: modules resolve Wpf.Ui from the Default ALC beside
  Core.dll, and without it a fresh install crashes on the first WPF-UI control.
- Dev-loop trap: an installed bundle **plus** the `Addins\{year}` deploy = two manifests with the same
  ClientId. Remove one before launching Revit (`docs/installation.md`).

## Authenticode signing — opt-in, never required locally

- `SignRadKitAssembly` (Core) signs `$(TargetPath)` after Build and **before**
  `GenerateAddinManifest`/`DeployAddin` (the deployed copy must be the signed one). Configure with
  `RadKitSigningThumbprint` (cert store) or `RadKitSigningCertPath` (PFX).
- **PFX password only via the `RADKIT_SIGN_PFX_PASSWORD` env var** — never a command-line property (it
  leaks into build logs).
- **Persistent local config goes in git-ignored `radkit.signing.local.props`** (repo root, imported by
  `Directory.Build.props`; `RadKitTimestampUrl=none` skips the per-build network call) — never
  user-level env vars: an already-open IDE/terminal doesn't see them, rebuilds unsigned and resurrects
  the Revit trust prompt. Explicit `/p:`/env values override the file.
- Unconfigured: Debug silent, `Release*` emits one MSBuild Warning (not escalated by
  TreatWarningsAsErrors) — keep it.
- Keep signing in `tools/sign-radkit.ps1` (`Set-AuthenticodeSignature`); don't inline it into MSBuild.
- A self-signed cert proves the plumbing but suppresses Revit's unverified-publisher prompt only when
  trusted locally (CurrentUser Root + TrustedPublisher); public releases need a real cert.
