# AGENTS.md

Guidance for coding agents and people working in this RAD·kit module repository. The RAD·kit template
(`dotnet new radkit-family`, RAD·kit SDK RADKIT_SDK_VERSION) generated it. `CLAUDE.md` only imports this file
(`@AGENTS.md`), so keep every rule here.

## Purpose

This repository holds **TemplateFamily**, RAD·kit modules for Revit (RADKIT_YEAR_LIST). Each module is a
`net10.0-windows` assembly plus a `module.huml` manifest. RAD·kit Core loads each one into its own collectible
`AssemblyLoadContext` inside Revit, builds its ribbon from the manifest, and updates it from a folder, a UNC share
or a GitHub release. RAD·kit itself is not in this repository: here you write commands and their logic.
Framework docs: https://github.com/primeBeri/radkit-revit/tree/master/docs/conventions

## Layout

```text
global.json                 .NET SDK pin; Microsoft.Testing.Platform runner
Directory.Build.props       configurations, RevitYear, per-year obj and lockfile, warnings as errors, RadKitPackYears
Directory.Packages.props    every package version; per-year Revit API pins; RadKitSdkVersion
TemplateAuthor.Modules.TemplateFamily.slnx
TemplateAuthor.Modules.TemplateModule/              a module: csproj, module.huml, entry, Commands/, icons/
TemplateAuthor.Modules.TemplateModule.Tests/        headless xUnit; never names a Revit type
TemplateAuthor.Modules.TemplateModule.RevitTests/   in-Revit NUnit (its own global.json), if generated
.github/workflows/ci.yml    build, test and pack every year; format check
.github/workflows/release.yml   a tag {id}/v{version} publishes that module's zips as a GitHub release
```

## Create

Every command in this file runs from the repository root as written; a check in RAD·kit's CI runs each one in a
freshly generated repository, except the one block marked as needing Revit.

The template this repository came from, and a new repository beside this one:

```powershell
dotnet new install RadKit.Revit.Templates::RADKIT_SDK_VERSION --force   # --force: also when already installed
dotnet new radkit-family -n Other --org TemplateAuthor -o ../radkit-module-other
```

Each module is built, tested, versioned and released on its own. In a family repository (not a standalone one,
which holds one module), add one with the template, never by copying a folder (a copy keeps the old module's GUID).
Give `--years` the repository's years or a subset (CI packs a module only for the years in its range), then restore
each year to write the new projects' lockfiles, and commit them:

```powershell
dotnet new radkit-submodule -n Export --org TemplateAuthor --family TemplateFamily --years RADKIT_YEAR_ARGS   # adds it to the .slnx
foreach ($y in RADKIT_YEAR_LIST) { dotnet restore TemplateAuthor.Modules.TemplateFamily.slnx -p:RevitYear=$y }
```

## Build (every year)

```powershell
foreach ($y in RADKIT_YEAR_LIST) {
  dotnet restore TemplateAuthor.Modules.TemplateFamily.slnx -p:RevitYear=$y --locked-mode
  dotnet build   TemplateAuthor.Modules.TemplateFamily.slnx -c "Release R$($y - 2000)" --no-restore
}
```

- The configuration selects the year: `Debug R25`/`Release R25` = Revit 2025, `* R26` = 2026, `* R27` = 2027;
  plain `Debug`/`Release` = RADKIT_DEFAULT_YEAR. Year-specific code uses `#if REVIT2025` (and so on).
- Warnings are errors. Building needs no Revit install: the API comes from the `Nice3point.Revit.Api.*`
  reference packages.
- After any package change, restore every year without `--locked-mode` and commit every
  `packages.{year}.lock.json`: CI restores locked.
- The build stops with a RAD·kit code. The common ones:

| Code | Meaning | Fix |
|---|---|---|
| RADKIT000 | The Revit year can't be determined | Build with an `R2x` configuration or set `RevitYear` |
| RADKIT001 | No `Nice3point.Revit.Api.RevitAPI` reference | Reference RevitAPI and RevitAPIUI with `ExcludeAssets="runtime" PrivateAssets="all"` |
| RADKIT002 | The RevitAPI reference is for another year | Fix the year's pin in `Directory.Packages.props` |
| RADKIT003 | The `RadKit.Revit.SDK` package is for another year | Keep the SDK at `$(RevitYear).$(RadKitSdkVersion)` |
| RADKIT005 | The payload would ship an assembly RAD·kit always serves itself | Remove that dependency, or reference it compile-only |
| RADKIT008 | A payload DLL references another year's Revit API | Build that dependency for this year |
| RADKIT009, 010 | `RadKitPack` can't name the zip, or has no year to pack | Fix `module.huml`'s `id`/`version`, or `RadKitPackYears` |

## Test

Headless tier, on every change, after the build above (every year, every module's tests):

```powershell
foreach ($y in RADKIT_YEAR_LIST) {
  foreach ($tests in Get-ChildItem -Recurse -Filter *.Tests.csproj) {
    dotnet test --project $tests.FullName -c "Release R$($y - 2000)" --no-build --hangdump --hangdump-timeout 2m
  }
}
dotnet format TemplateAuthor.Modules.TemplateFamily.slnx --verify-no-changes --no-restore
```

In-Revit tier, for Revit-bound behaviour. It launches a local Revit of the configuration's year, in Viewer mode
(2025 and 2026; Revit 2027 has none, so there it takes a licence and could save: keep these tests read-only),
and needs RAD·kit installed for that year. Run it from inside the folder, whose `global.json` selects VSTest:

```powershell
# Needs Revit: the template's command check does not run this block.
cd TemplateAuthor.Modules.TemplateModule.RevitTests
dotnet test -c "Release RADKIT_DEFAULT_CONFIG"
```

- Open a copy of `SampleModels.Basic` per test, close it without saving, and run commands through
  `RevitCommandRunner` with the SDK.Testing fakes. Never save or sync, and keep NUnit at 3.13.3 (RADKIT006).
- Every test timing out usually means Revit is waiting on its "publisher could not be verified" prompt for an
  unsigned RAD·kit build.

Manual smoke, on each year, for anything visual: close that year's Revit, build its `Debug R..` configuration (which deploys),
start Revit; the module is listed Active under RAD·kit › Modules, the ribbon shows its icons in the dark and light
themes, and each changed command runs.

## Deploy and the dev loop

A Debug build of a module deploys it for that configuration's year (close that year's Revit first, or accept the
reload prompt):

```powershell
foreach ($y in RADKIT_YEAR_LIST) {
  dotnet build TemplateAuthor.Modules.TemplateModule/TemplateAuthor.Modules.TemplateModule.csproj -c "Debug R$($y - 2000)"
}
```

- Every build copies the module's payload (its DLL, PDB, `module.huml`, `icons\` and its private NuGet
  dependencies) to `%APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName}\` and removes files no longer in it.
  Build only: `-p:RadKitDeployModule=false`. Elsewhere: `-p:RadKitModulesDir="D:\MyModules"`.
- Hot reload: set `developer-mode: true` in `%APPDATA%\RadKit\Revit\config.huml` and restart Revit once. A rebuild
  then offers to reload the module in place.
- A module in **Error** isn't reloaded by the watcher: fix it, rebuild, then RAD·kit › Modules › **Reload all** (save the
  model first) or restart Revit.
- The deploy ignores `config.huml`. If its `modules-directory` isn't the default, build with
  `-p:RadKitModulesDir=` set to that year's folder (used as given, no `{year}` added), or Revit never sees the build.
- Keep one folder per module in each year's Modules folder: a second folder with the same `guid` or `id` loads in
  Error as a duplicate.
- Restart Revit after adding children to an existing `stack`, reordering a dropdown, removing a dropdown separator
  or changing what is in a slideout. A new button added by a hot reload goes at the panel's end (inside its
  slideout, if it has one).
- Building a test project builds and deploys the module it references: pass `-p:RadKitDeployModule=false` while
  Revit runs if you don't want a reload prompt.

## Package and release

```powershell
dotnet build TemplateAuthor.Modules.TemplateModule/TemplateAuthor.Modules.TemplateModule.csproj -t:RadKitPack
```

- It builds each year in `RadKitPackYears` (RADKIT_YEAR_LIST) and writes `{id}-{version}-revit{year}.zip`
  to `bin\RadKitPackages\` (`-p:RadKitPackageOutputPath=` elsewhere). `{id}` and `{version}` are `module.huml`'s.
- Release one module: raise `version` in its `module.huml`, commit, then push an annotated tag `{id}/v{version}`
  whose message is the update notes (`git tag -a template-module-id/v0.2.0 -m "What changed"`, then
  `git push origin template-module-id/v0.2.0`). `.github/workflows/release.yml` refuses a tag that doesn't match a
  `module.huml`'s id and version, builds and tests every year, and publishes a GitHub release `{id} {version}` with
  the zips. A prerelease version (`1.2.0-beta.1`) gives a prerelease, which RAD·kit ignores. RAD·kit reads a
  repository's latest 30 releases, and the repository must be public for its GitHub source.
- Or copy the zips to a folder or UNC share. Users list sources in `%APPDATA%\RadKit\Revit\config.huml`
  (`type: "github-repo"` with `repo: "owner/name"`, or `type: "path"` with `location:`), and RAD·kit › Modules ›
  Update all offers newer versions of installed modules. To install a module the first time, unzip its zip
  for the year into a new folder `%APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName}\`: the zip has no top folder,
  and RAD·kit only looks in the Modules folder's subfolders. Install each year's own zip: a module built against
  another year's Revit API loads in Error.

## `module.huml` fields

| Field | Rule | If wrong |
|---|---|---|
| `guid` | Quoted; generated once; never change it, never reuse it | A changed GUID is a different module: its update fails staging |
| `id` | A plain name (`template-module-id`) | It names the zip and a fresh install folder; separators fail validation |
| `version` | SemVer `MAJOR.MINOR.PATCH[-pre]`; raise it for every release | The updater skips the module |
| `min-core-version` | At least the SDK's major.minor (`RADKIT_MIN_CORE_VERSION` for RADKIT_SDK_VERSION) | Lower: build warning `RADKIT004`. Malformed or unmet: the module loads in Error |
| `min-revit-version`, `max-revit-version` | Year integers; omit rather than guess | Error naming both sides; RadKitPack skips the year |
| `assembly`, `entry-type` | `{AssemblyName}.dll`; the fully qualified `IRadKitModule` class | Error at load |

Keys are kebab-case: a camelCase key is silently ignored. Button `name`s are unique within a panel; set
`availability: "always"` for tools that need no document. Icons are `icons/{name}_{16|32}_{D|L}.png`, lower case;
a missing file shows a placeholder with no log entry. A misspelt button `type:` fails the whole module; a `stack`
needs exactly 2 or 3 `stacked` children or it is skipped. Command, link and availability slots are a pool of 256
each shared by every RAD·kit module: past that a button becomes a disabled placeholder (an availability falls back
to Revit's default).

## Rules

MUST:
- Put a command's decisions in a Revit-free static core (`Commands/*Logic.cs`) that takes plain values plus
  `IRadKitUiService` and `IRadKitLogger`, and returns what the shell should do or write. Keep the
  `RadKitCommandBase.Run` shell thin: read Revit, call the core, write `Output`, map the outcome to a `Result`.
- Test the core headless with `FakeRadKitUiService` and `FakeRadKitLogger` from `RadKit.Revit.SDK.Testing`.
- Subscribe to Revit events in `OnRevitStartup` through `RevitHost.WhenReady`, register each unsubscription with
  the `EventTracker`, and in `OnUnload` call `UnsubscribeAll()`, null every static and close every window.
  Anything left holding a module type stops the unload, and the module stays in Error until Revit restarts.
- Keep settings that outlive a session in one class read with `services.GetSettings<T>()` and saved with
  `SaveSettings(settings)`: no paths or serialisers. The file is shared by every Revit year (RAD·kit's
  `docs/conventions/module-settings.md`).
- Reference the Revit API (and WPF-UI, if used) compile-only: `ExcludeAssets="runtime" PrivateAssets="all"`.
- Compile against WPF-UI and `Nice3point.Revit.Toolkit`/`Extensions` no newer than RAD·kit Core ships (WPF-UI's
  pin in `Directory.Packages.props` is Core's): the module always gets Core's copy.

NEVER:
- Name a Revit type (`Document`, `ElementId`, `UIApplication`, ...) in code the headless tests load, or use
  `FakeRevitCommandContext` there: `RevitAPI.dll` can't load outside Revit. `FakeOutputChannel` is fine: write
  element links from a core with `WriteElementLink(long)`.
- Add `[Transaction]` or `[Regeneration]` to a command: `RadKitCommandBase` carries them.
- Hard-cast `OnRevitStartup`'s argument: it is a `UIControlledApplication` at start-up and a `UIApplication` on
  reload. Use `RevitHost.WhenReady`, or an `is` test.
- Ship `RadKit.Revit.SDK*`, `RevitAPI*`, `AdWindows`, `Nice3point.Revit*`, `Wpf.Ui*` or WPF assemblies with a
  module: RAD·kit always serves them itself (RADKIT005).
- Use XAML or `InitializeComponent()` in a module window: pack URIs fail in a collectible load context. Build
  windows in code.
- Define a class that derives from a WPF type (`class InfoWindow : Window`, a `UserControl`, a custom control).
  WPF keeps every such class it has shown until Revit exits, so the module can't unload, and an in-session update
  or reload waits for a restart. Build each window from a plain `new Window { ... }` and WPF's own controls. A WPF
  control library the module ships itself pins it the same way once its controls are shown.
- Bind (`{Binding}`, `SetBinding`, `DataContext` with a path) to objects of types the module defines, unless every
  object on the path implements `INotifyPropertyChanged` and the bound property's type is not the module's (nor a
  nullable or array of one): text, numbers, `bool`, `DateTimeOffset`. `ItemsSource` may be bound or set to a
  collection of such objects, each item shown through `DisplayMemberPath` or explicit columns. Anything else that makes
  WPF describe a module type keeps the module loaded until Revit restarts, with the same effect: a plain class without
  `INotifyPropertyChanged`, a property of the module's own enum, a module object set as `Content` or listed without
  `DisplayMemberPath`, a DataGrid with `AutoGenerateColumns`. Keep module windows on Revit's UI thread. Event handlers
  in module code are fine.
- Remove the per-year `obj\$(RevitYear)\` or `NuGetLockFilePath`: without them the year restored last silently wins.
- Add a nested `Directory.Build.props` that does not import its parent
  (`$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))`): it stops
  MSBuild's upward search and drops `RevitYear`, the per-year obj and the lockfile path.
- Restore an unpublished RAD·kit SDK under a released version number: use a unique prerelease version, a private
  `NUGET_PACKAGES` folder and the feed in `nuget.config` (not `--source`), or the cached release wins.
- Add a target named `RadKitDeployModule`, `RadKitValidateModule` or `RadKitPack`: the SDK's targets import
  after your project and silently replace it. Use another name with `AfterTargets`.

## Pre-PR checklist

- [ ] Locked restore and build pass for every year (RADKIT_YEAR_LIST) with zero warnings.
- [ ] The headless tests pass for every year; new logic has tests that name no Revit type.
- [ ] `dotnet format TemplateAuthor.Modules.TemplateFamily.slnx --verify-no-changes --no-restore` is clean.
- [ ] Every year's lockfile is committed for each project whose packages changed.
- [ ] `module.huml`: `version` raised; `guid` unchanged; every new `icon:` has four PNGs; every `command:` names a
      class.
- [ ] `OnUnload` releases every event, static and window the change added.
- [ ] Revit-bound changes: the in-Revit tests or the manual smoke ran on each year.
