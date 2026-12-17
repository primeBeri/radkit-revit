# Compatibility — RAD·kit 1.x

What 1.x freezes under SemVer, and what enforces each freeze. From 1.0.0 a change to a frozen surface
needs a major version. Versioning itself (where the number lives, the SDK's pinned `AssemblyVersion`):
`versioning.md`.

| Surface | Section | Enforced by |
|---|---|---|
| SDK and SDK.Testing public API | [Public API](#public-api) | `PublicAPI.*.txt` with RS0016/RS0017, and the version policy (build errors); `InterfaceGrowthTests` |
| `module.huml`, `config.huml`, the machine `config.huml` and the update sidecar | [Schemas](#schemas) | `HumlGoldenCorpusTests` |
| MSBuild knobs, targets and RADKIT codes | [MSBuild surface](#msbuild-surface) | `tools/ci/Test-ConsumerModule.ps1` in every CI leg (RADKIT000-003, the payload, the zip, RADKIT008-009); `tools/ci/Test-ModulePack.ps1` (`RadKitPack`); review for the rest |
| Bootstrap to Core | [Bootstrap to Core](#bootstrap-to-core) | `BootstrapContractTests`, `CoreHandOffTests`, `CoreStagedUpdateTests` |
| Asset names | [Asset names](#asset-names) | `UpdateAssetNameTests`, `CoreBundleAssetNameTests` |
| In-Revit test plumbing | [In-Revit test plumbing](#in-revit-test-plumbing-sdktesting) | Its public API is in the baseline; the knobs as for MSBuild |

## Public API

`RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing` each commit two files beside their `.csproj`
(Microsoft.CodeAnalysis.PublicApiAnalyzers, wired by `src/RadKit.PublicApi.targets`):

- **`PublicAPI.Shipped.txt`**: the public API of the release `RadKitApiBaselineVersion` names
  (`Directory.Build.props`). Today that is 0.9.1, generated from the commit its published packages name (97c0d47).
  0.9.1 was published for 2025 and 2026 only; the SDK has no per-year API, so the same files serve 2027.
- **`PublicAPI.Unshipped.txt`**: every change since. A new public member that isn't listed fails the build
  (RS0016: add its line). A removed or changed one fails it too (RS0017: add the old line with a `*REMOVED*`
  prefix). A review sees each API change as a diff to these files. Shipped changes only at a release (below):
  review rejects any other edit to it, since deleting a line there would hide a removal from both checks.

The **version policy** (target `RadKitCheckApiVersionPolicy`, both projects) then checks that the version being
built can carry what Unshipped records:

| Unshipped records | Allowed in | Why |
|---|---|---|
| additions | a new minor or major over the baseline | The SDK's `AssemblyVersion` is `{major}.{minor}.0.0`, so a module built against a patch release binds on an older Core of the same minor and fails with `MissingMethodException` (`versioning.md`) |
| removals or changes (`*REMOVED*`) | a new major | A module built against the baseline fails on it with `MissingMethodException` or `TypeLoadException`. The rule holds in 0.x too, for the same reason. A nullability-only change (`string!` to `string?`) records as a removal plus an addition, so it needs a major too, though it breaks no compiled module |

A `Version` equal to the baseline is a release not yet bumped, and passes; prerelease tags are ignored, so
`1.0.1-rc.1` and `1.0.1-dev` count as a patch. **From 1.0.0 on, the pull request that adds API fails** (the
owner's choice of 2026-12-10, decision-031): straight after each stable release, master's `Version` moves to the
next patch with a `-dev` tag (below), so an addition fails until the same pull request moves `Version` to the next
minor (`1.1.0-dev`), and a removal until it moves it to the next major. The decision is made with the change, not
at release time. Before 1.0.0 nothing changes: master stays at the baseline (0.9.1) until it goes to
`1.0.0-rc.1`, a new major, which carries everything.

A baseline older than the last release fails too: `X.Y.Z` with `Z > 0` needs a baseline in `X.Y`, and `X.Y.0`
with `Y > 0` one in `X`. That catches a skipped release step, which would otherwise switch every check above off
silently. A `Version` below the baseline fails, as does a baseline with a prerelease tag or a missing Unshipped
file. Each error names the release, the baseline and this section. `tools/ci/Test-CiGuards.ps1` self-tests the
policy in CI.

**At each stable release** (after its tag; a release candidate doesn't move the baseline): move Unshipped's lines into Shipped (dropping the `*REMOVED*` lines and
the Shipped lines they name), leave Unshipped holding only `#nullable enable`, and set
`RadKitApiBaselineVersion` to the released version. At 1.0.0 this is the 1.x baseline (AC#4 of TASK-131). In the
same pull request, set `Version` to the next patch with a `-dev` tag (after 1.0.0: `1.0.1-dev`); dev builds and
local packs then report that prerelease number.

### Interface growth

Authors may implement **every public SDK interface**, so each grows only in ways that keep an existing
implementation compiling and loading. In 1.x, add a member to one only as a **default interface member** or as an
**extension method**, never as a plain abstract member. The same holds for abstract members of
`RadKitCommandBase` (add `virtual` ones instead). The API baseline can't tell the two apart, so
`InterfaceGrowthTests` pins every abstract member of a public SDK type (read from metadata) and fails on a new one.
Giving an existing abstract member a default body is growth too, and needs a minor version like an addition: old
modules keep loading, but a module built on the new SDK may omit the member and then fails with `TypeLoadException` on
an older Core of the same minor. Neither the API baseline nor the version policy sees it; the test's message says so.
A new member of `RadKitCommandBase` keeps old binaries loading, but a command that already declares a member of
that name gets CS0108 on its next build (an error under warnings-as-errors): name the clash in the release notes.
1.0 adds `Ui` (TASK-185): rename or delete a command's own `Ui` helper.
1.0 also moves `IOutputChannel`'s implemented member to `WriteElementLink(long)`, the `ElementId` overload becoming
a default that forwards to it (TASK-186): an implementer built against 0.9 must implement the `long` overload.
1.0 adds `GetSettings<T>`/`SaveSettings<T>` to `IRadKitServiceProvider` as default members (TASK-086): an
implementer that does not override them keeps no settings.
1.0 adds `GetSettings<T>(string)`/`SaveSettings<T>(T, string)` to `IRadKitServiceProvider` as default members
(TASK-279): an implementer that does not override them keeps no named settings and does not check the name.
1.0 adds `ModifierKeys` to `IRevitCommandContext` as a default member returning `None` (TASK-351): a test double that
does not override it reports a plain click.

| Interface | Why an author implements it |
|---|---|
| `IRadKitModule` | Every module's entry type. Only `OnLoad` is required; the other three hooks are default interface members (TASK-185) |
| `IRadKitCommandInitializer` | A command that doesn't derive from `RadKitCommandBase` but wants the proxy's services (decision-025) |
| `IRadKitLogger`, `IOutputChannel`, `IProgressScope` | Test doubles, or adapters to another logger or output |
| `IRadKitServiceProvider`, `IRadKitUiService`, `IRevitCommandContext` | Test doubles beyond SDK.Testing's fakes |

## Schemas

`module.huml` and `config.huml` are parsed by Huml.Net into `ModuleManifest` (SDK) and `CoreConfig` (Core). The
**update sidecar**, an optional `{asset}.huml` beside a module zip in a path source, is parsed into
`UpdateSidecar` (`guid`, `id`, `version`, `release-notes`, `min-core-version`, `min-revit-version`,
`max-revit-version`); a sidecar that fails to parse leaves the asset to its name alone. A RAD·kit bundle may have one
too, `RADkit.bundle-{version}.huml`, parsed the same way, of which only `release-notes` is read (TASK-170).
The **machine config** (`%PROGRAMDATA%\RadKit\Revit\config.huml`, TASK-175) is parsed into `MachineConfig`
(`sources`, `updates`); any other key is skipped. Unlike other enums, an unknown `updates:` value **fails closed** (the
policy is `off`), because an administrator's policy is meant to restrict
([core-config](core-config.md#machine-config)). A value added to `updates:` in 1.x therefore turns updates off on
older 1.x Cores: add one only if that is acceptable, else in a major.
A module's `settings.huml` (TASK-086) holds the module's own keys, so the module owns its schema; RAD·kit promises
the mapping: kebab-case keys, unknown keys ignored, a wrong-typed value keeping its default
(`docs/conventions/module-settings.md`). The same holds for a named file, `settings.{name}.huml` beside it (TASK-279):
its path and the name rule (1 to 64 ASCII letters, digits, `-` or `_`, case-insensitive) are frozen. A 1.x Core may
accept more names, never fewer, and never moves the files.
In 1.x a key may be **added**, as optional with a default that keeps today's behaviour. A key is never removed or
renamed, never changes type, and never changes its default. An unknown enum value keeps falling back as it does
today (the lenient converters, `.claude/rules/huml-schema.md`), and a file that parses today keeps parsing to the same result.

`HumlGoldenCorpusTests` pins the parse results of every `module.huml` in the repository, a manifest that sets
every key on every button and item type, the full-featured, minimal, log-level, lenient-enum and malformed test
manifests, the first-run `config.huml` Core writes, a config with every key, a machine config with every key, and a
sidecar with every key
(`src/RadKit.Revit.SDK.Tests/GoldenCorpus/`). A model change or a Huml.Net upgrade that
alters any result fails it. To accept an intended change, run the class once with `RADKIT_UPDATE_GOLDEN=1` and
commit the changed files with the reason. The corpus becomes final with the stable Huml.Net adopted before the
freeze gate (TASK-153, decision-008).

## MSBuild surface

Module projects consume the SDK package's `build/` files. Their names and meanings are frozen; RAD·kit may add
knobs and codes.

| Kind | Name | Meaning |
|---|---|---|
| Property | `RadKitModule=true` | Opts a project in to the module build (validation, payload, deploy) |
| Property | `RadKitModuleRevitYear` | The Revit year the module targets; defaults from `RevitYear`, then the SDK package's year |
| Property | `RadKitModulesDir` | The deploy root: the module goes to `{root}\{AssemblyName}`. Default `%APPDATA%\RadKit\Revit\{year}\Modules` |
| Property | `RadKitDeployModule=false` | Build only, no deploy copy |
| Property | `RadKitSkipRevitApiCheck=true` | Skips RADKIT001 and RADKIT002 |
| Property | `RadKitPackModule=true` | Also packs this year's `{id}-{version}-revit{year}.zip` after the build (TASK-182) |
| Property | `RadKitPackageOutputPath` | Where zips go. Default `{project}\bin\RadKitPackages\` |
| Property | `RadKitPackYears` | The years `RadKitPack` builds. Default: the supported years (today `2025;2026;2027`), minus years outside `min-revit-version`/`max-revit-version` |
| Property | `RadKitPackConfiguration` | The configuration `RadKitPack` builds each year with. Default `Release` |
| Property | `RadKitPackReleaseNotes` | A text file of release notes, relative to the project folder. Each pack then writes a `{id}-{version}-revit{year}.huml` sidecar beside its zip, with the notes and `module.huml`'s `guid`, `id`, `version` and compatibility fields, as a `path` source reads it (TASK-249). Unset, nothing is written |
| Target | `RadKitPack` | The one command: `dotnet build <module>.csproj -t:RadKitPack` packs every year, each in its own build that receives only `-c $(RadKitPackConfiguration) -p:RevitYear={year} -p:RadKitPackModule=true -p:RadKitDeployModule=false`, `RadKitPackageOutputPath`, `RadKitPackReleaseNotes` and, when set, `RestoreLockedMode=true`. A module's per-year settings must therefore follow `$(RevitYear)`, not the configuration name |
| Targets | `RadKitValidateModule`, `RadKitCheckModulePayload`, `RadKitDeployModule`, `RadKitPackModuleZip` | Their names are frozen, so a module may hook them with `BeforeTargets`/`AfterTargets`. Don't define a target of the same name: the later definition wins, so one in the `.csproj` is silently replaced by the package's (imported after the project body), and one in `Directory.Build.targets` (imported later still) replaces the package's |
| Target | `RadKitResolveModulePayload` | Produces `@(RadKitModulePayload)`, the module folder's contents, each with `RadKitPayloadPath` metadata (its folder inside the module). Deploy and packaging consume it |
| Code | `RADKIT000` | The module's Revit year can't be determined |
| Code | `RADKIT001` | No `Nice3point.Revit.Api.RevitAPI` reference |
| Code | `RADKIT002` | The Revit API reference's year differs from the module's |
| Code | `RADKIT003` | The SDK package's year differs from the module's |
| Code | `RADKIT004` | A warning: `module.huml`'s `min-core-version` is below the SDK package's major.minor |
| Code | `RADKIT005` | A payload file is named like a contract assembly (`RevitAPI*`, `Wpf.Ui*` and the like) |
| Code | `RADKIT006`, `RADKIT007`, `RADKIT012` | SDK.Testing's in-Revit checks, [below](#in-revit-test-plumbing-sdktesting) |
| Code | `RADKIT008` | A DLL being packed references another year's `RevitAPI` or `RevitAPIUI` |
| Code | `RADKIT009` | `module.huml` is missing, or its top-level `id` and `version` don't make a zip name that sources parse back to them |
| Code | `RADKIT010` | `RadKitPack` has nothing to pack: the project is not a module, or no year is left |
| Code | `RADKIT011` | A file being packed holds the build machine's path: the project folder or the user profile. A warning for a file from a NuGet package (it names the package), an error for any other file |
| Code | `RADKIT013` | `RadKitPackReleaseNotes` names a file that does not exist |

`RadKitModule` also sets `CopyLocalLockFileAssemblies=true`; a module may rely on it. **A name not in this table is
internal** and may change in 1.x: `_`-prefixed names always, and also `RadKitSdkRevitYear` (the package sets it)
and `ModuleDeployDir`.

Each CI leg builds `tools/ci/fixtures/consumer-module` against the SDK package it just packed, outside the
repository and with only package references (`tools/ci/Test-ConsumerModule.ps1`). The module must build and deploy
a payload holding its assembly and manifest and no contract assembly; four negative cases must each fail with
exactly RADKIT000, RADKIT001, RADKIT002 or RADKIT003. It then packs the year's zip (its name, entries equal to the
deploy payload, a private dependency with its `.deps.json`) and fails one case each with RADKIT008 and four with
RADKIT009. Run it locally after `tools/pack-sdk.ps1 -RevitYears {year}`. `tools/ci/Test-ModulePack.ps1` (bundle job)
runs `RadKitPack` on AlphaModule for every year, into a folder with a comma and a space, and checks RADKIT010 and
RADKIT011 (an error for the module's own DLL, a warning for a package's file) and that `RadKitPackReleaseNotes` reaches
each year's build. `PackSidecarTests` (headless) reads the sidecar back through the `path` source and checks RADKIT013. It and `Test-ModuleTemplate.ps1` (outside git) also read each zip's DLL PDB paths and PDB documents, which
must all be mapped to `/_/` (`tools/ci/MachinePaths.ps1`, TASK-280).

## Bootstrap to Core

`RadKit.Revit.Bootstrap.dll` is the `.addin` entry assembly. A Core self-update replaces everything in the
install directory **except** the Bootstrap, which is loaded while the update applies. So every later 1.x
Core either starts on a 1.0 Bootstrap or is refused by it with a logged reason (the minimum Bootstrap,
below). Bootstraps built before TASK-165 (0.9.x) never read that declaration and apply any Core.

| Frozen for 1.x | Value | Enforced by |
|---|---|---|
| Entry type | `RadKit.Revit.Core.App` in `RadKit.Revit.Core.dll`, an `IExternalApplication` created through its public parameterless constructor | `BootstrapContractTests` (read from Core's metadata) |
| Hand-off | Core loads into the load context that holds the Bootstrap; Core's dependencies resolve from the install directory into that context. In Default only RAD·kit's own requests are served | `CoreHandOffTests` |
| Staging root | `%APPDATA%\RadKit\Revit\{year}\Staging` (an unknown year: `%APPDATA%\RadKit\Revit\Staging`), built by `RadKitPaths` with every other year-scoped path (TASK-180) | `BootstrapContractTests`, `RadKitPathsTests` (both copies) |
| Staging layout | `core\` (the staged Core), `core.apply\` (the apply's journal and backup), `quarantine\` (`core-{unix-ms}` for Core; Core keeps the 3 newest, so a Bootstrap must keep that name and never rely on an older entry), `bootstrap.log`, `bootstrap.status` | `BootstrapContractTests` |
| Apply journal | `core.apply\journal.txt`, lines `step=begin`, `step=backup-done`, `step=copy-done`, `step=start-failed`, `step=confirmed`, and after `step=begin` an `applied={version}` line naming the Core version installed (TASK-262; absent when it could not be read), a `bootstrap={module version id}` line naming the Bootstrap that wrote the journal (TASK-262), and one `delete={file name}` line per file the apply will try to delete (TASK-117); a reader of steps skips other lines. The backup is kept from `copy-done` until Core's `OnStartup` returns Succeeded; `confirmed` is journalled before the backup is deleted. A journal ending `copy-done` (no confirmation) or `start-failed` is restored at the next start, before Core loads. Neither that restore nor the one after `backup-done` happens when RAD·kit was reinstalled since: another Bootstrap reads the journal (an update never replaces the Bootstrap), or the installed Core reads as a version the apply could not have left (after `copy-done`, other than `applied=`; after `backup-done`, neither `applied=` nor the backup's). The install is then kept, the backup discarded, and a staged payload left behind quarantined (TASK-262). `confirmed` means Core loaded and returned, not that every start-up step worked: a later Core may return a result other than Succeeded to ask for the rollback (TASK-164) | `BootstrapContractTests`, `CoreStagedUpdateTests` |
| Owned-file manifest | `RadKit.deployed-files.txt` in the install directory and in each payload (`Contents/{year}/`): the bare names of the files that Core install places, one per line, written by Core's build and by the dev deploy (TASK-112). The apply deletes a file only when the installed copy lists it, the staged copy and the payload do not, and the listed name is the file's own name in the install directory (a bare name; no trailing dot or space, no 8.3 alias), other than `RadKit.Revit.Bootstrap.dll`, any `*.addin` and the manifest; without both copies it deletes nothing. Each deletion is journalled and backed up before `step=backup-done`, so every restore brings it back. The installed copy is then rewritten as the staged copy's names that the payload placed, plus any file that could not be deleted now, which the next update retries (TASK-117) | `BootstrapContractTests` (the name, in both copies), `CoreStagedUpdateTests`, `pack-bundle.ps1` (the list matches the payload) |
| Status file | `bootstrap.status`, one line per outcome the user is shown: `{ISO 8601 time}\t{info\|warning}\t{text}`. The Bootstrap appends; Core claims and shows them once at its start (TASK-164) | `BootstrapContractTests`, `CoreSelfUpdateTests` |
| Version order | A staged Core whose informational version (SemVer, `+build` ignored) is not above the installed Core's is quarantined. No installed Core, or an unreadable one, is not compared (TASK-164) | `CoreStagedUpdateTests` |
| Staging lock | A per-user named mutex, `Local\RadKit.Revit.Staging.` and the first 16 bytes, in upper-case hex, of the SHA-256 of the staging root's full path (upper case, no trailing separator). From this release's Bootstrap on, while it is held (after a 5 s wait), or another Revit with the same executable runs, or the installed Core is open elsewhere, the Bootstrap neither recovers, applies nor quarantines a staged Core (TASK-172). Core does not rely on it: a 0.9.x Bootstrap kept by a self-updated install does none of this | `StagingLockTests` (the name, pinned), `CoreStagedUpdateTests` (held through Core's copy) |
| Year check | A staged `RadKit.Revit.Core.dll` must reference `RevitAPI` of major version `year - 2000` | `CoreStagedUpdateTests` |
| Minimum Bootstrap | Core may declare `[assembly: AssemblyMetadata("RadKit.MinBootstrapVersion", "major.minor.patch")]`. A Bootstrap below it, or one that cannot read the value, quarantines the staged Core with the reason in `bootstrap.log`. No declaration means no floor | `CoreHandOffTests`, `CoreStagedUpdateTests`, `BootstrapContractTests` (Core's value against its own Bootstrap) |
| .NET floor | Below .NET 10 the Bootstrap shows "RAD·kit needs Revit 2025.5 / 2026.5 or later" and starts nothing. The Bootstrap stays `net8.0-windows` on 2025 and 2026 so it can say so | `CoreHandOffTests` |
| No binding | Core references no Bootstrap type. Code both need is linked source (`src/Shared/`), compiled into each | `BootstrapContractTests` (fails on a Core AssemblyRef to the Bootstrap) |

Raising `RadKit.MinBootstrapVersion` (Core's csproj) is the only way a 1.x Core can need more from the
Bootstrap than 1.0 gave it, and it costs users a reinstall: older Bootstraps quarantine the update. Treat it
as a last resort, and as a breaking change for the users it strands. **Precondition, met from 1.0:** Core's
stager refuses a bundle whose floor is above the running Bootstrap (TASK-164), so a user is told to install the
release rather than offered, staged and quarantined the same Core at every check.

The Bootstrap's version is its `AssemblyVersion`, which carries major.minor.patch
(`BootstrapContractTests`); a prerelease Bootstrap (1.0.0-rc.1) counts as its release (1.0.0).

The Bootstrap's public `CoreStagedUpdate` statics (`DefaultStagingRootFor`, `StagedCoreDirFor`,
`RevitApiReferenceMatchesYear`) stay for Cores built before TASK-165, which call them.

## Asset names

Every update source (a `path` folder or share, a GitHub repository) finds what it offers by file name
alone, so both rules are frozen: a module or a RAD·kit release published under 1.0's rules stays
findable by every 1.x Core, and a 1.x release named by them is found by 1.0.

| Frozen for 1.x | Rule | Enforced by |
|---|---|---|
| Module asset | `{id}-{version}-revit{year}.zip`: parsed from the right, so `{id}` may contain hyphens and `{version}` a prerelease tag (`foo-1.2.0-beta.1-revit2026.zip`), but not one with a hyphen before a digit: `foo-1.0.0-rc-1` reads as id `foo-1.0.0-rc`, version `1`, so RADKIT009 refuses to pack it. `{version}` is a semantic version of one to three numbers, `{year}` four digits; `.zip` and `-revit` match in any case. `{id}` and `{version}` must equal the module's `module.huml` values | `UpdateAssetNameTests` |
| RAD·kit bundle | `RADkit.bundle-{version}.zip`, in any case. Disjoint from the module rule: neither name parses under the other rule | `CoreBundleAssetNameTests` |
| RAD·kit years marker | `RADkit.bundle-{version}-revit{year}-{year}….years`, years of four digits, ascending. Published beside the bundle in its GitHub release; a check reads the bundle's Revit years from the name, with no download, and leaves out a bundle without the running year. A release with no marker is offered and refused at staging, as before | `CoreBundleAssetNameTests` |

On GitHub the asset's file name, not the release tag, carries the version, and releases marked
prerelease or draft are skipped. A `.zip` that parses under neither rule is ignored, and each check logs
one Information line naming it. A path source reads `{asset}.huml` beside a module zip or a RAD·kit bundle as that
asset's sidecar ([Schemas](#schemas)); any other file beside the assets (checksums, and `.huml` files on GitHub) is expected and
ignored silently.

## In-Revit test plumbing (SDK.Testing)

Seeded by TASK-184. Its public API is in SDK.Testing's baseline ([Public API](#public-api)).

| Surface | What is frozen |
|---|---|
| MSBuild properties | `RadKitInRevitTests=true` opts a test project in to **ricaun.RevitTest-based** in-Revit tests (a different runner would get its own knob); `RadKitSkipInRevitPackageCheck=true` skips RADKIT006 and RADKIT007; `RadKitSkipRevitApiCheck=true` skips RADKIT012 |
| Diagnostic codes | `RADKIT006` (NUnit is not the version the in-Revit runner accepts; 3.13.3 for ricaun.RevitTest 1.x), `RADKIT007` (a required test package is missing), `RADKIT012` (the project's RevitAPI reference is another Revit year than its SDK.Testing package). Which NUnit version and packages they require follows the runner and is not frozen |
| Output layout | the sample models under `RadKitSamples\` beside the test assembly |
| Defaults it applies | `RunSettingsFilePath` (Viewer mode) unless set; `NUnit.Open` and `NUnit.Close` metadata unless set; `RevitCommandRunner.Run` refuses saves unless `CommandRunOptions.AllowSaves` (TASK-322) |
| Public API | `RevitCommandRunner`, `CommandRun`, `CommandRunOptions`, `SampleModels`, `RevitSaveGuard`. `CommandRunOptions` grows only by new `init` properties, so 1.x additions don't break binaries |
