# 05 — Module template and AGENTS.md

Date: 2026-12-06 · Audited commit: 28d7a08 (master) · Status: audit finding, proposals only

**Method.** A read-only audit. The step-1 scaffolding map was re-verified line by line against the files at
`28d7a08`: the SDK build plumbing, the root and in-repo module props, both sample modules, the author docs,
`.claude/rules/`, both test harnesses, `tools/`, the CI and release workflows, the update-side zip contract
(`UpdateStaging.cs`, `UpdateAssetName.cs`, the update-sources decision record) and the sibling repository
`radkit-module-pyrevit-tools` (local only; HEAD `f6ed32f` on `fix/task-130-140-wipe-constraints`; `master` is
`0329261`, 2026-06-19). Backlog items were read through the CLI (TASK-035, 085, 086, 087, 105, 109, 110, 113,
121, 125, 126, 128, 129, 131; milestone list). Three external facts were checked against their documentation:
the .NET template engine (`sourceName`, `guids`, the `guid` and `casing` generators, `PackageType Template`),
xUnit.net v3 on Microsoft.Testing.Platform (VSTest-style `--filter` since 4.0.0) and Claude Code's handling of
`AGENTS.md` and `@path` imports. Every command, property, target, diagnostic code, path and asset-name rule in
the two AGENTS.md drafts is taken from a repo file or marked "(proposed - needs …)". Each claim was then
challenged (appendix): refuted claims were removed, and runtime effects that could not be observed are
labelled "inferred" or "unverified". An independent adversarial verifier then checked **147 claims**: the
137 drafted claims (C-001–C-137) plus 10 extra findings on unsafe or inaccurate instructions in the AGENTS.md
drafts (EXTRA-1–EXTRA-10). Result: **130 Upheld, 14 Downgraded, 3 Refuted** (all 130 Upheld are drafted
claims; 5 Downgraded and 2 Refuted are drafted claims; the 10 EXTRA items are 9 Downgraded and 1 Refuted).
Every non-Upheld item was re-checked against the repo, the sibling repository or the cited documentation
and corrected in place; the appendix sub-table "Claim verification (147 claims)" lists each one. Nothing was
built or run, and no file other than this one was written.

**Sources and baselines.** `docs/audit/2026-12/00-v1-definition.md` (final input; V1-xx IDs and tags); the
step-1 scaffolding map (re-verified, not copied); the orchestrator's headless run (490/490 per year, 0
warnings, format clean); the pyRevit v7.1.0 capability inventory (P-A07, P-A27, P-H12); the .NET template
engine wiki (<https://github.com/dotnet/templating/wiki/Reference-for-template.json>,
<https://github.com/dotnet/templating/wiki/Available-Symbols-Generators>,
<https://github.com/dotnet/templating/wiki/Available-templates-for-dotnet-new>); xUnit.net
(<https://xunit.net/releases/v3/4.0.0>, <https://xunit.net/docs/getting-started/v3/microsoft-testing-platform>);
Claude Code memory documentation (<https://code.claude.com/docs/en/memory>, sections "AGENTS.md" and
"Import additional files").

## Summary

- **The build plumbing is the strongest part and needs no redesign.** A module csproj is `RadKitModule=true`
  plus three package references (sibling `PyRevit.Modules.Tools.Project.csproj:6-11`). The SDK package checks
  the year (RADKIT000–003, `RadKit.Revit.SDK.targets:27-53`) and deploys per year with no Revit install
  (TASK-121 AC#2–3).
- **Everything around it is assembled by hand.** There is no template (TASK-035, To Do and unblocked), no
  packaging (V1-18), no in-Revit harness a module repo can reuse, and no author AGENTS.md (V1-22). The runtime
  rules authors must obey live in path-scoped `.claude/rules/` files that never reach a module repository. The
  10-minute target (V1-21) was not measured, but the 13-step journey in §1.2 shows it is out of reach without a
  template.
- **Recommendation: a `dotnet new` template package** (proposed name `RadKit.Revit.Templates`), versioned with
  the SDK and instantiated and built in RAD·kit's own CI, rather than a GitHub template repository. Only the
  template engine can give every new module a fresh GUID and keep the namespace, DLL, `assembly`, `entry-type`
  and `id` consistent. Without it, a copied GUID is not detected when modules are scanned (`ModuleLoader.cs:101-111`;
  runtime effect unverified, G-20) and naming deviations are never reported (`module-naming.md:151`); only an
  `assembly` that differs from the DLL file name, or a wrong `entry-type`, fails, as Error when Revit loads
  the module.
- **Four platform gaps block the template's own acceptance test, so they are Must-v1:** a packaging target
  (V1-18), private-dependency deploy (TASK-126, V1-18), an in-Revit harness module repos can reuse plus a
  2025-format sample model (TASK-035 AC#2 widened, TASK-110; V1-21), and freezing the resulting MSBuild
  surface (V1-27). RADKIT004 is Should-v1 (06 N-42, from 02 G-18; V1-25). The other build-time manifest checks and
  IconHelper as a .NET tool serve no V1 criterion, so they are Post-v1 unless the owner widens V1-25 (§2.5).
- **§3 is a module AGENTS.md ready to ship in the template.** It covers all 28 gotchas catalogued in §1.3
  (the V1-22 checklist review).
- **§4 is a RAD·kit AGENTS.md.** Claude Code reads only `CLAUDE.md` when both files exist, so `CLAUDE.md`
  should start with `@AGENTS.md` and keep only Claude-specific content. The same change must update
  `backlog/config.yml:5` and three skills that locate the standard verification in "CLAUDE.md, Build & Test
  Commands", and `CONTRIBUTING.md:8` (".NET 8 SDK", against `global.json:3`, which pins 10.0.404) (V1-23).
- **The sibling family is the de facto template, but a poor one to copy today.** It has no remote, CI,
  licence file, lockfiles or icons. Its README contradicts its SDK pin, and its `master` is still the June
  scaffold (TASK-129). Use it as the first dogfood of the template.

## 1. Existing scaffolding

### 1.1 Scaffolding map

| # | Item | Location (verified) | Provides | Gap | Tag / criteria |
|---|---|---|---|---|---|
| S-01 | SDK package build props | `src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.props:5-9,11,15-19`; packed by `RadKit.Revit.SDK.csproj:39-52` (`GenerateRadKitSdkYearProps`) | NuGet auto-imports it into projects that reference the SDK **directly**. It is inert unless `RadKitModule=true`, and it imports the pack-time `RadKit.Revit.SDK.Year.props`, so the package year becomes the module year | Shipped under `build/`, not `buildTransitive/` (`:5-9`): correct for modules, but a template must reference the SDK directly in each module csproj | Works; basis of V1-21 |
| S-02 | SDK package build targets | `RadKit.Revit.SDK.targets:13-17` (knobs), `:22` (MSB3277 demoted), `:23-24` (year), `:27-53` (`RadKitValidateModule`: RADKIT000 `:28-30`, 001 `:35-37`, 002 `:47-49`, 003 `:50-52`), `:59-74` (`RadKitDeployModule`) | Validation before build; deploy after build of the DLL, PDB, `module.huml` and `icons\**` to `%APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName}` (`:62-63,69-72`) | No `module.huml` check at build time; no packaging; private dependencies dropped (TASK-126); copy only, so stale files stay; no RADKIT004 (06 N-42, from 02 G-18); RADKIT002 reads declared versions, not restored assets (`:41-46`) | Must-v1 V1-18; Should-v1 V1-25 |
| S-03 | Per-year SDK packages | `RadKit.Revit.SDK.csproj:21` (AssemblyVersion `{major}.{minor}.0.0`); `docs/conventions/versioning.md:51-56`; TASK-121 notes (2025/2026.0.9.1 of SDK and SDK.Testing listed) | External modules build with no RAD·kit checkout and no Revit install (TASK-121 AC#2) | `RadKit.*` prefix unreserved (V1-26); package URLs point at a private repo (`Directory.Build.props:67-68`; V1-34); no API baseline (TASK-131, V1-27) | Should-v1 V1-26; Must-v1 V1-27, V1-34 |
| S-04 | In-repo module plumbing | `src/modules/Directory.Build.props:2-4,9,12,16-20,23-24`; `src/modules/Directory.Build.targets:4` | Chains the root props, imports the SDK build files directly (a ProjectReference never imports package build assets), sets `RadKitModule`, SDK reference with `Private=false`, Revit references | In-repo only; samples sit outside the sln and are built by an explicit CI step (`ci.yml:66-73`; `.claude/rules/build.md:74`) | — |
| S-05 | AlphaModule sample | `src/modules/AlphaModule/AlphaModule.csproj:1-8`; `module.huml` (every button type); `AlphaModule.cs:23-35` (dual-type startup), `:49-58` (raw `IExternalCommand`), `:83-127` (`RadKitCommandBase`, `RunTransaction`, `WriteElementLink`) | A working reference for every manifest feature | Kitchen-sink fixture, not a teaching sample; no tests; `module.huml:65` hard-codes the 2026 Modules path; icon `warning` (`:36`) has no PNG (`git ls-files` lists only `link_*` and `sync_*`) | Should-v1 V1-41 |
| S-06 | BetaModule sample (WPF) | `BetaModule.csproj:7,13`; `BetaModule.cs:10,33`; `BetaWindow.cs:7-11` | WPF-UI compile-only reference; code-only window and why; static instance cleared in `OnUnload` | `version: "1.0.0a"` (`module.huml:6`) is not SemVer, so the updater skips it (`UpdateChecker.cs:54-58`); icon `link` (`:60`) has no PNG (only `star_*`) | Should-v1 V1-41 |
| S-07 | Module csproj author doc | `docs/conventions/module-csproj.md:9-21,26-44,55-62,64-66,68-90,92-99` | Minimal single-year csproj, what `RadKitModule` gives, the knobs, unpublished-SDK trials | No copyable dual-year `Directory.Build.props`/`Directory.Packages.props` (`:64-66` says "mirror"); no lockfile, WPF-UI/Toolkit, test-project or packaging guidance | Must-v1 V1-40 |
| S-08 | Module naming convention | `docs/conventions/module-naming.md:23-32,112-139` | Naming table; family mono-repo layout | `:19,145` cite `ModuleLoader.cs:356-369` and claim GUID de-duplication, but `LoadModule` is at `ModuleLoader.cs:480` and the scan loads every folder with a `module.huml` (`:101-111`) with no GUID check; `:157` links a repo-internal rule as the manifest schema | Should-v1 V1-41; Must-v1 V1-40 |
| S-09 | Command authoring guide and examples | `docs/conventions/command-authoring.md:11-23`; `src/RadKit.Revit.SDK.Tests/Examples/SampleGreetingLogic.cs:31-51` | Functional core / imperative shell, with a worked core | The examples live in the framework's test project; the guide assumes a module already exists (TASK-085) | Must-v1 V1-40 |
| S-10 | Testing runbooks | `docs/conventions/testing.md:100-108`; `integration-testing.md` | Tier choice; how to run both suites | Revit 2026 only (`testing.md:15,78`; `integration-testing.md:12,42`); the sample test hard-codes `"2026"` (`integration-testing.md:160`), against `.claude/rules/integration-testing.md:89-90`; authors are told only to "mirror" the harness (`testing.md:105-108`) | Should-v1 V1-41 |
| S-11 | Versioning and config docs | `versioning.md:18-25,80-93`; `core-config.md:14,17,18` | The SDK AssemblyVersion pin, the `min-core-version` rule, the gates, `developer-mode`, `sources` | The `min-core-version` rule is not enforced (06 N-42, from 02 G-18); the inner loop is one table row (`core-config.md:18`) | Should-v1 V1-25; Must-v1 V1-40 |
| S-12 | Installation doc | `docs/installation.md:40-47,63-67` | Warns against using the dev deploy and a bundle together | Modules section is stale ("once RV1-F lands", `:67`) and gives no install steps | Must-v1 V1-39, V1-17 |
| S-13 | SDK.Testing fakes | `RadKit.Revit.SDK.Testing.csproj:17,29-35`; tiers in `.claude/rules/testing.md:46-52` | Headless: `FakeRadKitUiService`, `FakeRadKitLogger`, `FakeProgressScope`, `FakeRadKitServiceProvider`. In-Revit only: `FakeOutputChannel`, `FakeRevitCommandContext` | No headless output recorder (`.claude/rules/testing.md:42-44`); the sibling's tests do not use the package | — |
| S-14 | In-Revit harness | `RadKit.Revit.SDK.IntegrationTests.csproj:14,32-33,37-39,46,65-75,88-92`; nested `global.json:7-9`; `integration.runsettings:24`; `Directory.Packages.props:43-46` | ricaun.RevitTest 1.11.1, NUnit exactly 3.13.3, VSTest via nested `global.json`, `/viewer` via runsettings, `NUnit.Open`/`Close`/`Language` | Internal to the framework (Core `ProjectReference` and `InternalsVisibleTo`, `csproj:42-46`); not packaged; `sample.rvt` is 2026-format (`.claude/rules/integration-testing.md:88-89`; TASK-110); unsigned prompt each run (V1-04); stale comment says `/viewer` comes from the script (`csproj:80-83`) | Must-v1 V1-21, V1-29 |
| S-15 | IconHelper CLI | `tools/RadKit.Revit.IconHelper/Program.cs:4-45`; `IconGenerator.cs:14-20`; `RadKit.Revit.IconHelper.csproj:1-15` | `generate <names>` or `--manifest module.huml`, `--output`, `--force`; writes 16/32 × D/L PNGs | No `PackAsTool`; not packed (`tools/pack-sdk.ps1:25-28`); not wired into the build | Post-v1 (P-07; serves no criterion unless the owner widens V1-25) |
| S-16 | Packaging and run scripts | `pack-sdk.ps1:25-39`; `pack-bundle.ps1:42-48,89-107,111`; `run-tests.ps1:6`; `run-integration-tests.ps1:22` | SDK and Testing packs per year; Core bundle with Core RevitAPI-major check | No module packer; scripts hard-code framework project paths | Must-v1 V1-18 |
| S-17 | CI and release workflows | `.github/workflows/ci.yml:66-73`; `release.yml:9-45` | Sample modules compile under locked restore for both years; NuGet publish via Trusted Publishing | No module CI or release template; no GitHub release or zips (TASK-128) | Must-v1 V1-33 |
| S-18 | Update-side zip contract | `UpdateStaging.cs:129,306-308` (GUID), `:320-335` (content root), `:337-369` (manifest and assembly), `:477-481` (fresh install named by id); `UpdateAssetName.cs:21-60`; `docs/decisions/2026-07-05-update-sources-model.md:56-62,96-102` | The rules a packager must satisfy | Nothing produces the zips; the rule exists only in code and a decision record | Must-v1 V1-18 |
| S-19 | Repo rules and skills | `.claude/rules/huml.md:36-87`; `wpf.md:57-60`; `loader.md:52-61`; `testing.md:24-88`; `commands.md:53`; `.claude/skills/revit-manual-test-checklist/SKILL.md:25,44-45` | The de facto manifest reference and runtime rules | Path-scoped and repo-only; the checklist's step 6 says "In a DEBUG build", but hot reload depends on `developer-mode` (`App.cs:186`) | Must-v1 V1-22 |
| S-20 | Sibling family `radkit-module-pyrevit-tools` | `Directory.Build.props:12-20`; `Directory.Packages.props:5,8,17-24`; `global.json:3,8`; `PyRevit.Modules.Tools.Project.csproj:6-11`; `PyRevit.Modules.Tools.Project.Tests.csproj:11-19`; `README.md:14,25,50-59` | The only external consumer: per-year configurations, SDK pinned `$(RevitYear).$(RadKitSdkVersion)`, a headless test of a Revit-free core | No remote (`git remote -v` empty), no CI (no `.github/`), no `LICENSE` although `README.md:14` links one, no lockfiles (TASK-129); `icons/` is empty; `README.md:25` says ".NET 8 SDK" against `global.json:3` (10.0.404); `master` is `0329261` (2026-06-19) | Should-v1 V1-16 |

### 1.2 The author journey today

Reconstructed from repository evidence; not timed.

| Step | What the author does today | Friction | Evidence | Criteria |
|---|---|---|---|---|
| 0 | Install the pinned .NET SDK, Revit 2025/2026 and RAD·kit | No GitHub release and a private repo, so RAD·kit comes from a hand-built bundle or a source build. The two must not coexist. The first load needs "Always Load" | `global.json:3`; 00 V1-34; `installation.md:23-24,40-47` | V1-34, V1-04 |
| 1 | Create the repository | No template. For both years, hand-copy the per-year `Directory.Build.props` and `Directory.Packages.props` from RAD·kit or the sibling; lockfiles are easy to forget (the sibling has none). pyRevit offers a shipped scaffolding UI (P-A27) | TASK-035; `module-csproj.md:64-66`; sibling `Directory.Build.props:12-20`; TASK-129 | V1-21 |
| 2 | Write `module.huml` | Fresh GUID, `id`, `assembly`, `entry-type`, `min-core-version` ≥ SDK major.minor, all by hand. No author-facing manifest reference; nothing checks the manifest at build time | `versioning.md:84-87`; `.claude/rules/huml.md:42-87`; `RadKit.Revit.SDK.targets:27-53` | V1-40, V1-25 |
| 3 | Write the entry class and a command | Dual-type `OnRevitStartup`; unload hygiene; code-only windows, a rule found only in `CONTRIBUTING.md:78-79` and repo rules | `IRadKitModule.cs:18-36`; `.claude/rules/loader.md:52-54`; `wpf.md:57-60` | V1-40 |
| 4 | Make icons | IconHelper needs a RAD·kit clone; a missing file silently shows the placeholder, with no log line | `pack-sdk.ps1:25-28`; `IconResolver.cs:95-113` | — (P-07, Post-v1) |
| 5 | Build per year | Works: RADKIT000–003 and deploy | `RadKit.Revit.SDK.targets:27-74`; TASK-121 AC#2–3 | — |
| 6 | First run in Revit | Manifest, entry-type or gate mistakes appear only here, as Error. The dev watcher and the per-module reload skip Error modules, so recovery is RAD·kit › **Reload Modules** (unloads every module, rescans and reloads all of them) or a restart; an Error from a timed-out unload ("restart Revit") needs a restart | TASK-105; `ModuleLoader.cs:143-200`; `App.cs:386-391`; `.claude/rules/loader.md:52-54` | V1-49 |
| 7 | Inner loop | `developer-mode` is `false` by default and the watcher exists only when it is on at startup; no author doc. Any non-default `modules-directory` makes Core scan and watch a different folder from the deploy target: a year literal breaks the other year, a custom folder breaks both. pyRevit's invoke buttons re-read the DLL on each click with no reload step (P-A07) | `ConfigLoader.cs:122`; `App.cs:176-178,182-197`; `RadKit.Revit.SDK.targets:15,62`; 00 V1-03 | V1-24, V1-49 |
| 8 | Headless tests | No test project to copy. Building the test project also builds, and so deploys, the module (inferred from `AfterTargets="Build"`; not run) | sibling `PyRevit.Modules.Tools.Project.Tests.csproj:19`; `RadKit.Revit.SDK.targets:59` | V1-21 |
| 9 | In-Revit tests | Rebuild the ricaun harness by hand (NUnit 3.13.3, nested VSTest `global.json`, runsettings, metadata); no 2025 model; nobody has done this outside RAD·kit | `testing.md:105-108`; S-14 | V1-21, V1-29 |
| 10 | Package | No tool: zip by hand to `{id}-{version}-revit{year}.zip`, one root or one leading folder; private NuGet dependencies are lost. No check was found that the version in the asset name matches `module.huml` | `UpdateStaging.cs:320-369`; decision record `:56-62`; TASK-126 | V1-18 |
| 11 | Release | No module CI or release workflow; GitHub prereleases are ignored | decision record `:100-102` | V1-16, V1-33 |
| 12 | Users install | Add a `sources` entry by hand; first install is a hand-copy into the Modules folder, because only installed modules are offered updates | `core-config.md:17`; `installation.md:63-67`; `UpdateChecker.cs:16-21` | V1-17 |

### 1.3 Gotcha catalogue (the V1-22 checklist)

Each item is covered by the module AGENTS.md draft in §3.

| ID | Gotcha | Why | Evidence |
|---|---|---|---|
| G-01 | Revit assemblies cannot load in the headless test process, not even `new ElementId(1L)` or `TransactionStatus` | Native dependency closure | `.claude/rules/testing.md:24-32` |
| G-02 | A type outside the SDK assembly that names a Revit type in any member cannot be constructed headless; `FakeOutputChannel` and `FakeRevitCommandContext` are in-Revit only | The CLR resolves member signatures at type load | `.claude/rules/testing.md:34-52` |
| G-03 | Never ship SDK, Revit or WPF-UI assemblies in a module folder | They would load into the module's ALC and break type identity | `RadKit.Revit.SDK.targets:55-58,69-72`; `src/modules/Directory.Build.props:16-20`; `BetaModule.csproj:13` |
| G-04 | Assemblies named `RadKit.Revit.SDK*`, `RevitAPI*`, `AdWindows`, `Nice3point.Revit*`, `Wpf.Ui*`, WPF, `System.*`, `Microsoft.*`, `netstandard`, `mscorlib` always resolve from the Default ALC | Prefix delegation; a private copy in the module folder is never used (`Load` returns null for these names before the module-local resolver runs). They come from the Default ALC: the .NET runtime Revit hosts plus the assemblies Revit and Core load. Core ships Toolkit, Extensions and WPF-UI, so compile against those versions or lower (inferred by the same mechanism as the SDK rule). Consequence: a private NuGet dependency in these namespaces that the host does not already load (for example a `Microsoft.Extensions.*` package or a newer `System.Text.Json`) cannot load from the module folder (inferred, not run); TASK-126's planned System/Microsoft exclusion would bake this in | `ModuleLoadContext.cs:16-24,43-51`; TASK-126; `RadKit.Revit.Core.csproj:60-62`; `Directory.Packages.props:19-20,26-27,39` |
| G-05 | Declare `Nice3point.Revit.Api.RevitAPI`/`RevitAPIUI` yourself with `ExcludeAssets="runtime" PrivateAssets="all"` | The SDK does not flow them (RADKIT001); package build files must never inject references | `RadKit.Revit.SDK.targets:35-37`; `.claude/rules/build.md:101` |
| G-06 | The SDK package year is the module year | RADKIT003; versions are `{year}.{RadKit version}` | `RadKit.Revit.SDK.targets:50-52`; `versioning.md:55`; sibling `Directory.Packages.props:8` |
| G-07 | A per-year `obj` is mandatory | Otherwise the last-restored year silently wins; RADKIT002 cannot see it | `Directory.Build.props:45-50`; `.claude/rules/build.md:43-45`; `RadKit.Revit.SDK.targets:41-46` |
| G-08 | Commit both years' lockfiles; regenerate both after any package change | Locked restore in CI fails otherwise | `Directory.Build.props:44`; `.claude/rules/build.md:40-42` |
| G-09 | A nested `Directory.Build.props` must chain its parent | It stops MSBuild's upward search | `src/modules/Directory.Build.props:2-4`; `.claude/rules/build.md:107` |
| G-10 | `min-core-version` must be at least the SDK package's major.minor | The Default ALC refuses a higher SDK reference; unenforced | `versioning.md:18-25,84-87`; `RadKit.Revit.SDK.csproj:21`; 06 N-42 (02 G-18), split from TASK-125 |
| G-11 | `OnRevitStartup` receives `UIControlledApplication` at startup and `UIApplication` on reload | Hard casts fail on one path | `IRadKitModule.cs:18-36`; `AlphaModule.cs:23-35` |
| G-12 | `OnUnload` must release every event subscription, static and window | Anything holding a module type pins the ALC; a missed unload ends in Error | `.claude/rules/loader.md:52-54`; `BetaModule.cs:10,33`; `AlphaModule.cs:19,41` |
| G-13 | Module windows are code-only | Pack URIs break in a collectible ALC | `.claude/rules/wpf.md:57-60`; `BetaWindow.cs:7-11` |
| G-14 | Hot reload is off by default and needs a restart after enabling | `developer-mode: false`; watcher created only at startup | `ConfigLoader.cs:122`; `App.cs:182-197` |
| G-15 | Every module build deploys into the live per-user Modules folder | `AfterTargets="Build"`; use `RadKitDeployModule=false` or `RadKitModulesDir` | `RadKit.Revit.SDK.targets:15-16,59-63` |
| G-16 | The deploy ignores `config.huml`; any non-default `modules-directory` breaks the loop (a legacy year literal breaks the other year; a custom folder breaks both) unless `RadKitModulesDir` is set to match | Deploy targets `%APPDATA%\RadKit\Revit\{year}\Modules` unless `RadKitModulesDir` is passed; Core scans the configured folder | `RadKit.Revit.SDK.targets:15,62`; `App.cs:176-178`; 00 V1-03 |
| G-17 | A missing icon silently gives the placeholder | Only a failed load of an existing file logs; names are `{name}_{16|32}_{D|L}.png`, lower case | `IconResolver.cs:95-113` |
| G-18 | `version` must be SemVer | The updater skips the module with only a note | `UpdateChecker.cs:54-58`; `versioning.md:80-81` |
| G-19 | Zip layout and asset name: `module.huml` and the assembly at the root or in one leading folder; `{id}-{version}-revit{year}.zip` with the manifest `id`; prereleases ignored | Otherwise "module.huml is missing" or the asset is skipped | `UpdateStaging.cs:320-369`; `UpdateAssetName.cs:21-60`; decision record `:56-62,100-102` |
| G-20 | Dev deploy names the folder by `AssemblyName`; a fresh install names it by `id`; the scan loads every folder, with no GUID de-duplication | Two folders can carry one GUID (runtime effect unverified) | `RadKit.Revit.SDK.targets:63`; `UpdateStaging.cs:477-481`; `ModuleLoader.cs:101-111,607-612` |
| G-21 | Manifest pitfalls: kebab-case keys, quoted GUID, unique button names per panel, misspelt `type` fatal, `stack` takes 2–3, `availability` defaults to `document-open` | Silent non-mapping or a failed module | `.claude/rules/huml.md:36-80` |
| G-22 | Proxy-slot pools are a global ceiling: 256 command, 64 link, 256 availability | Command or link overflow gives a disabled placeholder; availability overflow falls back to the default | `.claude/rules/commands.md:53-60` |
| G-23 | A 2026 build copied into the 2025 Modules folder lands in Error (when it references RevitAPI; a module with no RevitAPI reference is not checked) | RevitAPI-major gate | `versioning.md:91-93` |
| G-24 | In-Revit harness: NUnit exactly 3.13.3; nested VSTest `global.json` and run from that folder; `/viewer` via runsettings; `NUnit.Open=true`; read-only tests; the publisher prompt when the RAD·kit add-in in use (Bootstrap/Core) is unsigned, not the module | Each breaks the run silently or with a timeout | `.claude/rules/integration-testing.md:14-47`; `.claude/rules/build.md:66-69`; `run-integration-tests.ps1:16-20,26-33` |
| G-25 | Trial builds against an unpublished SDK need a never-published version, an isolated `NUGET_PACKAGES` and sources in a config file | Cache shadowing; `--source` mangled the URL (NU1301) | `module-csproj.md:73-90` |
| G-26 | Ribbon hot-reload limits: new buttons append at the panel end, which is inside the slideout if the panel declares one; new children in an existing stack, dropdown reordering, removed dropdown separators and slideout membership changes need a restart | Revit's ribbon registry is append-only | `.claude/rules/huml.md:82-87` |
| G-27 | Never define a target named `RadKitDeployModule` (or `RadKitValidateModule`) in a module csproj; extend with a differently named target and `AfterTargets`/`BeforeTargets` | Package targets import after the project body and MSBuild keeps the last definition of a target, so the module's same-named target is silently discarded and the package's still runs | MS Learn, [Extend the build process](https://learn.microsoft.com/en-us/visualstudio/msbuild/how-to-extend-the-visual-studio-build-process); `.claude/rules/build.md:110-111` gives the rule but states the mechanism inverted ("would silently override it"); fix under A-12 |
| G-28 | A module in Error is skipped by the dev-mode watcher and by per-module reload | After fixing and rebuilding, use RAD·kit › **Reload Modules** (unloads every module, rescans and reloads all, including Error ones; save first) or restart Revit. An Error from a timed-out unload ("restart Revit") needs a restart | TASK-105 (description); `ModuleLoader.cs:143-200`; `App.cs:386-391`; `.claude/rules/loader.md:52-54` |

## 2. Proposed template

### 2.1 Delivery mechanism

| Criterion | `dotnet new` template package | GitHub template repository |
|---|---|---|
| Fresh module GUID per instance | Yes: the `guid` generator or the `guids` list replaces it ([symbols generators](https://github.com/dotnet/templating/wiki/Available-Symbols-Generators)) | No. Every copy keeps the template's GUID until edited, and the GUID is the identity key (`UpdateStaging.cs:306-308`; `UpdateChecker.cs:47-52`; `DisabledModulesStore.cs:17-21`). The scan does not detect a copied GUID (`ModuleLoader.cs:101-111`; effect unverified, G-20) |
| Consistent names (namespace, DLL, `assembly`, `entry-type`, `id`, file names) | Yes: `sourceName` plus derived and `casing` symbols rename file names and content ([template.json reference](https://github.com/dotnet/templating/wiki/Reference-for-template.json)); derived and generated symbols touch file names only with `fileRename` and content only with `replaces` | Hand edits. Naming deviations are never reported (`module-naming.md:151`); only an `assembly` that differs from the DLL file name, or a wrong `entry-type`, fails, as Error at Revit load (`ModuleLoader.cs:540-541`; `ModuleManifest.cs:159-164`) |
| SDK version in step | Template version = SDK version, substituted at pack time | Drifts; manual bumps |
| Add a sub-module to an existing family | A second template | Copy and paste |
| Discovery | `dotnet new search` lists it when the package type is `Template` ([available templates](https://github.com/dotnet/templating/wiki/Available-templates-for-dotnet-new)) | "Use this template" on GitHub |
| Depends on OD-1 (public repo) | No: delivered from nuget.org | Yes |
| Tested by RAD·kit CI | Yes: instantiate, restore both years, build, test (proposed) | Needs its own CI |
| Cost | `template.json` plus one CI job in RAD·kit | A second repository to keep in step |

**Recommendation:** a `dotnet new` template package, proposed name `RadKit.Revit.Templates`, with its source
in the RAD·kit repository, packed by `tools/pack-sdk.ps1` (extended) and published by the release workflow
next to the SDK. A GitHub template mirror is Post-v1. One package covers both years, so its version is plain
`{Version}`, not year-first; it writes that version into the generated `RadKitSdkVersion`. Two short names
are proposed: `radkit-family` (new repository) and `radkit-submodule` (add a sub-module).

### 2.2 Generated repository (family mono-repo)

Follows `docs/conventions/module-naming.md:112-139`, with test projects as sibling directories, as the sibling
family does.

```text
radkit-module-{family}/
  .github/workflows/ci.yml
  .github/workflows/release.yml
  .editorconfig
  .gitignore
  AGENTS.md
  CLAUDE.md                                   # one line: @AGENTS.md
  LICENSE
  README.md
  global.json
  Directory.Build.props
  Directory.Packages.props
  {Author}.Modules.{Family}.sln               # six configurations
  {Author}.Modules.{Family}.{SubModule}/
    {Author}.Modules.{Family}.{SubModule}.csproj
    module.huml
    {SubModule}ModuleEntry.cs
    Commands/HelloLogic.cs                    # Revit-free functional core
    Commands/HelloCommand.cs                  # RadKitCommandBase shell
    icons/star_16_D.png  star_16_L.png  star_32_D.png  star_32_L.png
  {Author}.Modules.{Family}.{SubModule}.Tests/
    {Author}.Modules.{Family}.{SubModule}.Tests.csproj
    HelloLogicTests.cs
  {Author}.Modules.{Family}.{SubModule}.RevitTests/     # optional (--revit-tests)
    {Author}.Modules.{Family}.{SubModule}.RevitTests.csproj
    global.json                               # VSTest
    revit.runsettings                         # /viewer
    SmokeTests.cs
```

### 2.3 Generated files

Status key: **Copy** = taken from an existing file with names substituted; **Adapt** = an existing pattern
that needs edits; **Proposed** = needs the named task first.

| File | Purpose | Based on | Status |
|---|---|---|---|
| `global.json` | SDK 10.0.404 with `latestPatch`; `test.runner` = Microsoft.Testing.Platform | `global.json:1-10` (sibling identical) | Copy |
| `Directory.Build.props` | `LangVersion`, `Nullable`, `TreatWarningsAsErrors`, `AnalysisLevel`; six `Configurations`; `RevitYear` from the configuration; `REVIT{year}` constant; `NuGetLockFilePath` per year; `BaseIntermediateOutputPath obj\$(RevitYear)\`; `obj/**` excluded; `RestorePackagesWithLockFile` | `Directory.Build.props:12-14,19,23,32-35,39,44,50,54`; sibling `Directory.Build.props:12-20` | Adapt: copy only the listed lines. Leave out RAD·kit's signing-props import (`:5`), `<Version>` (`:11`), `RevitDir` (`:38`) and pack metadata (`:63-69`: `IsPackable`, `PackageVersion`, `Authors`, `PackageProjectUrl`/`RepositoryUrl` pointing at radkit-revit) |
| `Directory.Packages.props` | Central versions. `RadKitSdkVersion` = template version. `RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing` at `$(RevitYear).$(RadKitSdkVersion)`. Nice3point RevitAPI/RevitAPIUI `2025.0.2` / `2026.0.4` in per-year `ItemGroup`s. Test packages at RAD·kit's pins: `Microsoft.NET.Test.Sdk` 18.12.0, `xunit.v3` 4.0.4, `xunit.runner.visualstudio` 4.0.2, `Microsoft.Testing.Extensions.HangDump` 2.5.3, `NUnit` 3.13.3, `ricaun.RevitTest.TestAdapter` 1.11.1. `WPF-UI` 4.3.0 only with `--wpf` | sibling `Directory.Packages.props:3-24`; `Directory.Packages.props:15-28,34-46` | Adapt |
| Lockfiles | `packages.2025.lock.json` and `packages.2026.lock.json` per project | `Directory.Build.props:44`; `.claude/rules/build.md:40-42` | Generated by the first restore of each year (shown as template post-action manual instructions); not shipped in the template, because `sourceName` renames the projects they list |
| `.editorconfig` | Style rules behind `dotnet format` | RAD·kit `.editorconfig` (the sibling adopted it, minus the generated proxy-slot entry, in `f6ed32f` on branch `fix/task-130-140-wipe-constraints`, not yet on `master`; TASK-129 AC#4) | Copy |
| `.gitignore` | `bin/`, `obj/`, `artifacts/`, IDE files | `.gitignore` (RAD·kit); sibling `.gitignore:1-15` | Adapt |
| `LICENSE` | MIT by default; GPL-3.0 option for ports of pyRevit code | RAD·kit `LICENSE` (MIT, TASK-047); sibling `README.md:9-14` | Adapt |
| Module csproj | `net8.0-windows`, `RadKitModule=true`, references to `RadKit.Revit.SDK` and to `Nice3point.Revit.Api.RevitAPI`/`RevitAPIUI` (`ExcludeAssets="runtime" PrivateAssets="all"`); `UseWPF` plus `WPF-UI` with `ExcludeAssets="runtime" Private="false"` only with `--wpf` | sibling `PyRevit.Modules.Tools.Project.csproj:1-13`; `BetaModule.csproj:7,13` | Copy |
| `module.huml` | Generated GUID; `id` `{author}.{family}.{submodule}`; `version: "0.1.0"`; `min-core-version` = SDK major.minor + `.0`; `min-revit-version` = first chosen year; `assembly` and `entry-type` from the names; one panel with one `push` button, `availability: "always"`, `icon: "star"` | sibling `module.huml:1-12`; `module-naming.md:23-32`; `versioning.md:84-87`; `.claude/rules/huml.md:39-40,73-75` | Adapt |
| `icons/` | Four pre-generated `star` PNGs, so the first build shows a real icon | `src/modules/BetaModule/icons/star_*.png` | Copy |
| `{SubModule}ModuleEntry.cs` | `IRadKitModule` with `EventTracker`, dual-type `OnRevitStartup`, `UnsubscribeAll` in `OnUnload` | `AlphaModule.cs:11-47`; `EventTracker.cs:33,42,53` | Copy |
| `Commands/HelloLogic.cs` + `HelloCommand.cs` | Core takes `bool hasActiveDocument`, `IRadKitUiService` and `IRadKitLogger` and returns an outcome enum; the shell reads `Context.HasActiveDocument`, gets the UI service with `var ui = Services?.GetService<IRadKitUiService>();`, returns `Result.Failed` with an `ErrorMessage` when `ui` is null, and maps the outcome to `Result`. Not `Services!.GetService<…>()`: `GetService` returns `T?`, so passing it to the core's non-nullable parameter is CS8604, a build error under warnings-as-errors (inferred, not compiled) | `SampleGreetingLogic.cs:15-24,31-51`; `RadKitCommandBase.cs:41-75,114`; `IRadKitServiceProvider.cs:40`; `Directory.Build.props:13-14`; `command-authoring.md:34` | Copy |
| Headless test project | xunit.v3 on MTP, `Microsoft.Testing.Extensions.HangDump`, `RadKit.Revit.SDK.Testing`; references the module project; tests `HelloLogic` with `FakeRadKitUiService` and `FakeRadKitLogger`; never names a Revit type | sibling `PyRevit.Modules.Tools.Project.Tests.csproj:1-21`; `SampleGreetingLogicTests.cs`; `.claude/rules/testing.md:75-88` | Adapt |
| In-Revit test project (optional) | NUnit 3.13.3, `ricaun.RevitTest.TestAdapter`, Revit references, nested VSTest `global.json`, runsettings with `RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer` wired by `RunSettingsFilePath`, `AssemblyMetadata` `NUnit.Open`/`Close`/`Language`; one read-only smoke test that derives the year as `2000 + RevitAPI major` | `RadKit.Revit.SDK.IntegrationTests.csproj:11,14,32-39,88-92`; `integration.runsettings:21-27`; nested `global.json:7-9`; `.claude/rules/integration-testing.md:89-90` | Proposed - needs a harness spike (2.5, P-04) |
| `.github/workflows/ci.yml` | Matrix 2025/2026: `setup-dotnet` with `global-json-file`; locked restore per year; build `-c "Release R2x" --no-restore -p:RadKitDeployModule=false`; headless tests with `--hangdump` and `--report-xunit-trx`; a format job | `ci.yml:21-48,100-116` | Adapt |
| `.github/workflows/release.yml` | Per year: locked restore, build, test, pack to `artifacts/{id}-{version}-revit{year}.zip`; then a non-prerelease GitHub release with the zips; the release body is the update notes | decision record `:56-62,96,100-102`; `UpdateStaging.cs:320-369` | Proposed - needs P-01 (V1-18) |
| `AGENTS.md` | §3 draft | this document | Proposed - needs TASK-035 (widened) |
| `CLAUDE.md` | `@AGENTS.md` only | [Claude Code memory docs](https://code.claude.com/docs/en/memory), "Share one file with other coding tools" | Proposed |
| `README.md` | Setup, the commands, the tiers, the pattern (TASK-035 AC#5) | TASK-035 AC#5 | Proposed |
| `{…}.sln` | Maps all six configurations | sibling `RadKit.Module.PyRevitTools.sln:13-32`; `.claude/rules/build.md:35` | Adapt |

Not generated: a `Version` property (the module's version lives in `module.huml`, `versioning.md:80-81`), a
deploy target (`module-naming.md:137-139`), and `Nice3point.Revit.Toolkit` (Core binds its own copy from the
Default ALC, G-04).

### 2.4 Template parameters

| Parameter | Type and default | Drives | Note |
|---|---|---|---|
| `-n`/`--name` (the `sourceName`) | text, required: the family, PascalCase | namespace and file names `{Author}.Modules.{Family}.*`; the repository name `radkit-module-{family}` in the README, via a lower-case `casing` symbol (create the folder with `-o radkit-module-{family}`) | `module-naming.md:27-31` |
| `--author` | text, required, PascalCase | namespace prefix; `author:` in the manifest; licence holder; the lower-case form starts `id` | `module-naming.md:27-28` |
| `--submodule` | text, default `Main` (proposed) | sub-module directory, namespace, entry type `{SubModule}ModuleEntry`, panel name | `module-naming.md:30` |
| `--standalone` | bool, default false | drops the family level: `{Author}.Modules.{Module}`, id `{author}.{module}` | `module-naming.md:27-31` |
| `--module-id` | text, derived `{author}.{family}.{submodule}` in lower case, overridable | `id:` and the asset name | must be a plain name. `Validate()` hard-fails path separators and rooted values (`ModuleManifest.cs:155-158`), but a bare `.` or `..` passes it and is caught only by path containment at a fresh install, as a quarantine (`PathContainment.cs:24-34`; `UpdateStaging.cs:477-481`), so the template should reject them itself. `.claude/rules/huml.md:47-48` overstates `Validate()` here |
| Module GUID | generated, never a parameter | `guid:` | `guid` generator |
| `--years` | multi-choice `2025`, `2026`; default both | CI matrix, `min-revit-version`, the year pins kept | 00 OD-3 recommends 2027 in 1.1 |
| `--tab` | text, default the family name | ribbon `tab:` | shared tabs merge (`module-naming.md:32`) |
| `--wpf` | bool, default false | `UseWPF` and the compile-only `WPF-UI` reference | `BetaModule.csproj:7,13` |
| `--revit-tests` | bool, default true | the in-Revit test project | V1-21 requires both suites |
| `--licence` | choice `MIT` (default), `GPL-3.0`, `none` | `LICENSE` | sibling ports pyRevit code under GPL-3.0 |

The `radkit-submodule` template (proposed) needs its own parameters, because it generates
`{Author}.Modules.{Family}.{NewSubModule}` paths: `-n` (the sub-module name), `--author` and `--family`
(required, or read from the existing repository), `--module-id` (derived as above), `--wpf` and
`--revit-tests`. It adds a module project and its `.Tests` project (and `.RevitTests` when chosen); each must
be added to the solution with all six configurations mapped (`.claude/rules/build.md:35`). Whether
`dotnet sln add` maps the custom `Debug R25`…`Release R26` configurations is unverified, so the template's
post-action instructions should tell the author to check the mapping.

### 2.5 Platform features the template needs first

| # | Feature | Why the template needs it | Tag | Criteria | Task |
|---|---|---|---|---|---|
| P-01 | A packaging target in the SDK build files (name proposed: `RadKitPackModule`) that writes `{id}-{version}-revit{year}.zip` per year, taking `id` and `version` from `module.huml` and laying the zip out as `UpdateStaging` expects | The release workflow and the AGENTS.md "pack" command; V1-22's acceptance runs it | Must-v1 | V1-18, V1-22 | new task (00 V1-18) |
| P-02 | Deploy and pack the module's private runtime dependencies, excluding the Default-ALC prefixes; prove that `AssemblyDependencyResolver` resolves them from the shadow copy (the deploy copies no `.deps.json`, `RadKit.Revit.SDK.targets:69-72`). Decide and document what happens to a private dependency whose name starts `System.` or `Microsoft.` (for example `Microsoft.Extensions.*`): the prefix list sends it to the Default ALC, so the module-folder copy is never used (`ModuleLoadContext.cs:16-24,43-51`; inferred, not run) | V1-18's acceptance uses a module with a NuGet dependency | Must-v1 | V1-18 | TASK-126 |
| P-03 | Freeze the MSBuild surface: `RadKitModule`, the four knobs, the target names, RADKIT000–003 and whatever P-01, P-05a and P-05b add | The template's files become 1.x contract | Must-v1 | V1-27 | TASK-131 (widen) |
| P-04 | An in-Revit harness module repos can reuse (props or a package), plus 2025- and 2026-format sample models. Open questions: how a test drives the shell (the public `IRadKitCommandInitializer` with SDK.Testing's in-Revit fakes is a candidate) and how the SDK binds inside Revit while RAD·kit is loaded (unverified) | V1-21 needs the template's in-Revit suite to pass on both years | Must-v1 | V1-21, V1-29 | TASK-035 AC#2 (widen to both years), TASK-110 |
| P-05a | RADKIT004: `min-core-version` below the SDK package's major.minor | Moves G-10 failures from Revit load to build | Should-v1 | V1-25 | N-42 (02 G-18) |
| P-05b | Other build-time manifest checks: parses; `assembly` = `$(AssemblyName).dll`; `entry-type` and command types exist; `version` is SemVer; icon files exist | Moves G-17, G-18 and G-21 failures from Revit load to build. V1-25's acceptance is TASK-125 AC#1 (now N-42; 00 Errata E2) and the ACs of TASK-086 and TASK-087 only (00, V1-25), and the template's manifest is consistent by construction | Post-v1 (Should-v1 only if the owner widens V1-25) | none (V1-25 if widened) | new task |
| P-06 | SDK-reference gate at load, stage, apply and reconcile | A module built against a newer SDK must land in Error naming both versions | Must-v1 | V1-05 | TASK-125 AC#2, widened: today it covers load only (the activator), but 00 V1-05 assigns both legs to it |
| P-07 | IconHelper as a .NET tool (`PackAsTool`) | Authors can make icons without a RAD·kit clone. The template ships pre-generated icons, so no criterion's acceptance needs it | Post-v1 (Should-v1 only if the owner widens V1-25) | none (V1-25 if widened) | new task |
| P-08 | Template package project, a RAD·kit CI job that instantiates it and runs restore, build and test for both years, and publication by the guarded release workflow | Keeps the template honest; V1-33 | Must-v1 | V1-21, V1-33 | TASK-035, TASK-128 |
| P-09a | Reserved `RadKit.*` prefix on nuget.org | The template package is the first thing an author installs | Should-v1 | V1-26 | TASK-114 |
| P-09b | Anonymously resolvable package URLs (`PackageProjectUrl`/`RepositoryUrl`) | The template package's links must open for an author without access to the private repository | Must-v1 | V1-34 | OD-1 |
| P-10 | A first-install path for users | A template that publishes zips is still one hand-copy short of an installed module | Must-v1 | V1-17 | new task (00 V1-17) |

### 2.6 Keeping the template honest

A RAD·kit CI job (proposed) packs the template, installs it from the folder, instantiates it into a temporary
directory, restores in normal mode for each year to generate lockfiles, builds `Release R25` and
`Release R26` with `-p:RadKitDeployModule=false`, runs the headless suite and checks `dotnet format`. It runs
against a locally packed SDK, using the isolated-cache rules of `module-csproj.md:73-90`, so template and SDK
changes are tested together before either is published. The V1-21 timed run and V1-22's scripted AGENTS.md
check reuse the same steps on a clean VM.

## 3. Draft AGENTS.md — for module repositories

Shipped by the template as `AGENTS.md`. Braces are template placeholders.

````markdown
# AGENTS.md

Guidance for coding agents and people working in this RAD·kit module repository. The RAD·kit template
generated it; `{Author}`, `{Family}`, `{SubModule}` and `{id}` were filled in at creation. `CLAUDE.md` only
imports this file (`@AGENTS.md`), so keep every rule here.

## Purpose

This repository holds the **{Family}** module family for RAD·kit, a modular add-in framework for Revit 2025
and 2026. Each sub-module is a compiled `net8.0-windows` assembly plus a `module.huml` manifest. RAD·kit Core
loads each one into its own collectible `AssemblyLoadContext` inside Revit, builds its ribbon from the
manifest, and can update it from a folder, a UNC share or a GitHub release. RAD·kit itself is not in this
repository: here you write commands and their logic. Framework docs:
https://github.com/primeBeri/radkit-revit/tree/master/docs/conventions

## Layout

```text
global.json                  .NET SDK pin; Microsoft.Testing.Platform runner
Directory.Build.props        configurations, RevitYear, per-year obj and lockfile, warnings as errors
Directory.Packages.props     every package version; per-year Revit API pins; RadKitSdkVersion
{Author}.Modules.{Family}.sln
{Author}.Modules.{Family}.{SubModule}/          one sub-module (csproj, module.huml, entry, Commands/, icons/)
{Author}.Modules.{Family}.{SubModule}.Tests/    headless xUnit; never names a Revit type
{Author}.Modules.{Family}.{SubModule}.RevitTests/  in-Revit NUnit tier (own global.json)
.github/workflows/           ci.yml, release.yml
```

Each sub-module is built, tested, versioned and released on its own. Add one with the template (below), not
by copying a folder: a copied folder keeps the old module's GUID.

## Create

```powershell
dotnet new install RadKit.Revit.Templates                                         # (proposed - needs TASK-035)
dotnet new radkit-family -n {Family} --author {Author} --submodule {SubModule}    # (proposed - needs TASK-035)
dotnet new radkit-submodule -n {NewSubModule} --author {Author} --family {Family}  # (proposed - needs TASK-035)
dotnet sln add {Author}.Modules.{Family}.{NewSubModule}/{Author}.Modules.{Family}.{NewSubModule}.csproj
dotnet sln add {Author}.Modules.{Family}.{NewSubModule}.Tests/{Author}.Modules.{Family}.{NewSubModule}.Tests.csproj
```

After `dotnet sln add`, open the `.sln` and check that every added project maps all six configurations
(`Debug`, `Release`, `Debug R25`, `Release R25`, `Debug R26`, `Release R26`); if not, copy an existing
project's block. Add the `.RevitTests` project the same way if you generated one.

Then create both years' lockfiles once and commit them:

```powershell
dotnet restore {Author}.Modules.{Family}.sln /p:RevitYear=2025
dotnet restore {Author}.Modules.{Family}.sln /p:RevitYear=2026
```

## Build (both years)

```powershell
dotnet restore {Author}.Modules.{Family}.sln /p:RevitYear=2025 --locked-mode
dotnet build   {Author}.Modules.{Family}.sln -c "Release R25" --no-restore
dotnet restore {Author}.Modules.{Family}.sln /p:RevitYear=2026 --locked-mode
dotnet build   {Author}.Modules.{Family}.sln -c "Release R26" --no-restore
```

- The configuration selects the year: `Debug R25`/`Release R25` = Revit 2025, `Debug R26`/`Release R26` =
  2026, plain `Debug`/`Release` = 2026. Year-specific code uses `#if REVIT2025` / `#if REVIT2026`.
- Warnings are errors. Building needs no Revit install: the API comes from `Nice3point.Revit.Api.*`
  reference packages.
- The build stops with:

| Code | Meaning | Fix |
|---|---|---|
| RADKIT000 | The Revit year cannot be determined | Build with an `R25`/`R26` configuration or set `RevitYear` |
| RADKIT001 | No `Nice3point.Revit.Api.RevitAPI` reference | Add RevitAPI and RevitAPIUI with `ExcludeAssets="runtime" PrivateAssets="all"` |
| RADKIT002 | The RevitAPI reference is for another year | Fix the per-year pin in `Directory.Packages.props` |
| RADKIT003 | The `RadKit.Revit.SDK` package is for another year | Pin the SDK as `$(RevitYear).$(RadKitSdkVersion)` |
| RADKIT004 | `min-core-version` below the SDK's major.minor | (proposed - needs audit task N-42) |

## Test

Headless tier, on every change:

```powershell
dotnet test --project {Author}.Modules.{Family}.{SubModule}.Tests/{Author}.Modules.{Family}.{SubModule}.Tests.csproj -c "Release R25" --no-build --hangdump --hangdump-timeout 2m
dotnet test --project {Author}.Modules.{Family}.{SubModule}.Tests/{Author}.Modules.{Family}.{SubModule}.Tests.csproj -c "Release R26" --no-build --hangdump --hangdump-timeout 2m
dotnet test --project {Author}.Modules.{Family}.{SubModule}.Tests/{Author}.Modules.{Family}.{SubModule}.Tests.csproj --filter "FullyQualifiedName~HelloLogic"
dotnet format {Author}.Modules.{Family}.sln --verify-no-changes --no-restore
```

In-Revit tier, for Revit-bound behaviour (launches a local Revit in Viewer mode):

```powershell
cd {Author}.Modules.{Family}.{SubModule}.RevitTests
dotnet test {Author}.Modules.{Family}.{SubModule}.RevitTests.csproj -c "Debug R26"   # (proposed - needs TASK-035 AC#2)
dotnet test {Author}.Modules.{Family}.{SubModule}.RevitTests.csproj -c "Debug R25"   # (proposed - needs TASK-110)
```

- Run it from inside that folder: its `global.json` selects VSTest, and `dotnet test` reads `global.json` from
  the current directory.
- If the RAD·kit add-in you run is unsigned (a source build, or a bundle released before RAD·kit was
  Authenticode-signed), Revit shows "the publisher could not be verified" at startup: click **Always Load**.
  Your module's own signature does not matter here, because RAD·kit loads modules itself. Every test
  reporting "Timeout" after 10 minutes almost always means that prompt was not answered.

Manual smoke, on both years, for anything visual:

1. Close that year's Revit, then `dotnet build {Author}.Modules.{Family}.sln -c "Debug R26"` (or `"Debug R25"`).
2. Start Revit and open a model. No error dialogs; the RAD·kit Output/Log shows a clean start.
3. **Modules** lists the module as loaded, not in Error.
4. The ribbon shows the tab, panel and icons in the dark and light themes.
5. Run each changed command; its Output appears.
6. With `developer-mode: true`, rebuild while Revit runs and accept the reload prompt; the command still works.

## Deploy and the dev loop

- Every build copies the DLL, PDB, `module.huml` and `icons\` to
  `%APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName}\`, the folder Core scans by default. Nothing else is
  copied: no NuGet dependencies (TASK-126) and no deletion of stale files.
- Build only: `-p:RadKitDeployModule=false`. Deploy elsewhere: `-p:RadKitModulesDir="D:\MyModules"`.
- Hot reload: set `developer-mode: true` in `%APPDATA%\RadKit\Revit\config.huml` (default `false`) and
  restart Revit once. Then rebuild (for example `-c "Debug R26"`): after an 800 ms debounce RAD·kit offers to
  reload the module in place.
- Builds deploy to `%APPDATA%\RadKit\Revit\{year}\Modules` unless you pass `-p:RadKitModulesDir`. If
  `config.huml`'s `modules-directory` points anywhere else (a year literal such as `…\2026\Modules` breaks
  the other year; a custom folder breaks both), reset it to `%APPDATA%\RadKit\Revit\{year}\Modules` or set
  `RadKitModulesDir` to match.
- A module in **Error** is skipped by the dev-mode watcher and by per-module reload (TASK-105). After fixing
  and rebuilding, click RAD·kit › **Reload Modules** (it unloads, rescans and reloads every module; save
  your model first) or restart Revit. An Error from a missed unload ("restart Revit") needs a restart.
- An installed RAD·kit bundle and a RAD·kit source build in `Addins\{year}` must not be present together.

## Package and release

- Asset name: `{id}-{version}-revit{year}.zip`, where `{id}` and `{version}` are the `module.huml` values
  (not the assembly name). One zip per year; the year is read from the name.
- Zip layout: `module.huml` and the declared assembly at the zip root, or inside exactly one top-level
  folder. Anything else fails as "module.huml is missing".
- Pack: `dotnet build {Author}.Modules.{Family}.{SubModule}/{Author}.Modules.{Family}.{SubModule}.csproj -c "Release R26" -t:RadKitPackModule`
  (proposed - needs the V1-18 packaging task and TASK-126).
- Until then (no NuGet dependencies; start from an empty `artifacts\modules` folder, because the deploy never
  deletes stale files; type the version to match `module.huml`):

```powershell
dotnet build {Author}.Modules.{Family}.{SubModule}/{Author}.Modules.{Family}.{SubModule}.csproj -c "Release R26" -p:RadKitModulesDir="$PWD\artifacts\modules\2026"
Compress-Archive -Path "artifacts\modules\2026\{Author}.Modules.{Family}.{SubModule}" -DestinationPath "artifacts\{id}-{version}-revit2026.zip"
```

- Release: `.github/workflows/release.yml` builds, tests and packs both years and attaches the zips to a
  GitHub release (proposed - needs the V1-18 packaging task). Never mark it a prerelease: RAD·kit ignores
  prereleases. RAD·kit takes the update notes from the release body.
- Sub-modules release independently, but RAD·kit reads only the first page of 30 releases of a repository,
  so a sub-module whose latest release falls outside it is no longer offered. One release may carry several
  sub-modules' zips; use that when the repository has many releases.
- The repository must be public for RAD·kit's GitHub source. For a folder or UNC share, copy the zips there.
- Users add the source to `%APPDATA%\RadKit\Revit\config.huml`:

```huml
sources::
  - ::
    type: "github-repo"
    repo: "{owner}/{repository}"
```

  or `type: "path"` with `location: "\\\\server\\share\\RadKit Modules"`. Updates are offered only for
  installed modules; the first install is a copy of the unzipped folder into
  `%APPDATA%\RadKit\Revit\{year}\Modules\` until an install action exists (proposed - needs the V1-17 task).

## Versioning and compatibility fields (`module.huml`)

| Field | Rule | If wrong |
|---|---|---|
| `guid` | Quoted; generated once; never change it | A changed GUID is a different module: its update fails staging with a GUID mismatch, and the disabled list (keyed by GUID) no longer matches |
| `id` | `{author}.{family}.{submodule}`, a plain name | Path separators or a rooted path fail validation (Error). Never `.` or `..`: they pass validation and fail only when a zip is installed fresh (quarantined). It names the asset and a fresh install folder |
| `version` | SemVer `MAJOR.MINOR.PATCH[-pre]` | The updater skips the module |
| `min-core-version` | At least the SDK's major.minor (SDK `2026.0.9.1` → `"0.9.0"`); the lowest Core you need | Too low: an older Core passes the gate but cannot bind the SDK reference; malformed: Error |
| `min-revit-version`, `max-revit-version` | Year integers; omit rather than write a placeholder | Error naming both sides |
| `assembly` | `{AssemblyName}.dll` | Error at load |
| `entry-type` | Fully qualified `IRadKitModule` class | Error at load |
| Built RevitAPI major | Must equal the running year − 2000 | A 2026 build in the 2025 Modules folder lands in Error |
| SDK package | `{year}.{RadKit version}`, year = build year | RADKIT003 |

## Rules

MUST:
- Put command decisions in a Revit-free static core that takes primitives (`bool`, `long` ids, `double`,
  strings) plus `IRadKitUiService` and `IRadKitLogger`; keep the `RadKitCommandBase.Run` shell thin.
- Test the core headless with `FakeRadKitUiService` and `FakeRadKitLogger` from `RadKit.Revit.SDK.Testing`.
- Reference `Nice3point.Revit.Api.RevitAPI` and `RevitAPIUI` with both `ExcludeAssets="runtime"` and
  `PrivateAssets="all"`; reference `WPF-UI` (if used) with `ExcludeAssets="runtime" Private="false"`.
- Handle both `UIControlledApplication` (startup) and `UIApplication` (reload) in `OnRevitStartup`.
- In `OnUnload`, release everything that references module types: `EventTracker.UnsubscribeAll()` for events
  registered with `EventTracker.Register`, null every static, close every window. Anything left holding a
  module type stops the unload, and the module ends in Error until Revit restarts.
- Build modules for each year separately; commit both `packages.2025.lock.json` and `packages.2026.lock.json`
  and regenerate both after any package change (CI restores with `--locked-mode`).
- Use kebab-case keys in `module.huml`, quote the GUID, keep button `name`s unique within a panel, and set
  `availability: "always"` for tools that need no document and for URL links.

NEVER:
- Name a Revit type (`Document`, `Element`, `ElementId`, `TransactionStatus`, `UIApplication`, …) in code the
  headless tests load, or construct `FakeOutputChannel` or `FakeRevitCommandContext` in a headless test.
- Copy or ship `RadKit.Revit.SDK*`, `RevitAPI*`, `AdWindows`, `Nice3point.Revit*`, `Wpf.Ui*`, WPF,
  `System.*` or `Microsoft.*` assemblies with a module: RAD·kit always resolves these names from Revit's
  default load context (the .NET runtime Revit hosts plus the assemblies Revit and RAD·kit Core load), never
  from your module folder. Compile against the versions RAD·kit ships or lower.
- Use XAML or `InitializeComponent()` in module windows: pack URIs fail in a collectible load context, so
  build windows in code.
- Remove `BaseIntermediateOutputPath=obj\$(RevitYear)\` or the per-year `NuGetLockFilePath`: without the
  per-year `obj`, the year restored last silently wins and RADKIT002 cannot see it.
- Add a target named `RadKitDeployModule` or `RadKitValidateModule` to a project: the SDK's targets are
  imported after your project and MSBuild keeps the last definition, so your same-named target is silently
  ignored. Extend with a differently named target and `AfterTargets`/`BeforeTargets`.
- Change a published module's `guid`, or reuse one GUID for two modules.
- Save or sync a model in an in-Revit test, or change the NUnit version from 3.13.3.

## Gotchas

- Headless tests cannot load `RevitAPI.dll`, not even an enum: keep Revit types in the shell.
- A `Directory.Build.props` in a sub-folder stops MSBuild's search upwards: import the parent one with
  `$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))`, or
  `RevitYear`, the per-year `obj` and the lockfile path silently drop out.
- Building a test project builds and deploys the module it references: pass `-p:RadKitDeployModule=false`
  when Revit is running and you do not want a reload prompt (inferred).
- A missing icon file silently shows a placeholder: files are `icons/{name}_{16|32}_{D|L}.png`, lower case.
  Generate them from Material Symbol names with RAD·kit's IconHelper, today from a RAD·kit clone:
  `dotnet run --project tools/RadKit.Revit.IconHelper -- generate --manifest <path>\module.huml --output <path>\icons`
  (a packaged .NET tool is proposed - needs the P-07 task).
- A `version` such as `1.0.0a` is not SemVer: the module is never offered updates.
- The dev deploy folder is named after the assembly; a fresh install from a zip is named after `id`. Do not
  keep both for one module.
- A misspelt button `type` fails the whole module. A camelCase key is silently not mapped: for a required key
  (`entryType`) validation then fails the module, but for an optional gate such as `minCoreVersion` or
  `maxRevitVersion` the gate silently disappears.
- `stack` takes exactly 2 or 3 children, or it is skipped with a warning; everything after a `slideout`
  goes behind the panel's expand arrow.
- New buttons added while Revit runs append at the panel end (inside the slideout if the panel has one).
  New children in an existing stack, dropdown reordering, removed dropdown separators and slideout
  membership changes need a restart.
- Do not take a private NuGet dependency named `System.*`, `Microsoft.*`, `Nice3point.Revit*`, `Wpf.Ui*`,
  `RevitAPI*`, `AdWindows` or `RadKit.Revit.SDK*` unless Revit or RAD·kit already loads that version: the
  copy in your module folder is never used (inferred; to be settled by TASK-126).
- All modules share 256 command, 64 link and 256 availability slots. Past the command or link pool a
  button becomes a disabled placeholder; past the availability pool it falls back to Revit's default
  availability.
- `min-core-version` is not checked against the SDK at build time yet (audit task N-42).
- Trial builds against an unpublished SDK: a never-published version, an isolated `NUGET_PACKAGES` folder,
  and sources in a `nuget.config` passed with `--configfile` (multiple `--source` arguments failed with NU1301).
- The in-Revit tier needs the nested VSTest `global.json`, `/viewer` from the runsettings file and
  `NUnit.Open=true`; without `NUnit.Open` the run attaches to an already-running Revit and ignores `/viewer`.

## Pre-PR checklist

- [ ] Locked restore and build pass for `Release R25` and `Release R26` with zero warnings.
- [ ] The headless suite passes for both years; new logic has tests that name no Revit type.
- [ ] `dotnet format {Author}.Modules.{Family}.sln --verify-no-changes --no-restore` is clean.
- [ ] Both lockfiles are committed for every project whose packages changed.
- [ ] `module.huml`: `version` bumped (SemVer); `guid` unchanged; `min-core-version` ≥ SDK major.minor;
      every new `icon:` has four PNGs; every new `command:` matches a class.
- [ ] `OnUnload` releases every event and static the change added.
- [ ] Revit-bound changes: in-Revit tier or manual smoke run on 2025 and 2026, and the steps recorded.
````

Notes on the draft: the framework-docs URL resolves only once the repository is public (OD-1, V1-34). The
interim `Compress-Archive` recipe uses only real knobs (`RadKitModulesDir`, `RadKit.Revit.SDK.targets:15,62-63`)
and a layout `ResolveContentRoot` accepts (`UpdateStaging.cs:320-335`). The 30-release limit is from 00 V1-16
(`GitHubReleasesSource.cs:92`); "one release may carry several modules" is from the decision record (`:96`).
The 800 ms debounce is `DeveloperModeWatcher.cs:197`; the `sources` sample follows `ConfigLoader.cs:114-121`.
The Error-recovery line comes from `App.cs:386-391` (the Reload Modules button), `ModuleLoader.cs:143-200`
(`ReloadAll` rescans every folder; `ReloadModule` accepts only Active records) and `.claude/rules/loader.md:52-54`.
The publisher-prompt line comes from `.claude/rules/build.md:66-69` (Revit checks the `.addin` entry assembly,
Bootstrap), `docs/installation.md:23-24` and `.claude/rules/integration-testing.md:43-46`.

## 4. Draft AGENTS.md — for the RAD·kit repository

### 4.1 How AGENTS.md and CLAUDE.md coexist

By default, Claude Code reads `AGENTS.md` only when there is no `CLAUDE.md`; when both exist it reads
`CLAUDE.md` alone, unless `CLAUDE.md` imports `AGENTS.md` with `@AGENTS.md` (the default can be changed in
`/config`, "Project instructions"). Imported files load into context with the importing
file, so an import does not reduce context cost ([Claude Code memory
docs](https://code.claude.com/docs/en/memory)). pyRevit keeps a root `AGENTS.md` next to `CLAUDE.md` (P-H12).

| Content | Where it lives | Why |
|---|---|---|
| Project, layout, create steps, commands, tiers, rules index, conventions, backlog workflow, release steps, gotchas, do-not list | `AGENTS.md` | Tool-neutral; other agents do not auto-load `.claude/rules/` |
| `@AGENTS.md` (first line), skills and the workflow chain, Recording Learnings, notes on automatic rule loading | `CLAUDE.md` | Claude Code specifics |
| Path-scoped rules | `.claude/rules/*.md`, unchanged | `AGENTS.md` tells other agents to read the matching file before editing |

The move must not duplicate commands: once `CLAUDE.md` imports `AGENTS.md` it keeps no commands of its own,
so the two cannot drift. Imported text costs the same context as inline text, so keep the combined length
within the 200-line budget (`CLAUDE.md:128`). These references must follow the move (the sweep of
`CLAUDE.md:114-134`): `backlog/config.yml:5`, whose Definition of Done cites "CLAUDE.md, Build & Test
Commands"; `.claude/skills/Radberi-PlanExecute/SKILL.md:55`, `Radberi-FinishingDevelopmentBranch/SKILL.md:10`
and `Radberi-CodeSimplification/SKILL.md:66`, which define the standard verification as
"`CLAUDE.md` › *Build & Test Commands*"; `CONTRIBUTING.md:8` (".NET 8 SDK", against `global.json:3`); and
`CONTRIBUTING.md:27-30`, whose lockfile step restores only the solution and misses the out-of-solution samples (appendix, EXTRA-3).

The Backlog.md workflow block in `CLAUDE.md:171-193` is CLI-managed (`BACKLOG.MD GUIDELINES START`/`END`
markers, instructions version 1.55.3). Do not move it by hand: run `backlog agents --update-instructions`,
which "creates or updates the managed Backlog.md CLI nudge in selected instruction files" and preserves
content outside the block (`backlog agents --help`), select `AGENTS.md`, then remove the block from
`CLAUDE.md` with its markers intact in `AGENTS.md`. The command is interactive, and whether it later re-adds
the block to `CLAUDE.md` was not run.

### 4.2 Draft

````markdown
# AGENTS.md — RAD·kit

Tool-neutral instructions for coding agents in this repository. `CLAUDE.md` imports this file and adds only
Claude Code specifics. If you find the two disagreeing, fix the disagreement rather than choosing one.

## Project

- **RAD·kit** is a modular, open-source Revit add-in framework. Brand "RAD·kit"; code identifiers `RadKit`;
  CLI tools `radkit`. Supported: Revit 2025 and 2026. Projects target .NET 8: `net8.0-windows`, except
  the IconHelper CLI (`net8.0`).
- `RadKit.Revit.Core` is the `IExternalApplication`. The generated add-in manifest's entry assembly is
  `RadKit.Revit.Bootstrap.dll`, which also applies staged Core updates.
- `RadKit.Revit.SDK` is the contract between Core and modules (`IRadKitModule`, `IRadKitLogger`,
  `IRadKitServiceProvider`, `RadKitCommandBase`). It references the Revit API, so only part of it is
  headless-safe.
- Modules are compiled assemblies in collectible `AssemblyLoadContext`s, described by `module.huml` (HUML).
- Design spec: `docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`.

## Layout

| Path | Contents |
|---|---|
| `src/RadKit.Revit.Core/` | The add-in: `Loader/`, `Updates/`, `Ribbon/`, `Commands/`, `Output/`, `UI/`, `Config/`, `Versioning/`, `Icons/` |
| `src/RadKit.Revit.Bootstrap/` | Entry assembly; applies staged Core updates |
| `src/RadKit.Revit.SDK/` | Module contract; `build/` holds the module MSBuild plumbing shipped in the package |
| `src/RadKit.Revit.SDK.Testing/` | Fakes for module tests (published) |
| `src/RadKit.Revit.SDK.Tests/` | Headless xUnit suite |
| `src/RadKit.Revit.SDK.IntegrationTests/` | In-Revit NUnit suite (ricaun.RevitTest), with its own `global.json` |
| `src/modules/` | `AlphaModule`, `BetaModule` samples: outside the solution, built by CI, exempt from module naming |
| `tools/` | `run-tests.ps1`, `run-integration-tests.ps1`, `pack-sdk.ps1`, `pack-bundle.ps1`, `sign-radkit.ps1`, `RadKit.Revit.IconHelper/` |
| `docs/conventions/`, `docs/decisions/`, `docs/installation.md` | Conventions, decision records, user install |
| `.claude/rules/` | Path-scoped rules: read the matching one before editing (index below) |
| `backlog/` | Backlog.md data: change it only through the `backlog` CLI |

## Create

- **A project:** target `net8.0-windows` and map all six configurations in `RadKit.Revit.sln` (copy an
  existing project's block; `<Configurations>` is declared centrally). Commit both years' lockfiles.
- **A sample module:** put it under `src/modules/`, outside the solution, and add its restore and build lines
  to `.github/workflows/ci.yml` beside AlphaModule's and BetaModule's; commit its per-year lockfiles.
- **A rule:** only after the admission test in `CLAUDE.md` › Recording Learnings. Write
  `.claude/rules/<topic>.md` with `paths:` frontmatter naming the narrowest glob, stay within about 150 lines,
  and add a row to the Rules index below.

## Build and verify

The .NET SDK is pinned by `global.json` (10.0.404); building needs no Revit install. A configuration selects
the Revit year: `Debug R25`/`Release R25`, `Debug R26`/`Release R26`; plain `Debug`/`Release` = 2026.

Standard verification (mirrors CI); run it before claiming any work complete, and read the output:

```powershell
dotnet restore RadKit.Revit.sln /p:RevitYear=2025 --locked-mode
dotnet build   RadKit.Revit.sln -c "Release R25" --no-restore
dotnet test    --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj -c "Release R25" --no-build --hangdump --hangdump-timeout 2m
dotnet restore RadKit.Revit.sln /p:RevitYear=2026 --locked-mode
dotnet build   RadKit.Revit.sln -c "Release R26" --no-restore
dotnet test    --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj -c "Release R26" --no-build --hangdump --hangdump-timeout 2m
dotnet format  RadKit.Revit.sln --verify-no-changes --no-restore
```

- Fast loop: `pwsh tools/run-tests.ps1`. One test:
  `dotnet test --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj --filter "FullyQualifiedName~<Name>"`.
- Warnings are errors. Building Core generates `RadKit.addin` and deploys the add-in to
  `%APPDATA%\Autodesk\Revit\Addins\{year}\` (skipped when that folder is absent). The sample modules are
  outside the solution; building one deploys it to `%APPDATA%\RadKit\Revit\{year}\Modules\`.
- Never run an installed RAD·kit bundle and the `Addins\{year}` dev deploy together: both carry the same
  `ClientId` (`docs/installation.md`).
- After any package change, regenerate both years' lockfiles for the solution **and** the out-of-solution
  samples, then commit them: CI restores the samples with `--locked-mode` too, and their lockfiles list the
  central Revit API pins.

  ```powershell
  dotnet restore RadKit.Revit.sln /p:RevitYear=2025
  dotnet restore src/modules/AlphaModule/AlphaModule.csproj /p:RevitYear=2025
  dotnet restore src/modules/BetaModule/BetaModule.csproj /p:RevitYear=2025
  # then the same three commands with /p:RevitYear=2026
  ```

## Test tiers

| Tier | When | How |
|---|---|---|
| Headless xUnit (`src/RadKit.Revit.SDK.Tests`) | Every change; TDD red/green/refactor for features and fixes | Standard verification; no skipped tests |
| In-Revit NUnit (`src/RadKit.Revit.SDK.IntegrationTests`) | Revit-bound paths | `pwsh tools\run-integration-tests.ps1` (launches Revit 2026 in Viewer mode; `-Configuration "Debug R25"` for 2025). On 2025 the document-dependent tests are not ignored: the only guard is `File.Exists`, so they try to open the 2026-format `sample.rvt`, which Revit 2025 cannot open, and fail until a 2025-format sample model is committed (TASK-110 AC#5; audit 03 CQ-08). Never `dotnet test` it from the repo root: its nested `global.json` selects VSTest. Tests stay read-only |
| Bundle | Build, packaging, signing or deploy changes | `pwsh tools/pack-bundle.ps1` |
| Manual Revit smoke | Ribbon, dialogs, hot reload, anything visual | Only the user can run it: list the steps (`.claude/skills/revit-manual-test-checklist/SKILL.md`), both years |

Say in your report which tiers ran. Debugging: find the root cause and reproduce it with a failing test before
fixing; after three failed fixes, stop and discuss the design.

**The load wall:** `RevitAPI.dll`/`RevitAPIUI.dll` cannot load in the headless test process. A type that names
an `Autodesk.Revit.*` type in a field, or that a headless-tested type forces to load, falls behind it. WPF
(`System.Windows.*`) is not part of the wall: WPF types load and run headless under `[StaFact]`. Read
`.claude/rules/testing.md` before adding a Revit-typed field.

## Rules index

Read the rule file before editing files it governs (each file's `paths:` frontmatter lists its globs):

| File | Governs |
|---|---|
| `.claude/rules/build.md` | per-year build matrix, CI, packaging, signing, bundle |
| `.claude/rules/commands.md` | command dispatch, proxy slots, `IRevitCommandContext` |
| `.claude/rules/huml.md` | HUML syntax, `module.huml` authoring |
| `.claude/rules/huml-schema.md` | manifest/config POCOs, lenient converters, error messages |
| `.claude/rules/icons.md` | icon cache, PNG hot refresh, dropdown icons |
| `.claude/rules/integration-testing.md` | in-Revit NUnit tier |
| `.claude/rules/loader.md` | module ALC, unload pinning, year-scoped state, path containment |
| `.claude/rules/output-window.md` | Output/Log model and panes |
| `.claude/rules/ribbon.md` | ribbon build, Revit ribbon limits, hot-reload diff |
| `.claude/rules/ribbon-highlight.md` | per-button highlight badges |
| `.claude/rules/testing.md` | the load wall, headless tier, fake tiers |
| `.claude/rules/ui-service.md` | `IRadKitUiService` dialogs |
| `.claude/rules/updater.md` | staging, sources, Core self-update, bootstrap |
| `.claude/rules/wpf.md`, `wpf-templates.md` | WPF-UI split scope, code-only windows, templates |

## Conventions

- Namespaces `RadKit.Revit.*`; module namespaces `{Author}.Modules.{Family}.{SubModule}` or
  `{Author}.Modules.{Module}` (`docs/conventions/module-naming.md`).
- HUML, not JSON, for config; WPF for all UI (no WinForms); Serilog-style templates
  (`_log.Info("Processing {RoomId}", id)`); `DateTimeOffset`, not `DateTime`.

## Backlog workflow

<!-- BACKLOG.MD GUIDELINES START ... END: generated here by `backlog agents --update-instructions`
     (select AGENTS.md), never hand-written or hand-moved. It tells agents to run `backlog instructions
     overview` first, to read the task-creation/-execution/-finalization guides, and to change Backlog
     files only through the CLI. -->

- Every task belongs to a milestone: the current thread's, or one of the rolling `Bug Fixes`, `Mop-up`,
  `Ideas`. The Definition of Done is the project default in `backlog/config.yml`.

## Release steps (today)

1. Bump `<Version>` in `Directory.Build.props` (the single source of the version).
2. Regenerate both years' lockfiles (`dotnet restore RadKit.Revit.sln /p:RevitYear=2025`, then `2026`): the
   bump moves the project-reference version ranges in the test projects' lockfiles. A version bump alone
   leaves the sample modules' lockfiles unchanged; if the release also changes a package, regenerate the
   samples too (Build and verify).
3. Run the standard verification and `pwsh tools/pack-bundle.ps1` (writes `artifacts/RADkit.bundle-{version}.zip`).
4. Merge to `master`, then dispatch the "Release (NuGet publish)" workflow from `master`: it packs both years
   and pushes the SDK and SDK.Testing packages via Trusted Publishing. It does not yet guard the ref, run
   tests or tag (TASK-128).
5. A `v{Version}` tag and a GitHub release with the bundle are manual until TASK-128 and the V1-33 task land.

Never reuse a published version: nuget.org versions are immutable.

## Gotchas

- The load wall (Test tiers): a Revit-typed field in a headless-loaded type kills the headless suite.
- `IRadKitModule.OnRevitStartup(object)` receives `UIControlledApplication` at startup and `UIApplication` on
  reload: handle both types; a hard cast fails on one path.
- Each year has its own `obj\{year}\` folder and `packages.{year}.lock.json`. Without the per-year `obj`, the
  last-restored year silently wins and an R26 build compiles against 2025 packages with no error; after a
  package change, regenerate both years' lockfiles or CI's locked restore fails.
- An installed RAD·kit bundle and the `Addins\{year}` dev deploy carry the same `ClientId`: never run both.

## Do not

- Do not raise the target framework above .NET 8 to follow the SDK, or multi-target the Revit years.
- Do not remove the per-year `obj` folder or the per-year lockfiles; do not drop `ExcludeAssets="runtime"` or
  `PrivateAssets="all"` from any Revit API reference.
- Do not add Revit-typed (`Autodesk.Revit.*`) fields to loader types or anything the headless suite loads.
- Do not let SDK, Revit or WPF-UI assemblies land in a module folder; do not inject `PackageReference`s from the
  SDK's `build/` files.
- Do not add `ExcludeAssets="runtime"` or `Private="false"` to Core's own `WPF-UI` reference: `Wpf.Ui.dll` must
  deploy beside `RadKit.Revit.Core.dll` so modules can share it, or a fresh install crashes on the first
  WPF-UI control. The module-folder rule above applies to modules only.
- Do not check in a `RadKit.addin`, point the manifest at Core instead of Bootstrap, or regenerate the bundle's
  ProductCode/UpgradeCode GUIDs.
- Do not add a long-lived NuGet API-key secret; do not pass the PFX password as a property (use
  `RADKIT_SIGN_PFX_PASSWORD`); never commit `radkit.signing.local.props`.
- Do not change NUnit from 3.13.3 or merge the two test projects.
- Do not edit Backlog files by hand.
````

Notes on the draft: the TFM and multi-targeting line comes from `.claude/rules/build.md:25-32`. The add-in
deploy line comes from `build.md:63-65` and `docs/installation.md:40-47`. The Core WPF-UI line comes from
`build.md:122-124` and `RadKit.Revit.Core.csproj:55-60`; the sample-lockfile step from `ci.yml:68-73`,
`build.md:74-75` and `src/modules/AlphaModule/packages.2026.lock.json:5-16`. The bundle, manifest and signing
lines come from `build.md:65-66,91,118,133-135`, the NUnit line from
`.claude/rules/integration-testing.md:14-16`, and the "merge the two test projects" line from
`.claude/rules/testing.md:17-22`. The release steps come from `versioning.md:8-11`, `CONTRIBUTING.md:27-30`,
`module-csproj.md:80` ("nuget.org versions are immutable"), `pack-bundle.ps1:111`, `release.yml:9-45`,
TASK-128 and TASK-121, whose 0.9.1 bump (`2ed7769`) changed only the `SDK.Tests` and `IntegrationTests`
lockfiles (the samples' lockfiles record the SDK project with no version range). The TFM line differs from
`CLAUDE.md:32` and `build.md:25` ("every project ... `net8.0-windows`") because
`tools/RadKit.Revit.IconHelper/RadKit.Revit.IconHelper.csproj:3` targets `net8.0`. The single-test `--filter`
form is valid because xunit.v3 4.0.0 added VSTest filter syntax under Microsoft.Testing.Platform, and RAD·kit
pins 4.0.4 (`Directory.Packages.props:35`). Post-review corrections: the load-wall paragraph and the
loader-field "Do not" line follow 03 CQ-30 (WPF loads headless, `Tests/LogPaneUiTests.cs:97`) rather than
`CLAUDE.md:166-169`, which 06 N-50 AC#9 corrects; the in-Revit row follows 03 CQ-08
(`RibbonIntegrationTests.cs:182-186` ignores only a missing `sample.rvt`) rather than
`.claude/rules/integration-testing.md:88`, which 06 N-50 AC#11 corrects. The Create and Gotchas sections were
added after review: the project step comes from `build.md:25-26,35-36` and the lockfile and `obj` rules from `build.md:40-45`;
the sample-module step from `ci.yml:70-73`; the rule step from `CLAUDE.md`'s Recording Learnings (admission
test, the `paths:` rule and the 150-line budget) and the `paths:` frontmatter of `build.md:1-8`; the
`OnRevitStartup` gotcha from `src/RadKit.Revit.SDK/IRadKitModule.cs:19-36` (gotcha G-11); the `ClientId`
gotcha from `docs/installation.md:44`.

## 5. Adoption steps

| # | Step | Depends on | Tag | Criteria | Task |
|---|---|---|---|---|---|
| A-01 | Owner confirms the delivery mechanism (§2.1) and the package and short names; record it in `docs/decisions/` | — | Must-v1 | V1-21 | TASK-035 |
| A-02 | Widen TASK-035: both years; both suites; deploy; pack; lockfiles; AGENTS.md and the `CLAUDE.md` pointer; the §2.4 parameters; the V1-21 timed run | A-01 | Must-v1 | V1-21, V1-22 | TASK-035 |
| A-03 | Packaging target (P-01), with private dependencies (P-02) | — | Must-v1 | V1-18 | new task, TASK-126 |
| A-04 | In-Revit harness spike for module repos, plus 2025- and 2026-format sample models (P-04) | — | Must-v1 | V1-21, V1-29 | TASK-035, TASK-110 |
| A-05 | SDK-reference gate at load, stage, apply and reconcile (P-06) | — | Must-v1 | V1-05 | TASK-125 AC#2 (widen beyond load) |
| A-06 | RADKIT004 (P-05a) | — | Should-v1 | V1-25 | N-42 (02 G-18) |
| A-06b | Other build-time manifest checks (P-05b) | — | Post-v1 (Should-v1 only if the owner widens V1-25) | none (V1-25 if widened) | new task |
| A-07 | Template package, the template CI job (§2.6) and publication by the guarded release workflow (P-08) | A-02, A-03, A-04 | Must-v1 | V1-21, V1-33 | TASK-035, TASK-128 |
| A-08 | Ship the §3 module AGENTS.md in the template; script the V1-22 command check for both years | A-07 | Must-v1 | V1-22 | new task |
| A-09 | Commit the §4 RAD·kit AGENTS.md; regenerate the Backlog.md managed block into it with `backlog agents --update-instructions` (not by hand) and remove it from `CLAUDE.md`; reduce `CLAUDE.md` to `@AGENTS.md` plus Claude specifics; update `backlog/config.yml:5`, `CONTRIBUTING.md:8` and the lockfile step in `CONTRIBUTING.md:27-30`; sweep skills | — | Should-v1 | V1-23 | new task |
| A-10 | Freeze the MSBuild surface, including what A-03 and A-06 add, in the V1-27 document | A-03, A-06 | Must-v1 | V1-27 | TASK-131 (widen) |
| A-11 | Author docs: 0-to-1 guide built on the template, manifest reference, packaging and publishing, inner loop (`developer-mode`, reload, Error recovery) | A-07 | Must-v1 | V1-40 | TASK-085 |
| A-12 | Fix author-facing drift: `module-naming.md:19,145,157`; 2026-only text in `testing.md` and `integration-testing.md`; `installation.md:67`; `SKILL.md:44-45`; IntegrationTests `csproj:80-83`; missing sample icons. Also rewrite two rule statements (CLAUDE.md, Recording Learnings rule 4): the inverted target-override reason in `.claude/rules/build.md:110-111` (G-27) and the `Validate()` claim for `..` in `.claude/rules/huml.md:47-48` (§2.4) | — | Should-v1 | V1-41 | new task |
| A-13 | IconHelper as a .NET tool (P-07) | — | Post-v1 (Should-v1 only if the owner widens V1-25) | none (V1-25 if widened) | new task |
| A-14 | Migrate the sibling family onto the template (remote, CI, LICENSE, lockfiles, icons; fix `README.md:14,25`) as the first dogfood and the GitHub-channel RC module | A-07 | Should-v1 | V1-16, V1-30 | TASK-129 |
| A-15 | Reproduce the same-GUID-in-two-folders case (G-20) before filing a bug | — | Per V1-31 once reproduced | V1-31 | new task if reproduced |
| A-16a | Reserve the `RadKit.*` prefix (P-09a) | OD-1 (TASK-114 ties the application to the project going public) | Should-v1 | V1-26 | TASK-114 |
| A-16b | Make package URLs resolve anonymously (P-09b) | OD-1 | Must-v1 | V1-34 | OD-1 (new task once decided) |

## Appendix - adversarial review log

### Drafting challenges (R-01–R-21)

The drafter's own challenges, kept as written; R-13 and R-14 were later corrected by the claim verification
below (C-137).

| # | Item challenged | Challenge | Disposition | Reason |
|---|---|---|---|---|
| R-01 | Recommend a GitHub template repo (simpler) | Fewer moving parts | Downgraded to a Post-v1 mirror | It cannot generate a GUID; the GUID is the identity key (`module-naming.md:19`; `UpdateStaging.cs:306-308`) |
| R-02 | Ship lockfiles inside the template | Locked restore from the first build | Refuted | `sourceName` renames projects the lockfiles list; generating them on first restore is safer (§2.3) |
| R-03 | The sibling's test project deploys test assemblies | Shares the SDK package | Refuted | The test csproj sets no `RadKitModule`, and package `build/` assets do not flow through a ProjectReference (`RadKit.Revit.SDK.props:5-9`). Only the narrower claim stands: building the tests builds and deploys the referenced module (inferred) |
| R-04 | `--filter "FullyQualifiedName~…"` is invalid under MTP (`CLAUDE.md:60`) | xunit.v3 MTP uses `--filter-class`/`--filter-method` | Refuted | xunit.v3 4.0.0 added VSTest-style `--filter` (<https://xunit.net/releases/v3/4.0.0>); RAD·kit pins 4.0.4 (`Directory.Packages.props:35`) |
| R-05 | Module repos can reuse RAD·kit's in-Revit harness | It already works | Refuted | It references Core and relies on `InternalsVisibleTo` (`RadKit.Revit.SDK.IntegrationTests.csproj:42-46`); P-04 is a new deliverable |
| R-06 | Generate an `.slnx` solution | Smaller file | Downgraded | Mapping the six configurations in `.slnx` was not verified; the six-configuration `.sln` is proven by the sibling (`RadKit.Module.PyRevitTools.sln:13-32`; TASK-121 AC#2) |
| R-07 | A version mismatch between the asset name and `module.huml` re-offers the update forever | Plausible | Downgraded to "no cross-check found" | No version comparison in `UpdateStaging.cs` (only the GUID, `:306-308`, and the gates, `:309-310`); runtime effect not observed |
| R-08 | Claude Code reads AGENTS.md by itself, so no import is needed | Recent Claude Code reads AGENTS.md | Downgraded | Only when no `CLAUDE.md` exists; with both, `CLAUDE.md` alone unless it imports `@AGENTS.md` (Claude Code memory docs) |
| R-09 | `-p:RadKitDeployModule=false` on the solution also stops the deploy of referenced projects | Global properties | Upheld, labelled "not run" | Standard MSBuild global-property behaviour; not executed in this audit |
| R-10 | module-naming GUID de-duplication claim is wrong | It is documented | Upheld | The scan adds a record per folder with a `module.huml` (`ModuleLoader.cs:101-111`); no GUID comparison in `LoadModule` (`:480-615`); registry entries are keyed by GUID (`:607-612`), so the effect of a duplicate is unverified |
| R-11 | Sample icons missing | Maybe generated at build | Upheld | `git ls-files src/modules` lists only `link_*`, `sync_*` and `star_*` PNGs; `**/icons/.generated` in `.gitignore` is a different folder |
| R-12 | P-04 (reusable harness) is Must-v1 | Could be Should | Upheld | V1-21's acceptance requires the template's in-Revit suite to pass on both years; the tagging rules make any task needed for a Must acceptance Must (00, "Tagging rules") |
| R-13 | P-05 (manifest checks) is Must-v1 | It prevents the most common failures | Downgraded to Should-v1; later split by C-137 (RADKIT004 Should-v1 as P-05a; the other checks Post-v1 as P-05b) | V1-25 is Should-v1; the template's generated manifest is consistent by construction |
| R-14 | IconHelper must ship before the template | Icons are part of the first button | Downgraded to Should-v1; later to Post-v1 by C-137 | The template ships pre-generated `star` PNGs (`src/modules/BetaModule/icons/`) |
| R-15 | The template should reference `Nice3point.Revit.Toolkit` | Convenience | Refuted | Core binds Toolkit from the Default ALC (`ModuleLoadContext.cs:20`; `RadKit.Revit.Core.csproj:61`); a module compiled against a newer one risks bind failures (inferred) |
| R-16 | `CONTRIBUTING.md` ".NET 8 SDK" is harmless | TFM is net8 | Upheld as drift | `global.json:3` pins 10.0.404 and CI reads it (`ci.yml:32-35`) |
| R-17 | Interim `Compress-Archive` packaging is accepted by staging | Untested | Upheld | `ResolveContentRoot` accepts exactly one leading folder and names `Compress-Archive` (`UpdateStaging.cs:320-335`); private dependencies excluded (TASK-126) |
| R-18 | GitHub source reads only 30 releases | Might page | Upheld | One request to `releases?per_page=30` (`src/RadKit.Revit.Core/Updates/GitHubReleasesSource.cs:92`); 00 V1-16 |
| R-19 | `developer-mode` change needs a restart | Might be live | Upheld | The watcher is created only in `OnStartup` when the flag is on (`App.cs:182-197`) |
| R-20 | The RAD·kit AGENTS.md can copy "every project targets `net8.0-windows`" from `CLAUDE.md:32` | It is the documented rule | Upheld as drift; the draft words it differently | `tools/RadKit.Revit.IconHelper/RadKit.Revit.IconHelper.csproj:3` targets `net8.0`; `build.md:25` states the same rule. Fix the rule text or the project in the A-09 change |
| R-21 | Release step "regenerate the sample modules' lockfiles on a version bump" | Samples reference the SDK too | Refuted | The 0.9.1 bump (`2ed7769`) changed only the SDK.Tests and IntegrationTests lockfiles; the samples' lockfiles list the SDK project with no version range (`src/modules/AlphaModule/packages.2026.lock.json:17-19`) |

### Claim verification (147 claims)

An independent adversarial verifier checked the 137 drafted claims (C-001–C-137) and added 10 findings on
unsafe or inaccurate instructions in the AGENTS.md drafts (EXTRA-1–EXTRA-10). Every item below was re-checked
against the cited file, task or documentation before the text was corrected; "inferred" marks a runtime effect
that was reasoned from code, not run.

| ID | Claim | Disposition | Correction | Evidence |
|---|---|---|---|---|
| C-005 | Without the template, a naming mismatch (namespace, DLL, `assembly`, `entry-type`, `id`) "surfaces only when Revit loads the module" (Summary; §2.1) | Downgraded | Naming deviations (namespace, `id`, DLL name) are never reported. Only an `assembly` that differs from the DLL file name, or a wrong `entry-type`, fails, as Error at load. A copied GUID is not detected at scan (effect unverified, G-20). Summary and §2.1 rewritten | `docs/conventions/module-naming.md:145-151`; `ModuleLoader.cs:101-111,540-541`; `ModuleManifest.cs:159-164` |
| C-042 | `id` must be a plain name; separators or `..` fail validation (§2.4 `--module-id`; §3 fields table) | Downgraded | `Validate()` rejects separators and rooted values only. A bare `.` or `..` passes; the shadow copy appends a timestamp, so it does not escape; only path containment at a fresh install catches it, by quarantine. §2.4 and the §3 `id` row corrected; the overstated `.claude/rules/huml.md:47-48` added to A-12 | `ModuleManifest.cs:155-158`; `PathContainment.cs:24-34`; `ShadowCopyHelper.cs:44-45`; `UpdateStaging.cs:477-481` |
| C-063 | "Revit may show 'the publisher could not be verified' for unsigned builds … Every test reporting Timeout … means that prompt" (§3 Test) | Downgraded | The prompt concerns the RAD·kit add-in (Revit checks the `.addin` entry assembly, Bootstrap); Core loads modules itself, so a module's own signature is irrelevant. The rule says "almost always". §3 text and G-24 corrected | `.claude/rules/build.md:66-69`; `.claude/rules/integration-testing.md:43-46`; `docs/installation.md:23-24`; `tools/run-integration-tests.ps1:16-20` |
| C-072 | A year literal in `modules-directory` breaks the loop; "builds always deploy to the `{year}` folder" (§1.2 step 7; G-16; §3 dev loop) | Downgraded | Any non-default `modules-directory` diverges from the deploy target unless `RadKitModulesDir` is set to match: a year literal breaks only the other year, a custom folder breaks both | `App.cs:176-178`; `RadKit.Revit.SDK.targets:15,62`; 00 V1-03 |
| C-073 | "A module in Error cannot be recovered in-session"; restart Revit (§1.2 step 6; G-28; §3 dev loop) | Refuted | Core's **Reload Modules** button recovers it: `ReloadAll` unloads the Active modules, then `LoadAllWithoutStartup` clears the records and loads every folder fresh, Error ones included. Only the dev watcher and per-module `ReloadModule` (Active records only) skip Error modules; an unload-timeout Error ("restart Revit") still needs a restart. V1-49 stays Should-v1 for the prompt-driven path | TASK-105 description ("The only recovery is the Reload Modules button (full rescan) or a Revit restart"); `ModuleLoader.cs:86-91,143-200`; `App.cs:386-391`; `.claude/rules/loader.md:52-54` |
| C-095 | "Package targets import after the project body, so the module's target would silently override the package's" (G-27) | Refuted | Inverted. MSBuild keeps the last definition of a target, and package targets arrive through `Sdk.targets` → `Microsoft.Common.targets` (project-extension targets), after the project body, so a same-named csproj target is silently discarded and the package's runs. "Never define one" stands. G-27 rewritten; `.claude/rules/build.md:110-111` has the same pre-existing inversion and is added to A-12 | MS Learn, [Extend the build process](https://learn.microsoft.com/en-us/visualstudio/msbuild/how-to-extend-the-visual-studio-build-process); `.claude/rules/build.md:110-111` |
| C-137 | V1 tags in §2.5 and §5 (P-05, P-06, P-07, P-09; A-05, A-06, A-13, A-16) | Downgraded | P-07/A-13 → Post-v1: no criterion's acceptance needs it (Should-v1 only if the owner widens V1-25). P-05 split: P-05a/A-06 RADKIT004 Should-v1 V1-25; P-05b/A-06b other manifest checks Post-v1. P-09/A-16 split for one tag each: P-09a/A-16a prefix (Should-v1, V1-26), P-09b/A-16b anonymous URLs (Must-v1, V1-34). P-06/A-05: TASK-125 AC#2 covers load only and must be widened to stage, apply and reconcile. Summary, S-15 and §1.2 step 4 follow | `00-v1-definition.md:99,100,108,163-175` (V1-25, V1-26, V1-34, tagging rules); TASK-125 AC#1–2 |
| EXTRA-1 | Module draft NEVER: "the SDK's targets import after the project body, so yours would silently replace them" | Refuted | Same inversion as C-095. Reason replaced: the SDK's targets are imported after your project and MSBuild keeps the last definition, so your same-named target is silently ignored; extend with a distinct name and `AfterTargets`/`BeforeTargets` | MS Learn (as C-095); `.claude/rules/build.md:110-111` |
| EXTRA-2 | Module draft NEVER: `System.*`/`Microsoft.*` assemblies "always come from RAD·kit Core and Revit" | Downgraded | They come from the Default ALC (the .NET runtime Revit hosts plus Revit's and Core's assemblies): `Load` returns null for those prefixes and never resolves a module-local copy. Added the missing warning that a private NuGet dependency in those namespaces the host lacks cannot load from the module folder (inferred, not run). Corrected in the NEVER line, a new gotcha, G-04 and P-02 (TASK-126's planned exclusion would bake it in) | `ModuleLoadContext.cs:16-24,43-51`; TASK-126 description |
| EXTRA-3 | RAD·kit draft "Build and verify": regenerate lockfiles with `dotnet restore RadKit.Revit.sln` only | Downgraded | AlphaModule and BetaModule sit outside the sln, have per-year lockfiles listing the Revit API pins, and CI restores them `--locked-mode`. The bullet now restores them too. Release step 2 stays sln-only for a version bump alone (R-21) and points to the full step when a package changes. The same gap in `CONTRIBUTING.md:27-30` is added to §4.1 and A-09 | `.github/workflows/ci.yml:68-73`; `.claude/rules/build.md:74-75`; `src/modules/AlphaModule/packages.2026.lock.json:5-16` |
| EXTRA-4 | §4.1/A-09 move the Backlog workflow from `CLAUDE.md` into AGENTS.md by hand | Downgraded | `CLAUDE.md:171-193` is a CLI-managed block (START/END markers, version 1.55.3). Regenerate it in AGENTS.md with `backlog agents --update-instructions` (interactive; select AGENTS.md) and remove it from `CLAUDE.md`, markers intact. §4.1, the §4.2 Backlog section and A-09 corrected; the CLI's file-selection behaviour was not run | `CLAUDE.md:171-193`; `backlog agents --help` |
| EXTRA-5 | Module draft Create: `dotnet new radkit-submodule -n {NewSubModule}`, then `dotnet sln add` of the module csproj | Downgraded | The sub-module template had no parameters, yet the next line needs `{Author}` and `{Family}`. The command now passes `--author`/`--family` (new §2.4 paragraph), adds the `.Tests` project too, and tells the author to check that all six configurations are mapped; whether `dotnet sln add` maps them is unverified | `.claude/rules/build.md:35-36`; §2.4 |
| EXTRA-6 | Module draft gotcha: "a camelCase key (`entryType`) is silently not mapped" | Downgraded | For a required key the effect is not silent: `entry-type` stays empty and validation fails the module. The dangerous silent case is an optional gate such as `minCoreVersion` or `maxRevitVersion`. Gotcha reworded | `ModuleManifest.cs:159-164`; `.claude/rules/huml.md:39` |
| EXTRA-7 | §2.3 HelloCommand gets the UI service with `Services!.GetService<IRadKitUiService>()` | Downgraded | `GetService` returns `T?`; passing it to the core's non-nullable parameter is CS8604, a build error under `TreatWarningsAsErrors` (inferred, not compiled). The shell now uses `Services?.GetService<…>()` and returns `Result.Failed` when it is null | `IRadKitServiceProvider.cs:40`; `Directory.Build.props:13-14`; `docs/conventions/command-authoring.md:34` |
| EXTRA-8 | Module draft gotcha: "new buttons … appear at the panel end; stack, dropdown and slideout changes need a restart" | Downgraded | New buttons append inside the slideout when the panel declares one. Restart-only changes are new children in an existing stack, dropdown reordering, removed dropdown separators and slideout membership changes. Gotcha and G-26 reworded | `.claude/rules/huml.md:84-87` |
| EXTRA-9 | RAD·kit draft "Do not" list omits Core's WPF-UI rule | Downgraded | Added: never add `ExcludeAssets="runtime"`/`Private="false"` to Core's WPF-UI reference; `Wpf.Ui.dll` must deploy beside Core so modules can share it. Both drafts teach that pattern for modules, so generalising it to Core is a realistic mistake | `.claude/rules/build.md:122-124`; `RadKit.Revit.Core.csproj:55-60` |
| EXTRA-10 | §2.3 labels `Directory.Build.props` "Copy" | Downgraded | Status is now "Adapt": copy only the listed lines and leave out the signing-props import, `<Version>`, `RevitDir` and RAD·kit's pack metadata | `Directory.Build.props:5,11,38,63-69` |

**Upheld: 130** (all drafted claims other than the seven above); no correction required. The verifier attached
qualifiers to some Upheld claims; six were folded into the text: C-002 (`fileRename`/`replaces`, §2.1), C-004
(identity citations, §2.1), C-014 (`f6ed32f` is on a branch, not `master`, minus one entry, §2.3), C-036 (the
AGENTS.md behaviour is a default, §4.1), C-078 (start from an empty artifacts folder, §3) and C-088 (modules
without a RevitAPI reference are not checked, G-23). C-046's qualifier is covered by C-137; those on C-087,
C-102 and C-113 concern citations or wording this document does not use. Counts are taken from the verdict
records (130 Upheld, 14 Downgraded, 3 Refuted); the verifier's prose summary gives 129 Upheld and 6 Downgraded
for the drafted claims, which does not match its own records.
