# Module project files (`.csproj`)

How a RAD·kit module project is set up, and where its build plumbing comes from (TASK-084, PY-02).

## Start from the template

`dotnet new` generates a module repository with all of this already in place (TASK-035, decision-013): the per-year
configurations and lockfiles, the module, its headless and in-Revit test projects, CI, AGENTS.md and a README.

```powershell
dotnet new install RadKit.Revit.Templates
dotnet new radkit-family -n Survey --org Acme -o radkit-module-survey   # a family, first sub-module Main
dotnet new radkit-submodule -n Export --org Acme --family Survey        # from inside it: another sub-module
```

`dotnet new radkit-family -h` lists the options (`--standalone`, `--years`, `--wpf`, `--revit-tests`, `--licence`
and more). `--org` is the `{Author}` of [module-naming.md](module-naming.md): `dotnet new` reserves `--author`. The
template package has the SDK's version and pins that SDK, so install the version that matches the RAD·kit you
target. The rest of this page is what the generated module project contains, and why.

## The short version

A module csproj declares **what it is**; the framework owns **how it builds and deploys**.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <RadKitModule>true</RadKitModule>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="RadKit.Revit.SDK" Version="2026.0.9.1" />
    <PackageReference Include="Nice3point.Revit.Api.RevitAPI" Version="2026.0.4" ExcludeAssets="runtime" PrivateAssets="all" />
    <PackageReference Include="Nice3point.Revit.Api.RevitAPIUI" Version="2026.0.4" ExcludeAssets="runtime" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

The SDK package's **year** is the module's year: `RadKit.Revit.SDK 2025.x` builds and deploys a
Revit 2025 module, `2026.x` a Revit 2026 one (package versioning: [versioning.md](versioning.md)). Every year's SDK and SDK.Testing package
is `net10.0-windows` (decision-023): a `net8.0-windows` module or test project fails restore with NU1202
until it retargets. Modules already built for net8 still load.

## What `RadKitModule` set to `true` gives you

The `RadKit.Revit.SDK` package ships `build/RadKit.Revit.SDK.props` and `.targets`, which NuGet
imports automatically into any project that references the package **directly**. They do nothing
until the project opts in with `RadKitModule`. Then they:

1. **Deploy after every build** (`RadKitDeployModule` target): the module's **payload** goes to
   `%APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName}\`, the folder Core scans. The payload is
   the module's DLL + PDB, `module.huml`, `icons\**`, and its private dependencies with the
   `.deps.json` (see [Dependencies](#dependencies)). It is one item set, `@(RadKitModulePayload)`
   from the `RadKitResolveModulePayload` target, so the deploy folder and the module zip
   (TASK-182) always hold the same files. Each item's `RadKitPayloadPath` metadata is its folder
   inside the module folder. Deploy **mirrors** the payload (TASK-112): it adds and overwrites the
   payload's files and deletes every other file in the module folder, logging each one it removes. A
   dependency you drop therefore leaves the dev deploy too, instead of resolving there and hiding a
   bug a fresh machine would hit. **Never write files beside your module's DLL** (settings, caches,
   logs): the next deploy deletes them. Keep run-time files in the module's data directory
   (`%APPDATA%\RadKit\Revit\Data\{module-id}`, see `core-config.md`).
2. **Refuse a shared assembly in the payload** (`RADKIT005`, fails the build): see
   [Dependencies](#dependencies).
3. **Validate the Revit references** (`RadKitValidateModule`, fails the build):
   - `RADKIT001` no `Nice3point.Revit.Api.RevitAPI` reference;
   - `RADKIT002` that reference is for a different Revit year than the module;
   - `RADKIT003` the SDK package is for a different Revit year than the module (e.g. you set
     `RevitYear` to 2025 but reference SDK `2026.x`);
   - `RADKIT000` the Revit year cannot be determined at all.
   - `RADKIT004`, a **warning**: `module.huml`'s `min-core-version` is below the SDK package's major.minor (SDK
     `2026.1.2.0` needs `"1.2"` or higher), so an older Core could be offered the module and fail to load it. Raise
     the key; a module that truly needs nothing newer can silence it with `<NoWarn>$(NoWarn);RADKIT004</NoWarn>`.
4. Demote `MSB3277` (benign assembly-version conflicts from the Revit reference assemblies) to a
   message.

## Packing the zips a source installs (TASK-182)

One command builds and packs every year:

```powershell
dotnet build MyModule.csproj -t:RadKitPack
```

It writes `{id}-{version}-revit{year}.zip` for 2025, 2026 and 2027 into `bin\RadKitPackages\`, the names that path
and GitHub sources read (`id` and `version` from `module.huml`, not the AssemblyName). Years outside
`min-revit-version` and `max-revit-version` are skipped.

Each year is a separate `dotnet build -c Release -p:RevitYear={year}` with its own restore. **That build receives
only `RevitYear`** (with the deploy off and the zip on): derive every per-year setting, the SDK and Revit package
versions, constants such as `REVIT2025`, the lockfile, from `$(RevitYear)`, never from a configuration name such as
`Release R25`. Other `-p:` properties you pass are not handed on; a locked restore (`-p:RestoreLockedMode=true`) is.
A locked restore needs one lockfile per year (`NuGetLockFilePath` keyed by `$(RevitYear)`); without per-year `obj`
folders, `obj` is left in the last year's state until your next restore. An output path with a comma or semicolon
needs quotes inside the argument: `"-p:RadKitPackageOutputPath=\"C:\Out, 1\""`. `RadKitPack` hands the folder to
each year's build through the environment, so set `RadKitPackageOutputPath` in your project only as a default
(when it is empty).

Each zip holds exactly what the deploy copies: `@(RadKitModulePayload)`. Packing fails on:

- `RADKIT008`: a DLL in the zip, yours or a private dependency, references another year's `RevitAPI` or
  `RevitAPIUI`. Revit would load it against an API it wasn't built for.
- `RADKIT009`: `module.huml` is missing, has no top-level `id` or `version`, or they don't make a name sources read
  back correctly: `1.0.0.0` (four parts) or `1.0.0-rc-1` (sources would read version `1`). Use `1.0.0-rc.1`.
- `RADKIT010`: nothing to pack: the project doesn't set `RadKitModule`, or no year in `RadKitPackYears` is inside
  the manifest's range.
- `RADKIT011`: a file in the zip holds this machine's path (the project folder, its `obj` folder or your user
  profile), so publishing it would publish your user name and folder layout. `RadKitPack` builds each year with
  `--no-incremental -p:ContinuousIntegrationBuild=true`, which reaches your helper projects too, and maps the git root
  to `/_/`; outside git only the module's own folder and its `obj` folder are mapped, so pack from a git repository.
  You see it for a dependency built elsewhere without deterministic source paths: rebuild it with
  `-p:ContinuousIntegrationBuild=true` in a git repository, or with a `-p:PathMap` covering its folders outside one.
  A file from a NuGet package gets a **warning** instead, naming the package and its version: it holds a path that is
  also on your machine (its publisher's profile folder may share your user name), and only its publisher can rebuild
  it. Check the zip exposes nothing of yours, and ask the publisher for a deterministic build.
  Debug and deploy builds keep their local paths for debugging, unless the project file itself sets
  `RadKitPackModule=true`.

To pack one year inside your own build, set `RadKitPackModule=true`: the `RadKitPackModuleZip` target then runs
after the build. Upload the zips as release assets for a GitHub source, or copy them into a path source's folder.

### Why you declare the Revit references yourself

The SDK references the Revit API, but deliberately does **not** pass those references on to
consumers (`PrivateAssets="all"`). If it did, every test project that references the SDK would
also gain Revit types. Those compile fine but crash when the tests run, because `RevitAPI.dll`
cannot load outside Revit (see [testing.md](testing.md)). Module projects add the two references
explicitly instead, and `RADKIT001`/`RADKIT002` catch a missing or wrong-year reference at build
time. Pin the year's lowest stable line (`2025.0.2`, `2026.0.4`), as RAD·kit itself does.

## Dependencies

A module may use NuGet packages and its own helper projects. `RadKitModule` turns on
`CopyLocalLockFileAssemblies`, so their runtime assemblies are copied to the output and travel in the
payload. At run time each module has its own collectible load context, and names resolve like this
(`DefaultContextPolicy`, decision-024):

- **The contract assemblies always come from Core's Default context**: `RadKit.Revit.SDK`, the
  Revit API (`RevitAPI`, `RevitAPIUI`, `AdWindows`), `Nice3point.Revit.*`, `Wpf.Ui*`, the WPF
  assemblies, `netstandard` and `mscorlib`. The loader never loads a module's copy of them. Files
  from the packages Core ships (the SDK package, `Nice3point.Revit.*`, `WPF-UI`) are left out of the
  payload even when referenced plainly: nothing to configure. `ExcludeAssets="runtime"
  PrivateAssets="all"` still keeps them out of the build output. Any other file whose name starts
  with one of these fails the build with `RADKIT005`: a module or helper assembly named
  `RevitAPIHelpers`, or a `Wpf.Ui.*` package Core does not ship (`WPF-UI.Tray`), because the loader
  would resolve that name from Core and never find it.
- **Revit's .NET platform comes from Revit whenever Revit's copy is at least as new as the one you ship**:
  the base and WPF runtime (the `Microsoft.NETCore.App` and `Microsoft.WindowsDesktop.App` shared
  frameworks), which is what a `net*-windows` WPF project targets. The Revit API and the shared
  libraries use its types (`RevitAPI` returns `System.Drawing.Bitmap`), so a module's own copy is not
  loaded then, and platform security fixes come with Revit's runtime. A copy newer than Revit's runtime
  (current `Microsoft.Extensions.*` packages bring `System.Text.Json` and friends from the next .NET)
  serves every reference to that name in your module, with a Warning in the log: it works, but a
  platform type you pass to or get from the Revit API (`Bitmap`) is then not the same type. The .NET SDK leaves out a package copy
  at or below your target framework's version.
- **Every other assembly the module ships is private to the module**, `Microsoft.Extensions.*` and
  other `System.*`/`Microsoft.*` packages included, even when Revit holds the same name (its
  trusted-platform list carries the ASP.NET Core shared framework). A package family therefore loads
  from one place, and two modules can use different versions of the same package. Keep the packages
  you ship current: their fixes are yours to take.
- **A name the module does not ship comes from the Default context**: the .NET runtime, and whatever
  Revit or Core loaded there.

Core logs a Debug line for each `System.*`/`Microsoft.*` name a module loads privately, and for each
platform copy it ignores.

The `.deps.json` ships only when the module has private dependencies, so a module without any deploys
exactly the files it always did. After you drop every private dependency, the next deploy removes the old
`.deps.json` and DLLs (empty `runtimes\` folders may stay; they hold nothing to resolve). Satellite resource
assemblies ship for every language a package carries; set `SatelliteResourceLanguages` (e.g. `en`) to
trim them.

**Native dependencies** (a package's `runtimes\{rid}\native\`, such as SQLite's `e_sqlite3.dll`) resolve from the
module's own folder: a `[DllImport]` in the module, or in a private dependency it loads, gets the copy the
`.deps.json` lists for Revit's runtime (`win-x64`). A name the module does not ship falls back to Windows' usual
search. Unlike the module's assemblies, a native library **never unloads**: once loaded it stays in Revit until
Revit exits, and its file in that session's shadow copy stays locked (the next start's clean-up removes the copy).
A reload or in-session update loads the new copy beside the old one, which is harmless for a stateless library;
a library that keeps process-wide state across loads needs a Revit restart to pick up a new version.

## Optional properties

| Property | Default | Use |
|---|---|---|
| `RadKitModuleRevitYear` | `$(RevitYear)`, else the SDK package's year | Override the deploy/validation year. |
| `RadKitModulesDir` | `%APPDATA%\RadKit\Revit\{year}\Modules` | Deploy somewhere else (CI, a test store). |
| `RadKitDeployModule` | `true` | `false` = build only, no deploy copy. |
| `RadKitSkipRevitApiCheck` | `false` | `true` skips `RADKIT001`/`002` (e.g. legacy `HintPath` references). |
| `RadKitPackModule` | `false` | `true` also packs this year's zip after the build. |
| `RadKitPackageOutputPath` | `{project}\bin\RadKitPackages\` | Where the zips go. |
| `RadKitPackYears` | the supported years | The years `RadKitPack` builds, within `min-`/`max-revit-version`. |
| `RadKitPackConfiguration` | `Release` | The configuration `RadKitPack` builds each year with. |
| `RadKitPackReleaseNotes` | unset | A text file of release notes, relative to the project folder: each zip gets a same-name `.huml` sidecar for a `path` source ([publishing](module-publishing.md)). A missing file fails the pack (`RADKIT013`). |

Multi-year module repos can mirror RAD·kit's own build configurations (`Debug R25`, `Release R26`,
…, deriving `RevitYear` in their `Directory.Build.props` only when it isn't already set, as RAD·kit does, so
`RadKitPack`'s `RevitYear` wins) and pick the SDK and Revit package versions by `$(RevitYear)`. The checks above
keep the three in step.

## Building against an unpublished SDK

To try SDK changes in an external module before they are on nuget.org, pack them locally
(`pwsh tools/pack-sdk.ps1` → `artifacts\packages`) and restore from that folder. Two rules:

- **Use a version that has never been published.** NuGet never re-extracts a version already in
  the global packages folder (`~/.nuget/packages`), whatever the source: packing `0.9.0` again
  when `2026.0.9` is already cached silently gives you the old package. First edit `<Version>` in
  `Directory.Build.props` temporarily (a prerelease such as `0.9.2-local.1` works too) and pack.
  Then revert the edit and never commit a trial version: it changes the project-reference ranges
  in the test projects' lockfiles, so the `--locked-mode` restore fails until you revert.
- **Restore into an isolated packages folder** so the trial copy does not shadow the real package
  later. nuget.org versions are immutable, so check a package this way *before* publishing it:

```powershell
$env:NUGET_PACKAGES = "$env:TEMP\radkit-nuget-trial"   # this shell only
# trial.nuget.config: <clear />, then the local artifacts\packages folder and nuget.org
dotnet restore MyModules.sln -p:RevitYear=2026 --configfile trial.nuget.config
dotnet build   MyModules.sln -c "Release R26" --no-restore -p:RadKitModulesDir="$env:TEMP\trial-mods"
```

Pass the sources in a config file: `dotnet restore <sln> --source <dir> --source <url>` mangled
the URL into a relative folder path (`NU1301`) when tried for TASK-121.

## Inside this repo

`AlphaModule` and `BetaModule` reference the SDK by **ProjectReference**, which never imports a
package's `build/` files. Instead, `src/modules/Directory.Build.props` and `.targets` import the
same two files from `src/RadKit.Revit.SDK/build/`. They also supply `RadKitModule=true`, the SDK
ProjectReference (`Private=false`) and the centrally-pinned Revit references. The sample csprojs
therefore contain only their name and anything genuinely module-specific (Beta's `UseWPF` and
WPF-UI reference).
