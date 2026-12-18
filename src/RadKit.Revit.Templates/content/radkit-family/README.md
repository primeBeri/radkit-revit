# TemplateFamily

RAD·kit modules for Revit RADKIT_YEAR_LIST, by TemplateAuthor. [RAD·kit](https://github.com/primeBeri/radkit-revit)
loads them inside Revit, builds their ribbon buttons and keeps them up to date.

Made with the RAD·kit module template (RAD·kit SDK RADKIT_SDK_VERSION). [AGENTS.md](AGENTS.md) has the rules and
commands in full, for people and coding agents alike.

## Setup

You need:

- the .NET SDK that [global.json](global.json) names (10.0.404 or a later patch);
- to run the modules: Revit (RADKIT_YEAR_LIST) with RAD·kit installed for each year. Building needs neither.

## First build

The template leaves the lockfiles to you: restore each year once, then commit the `packages.{year}.lock.json`
files it writes, because CI restores in locked mode.

```powershell
foreach ($y in RADKIT_YEAR_LIST) { dotnet restore TemplateAuthor.Modules.TemplateFamily.slnx -p:RevitYear=$y }
git init; git add .; git commit -m "Start from the RAD·kit module template"
```

Then build for one year, which also deploys the module to that year's RAD·kit Modules folder:

```powershell
dotnet build TemplateAuthor.Modules.TemplateFamily.slnx -c "Debug RADKIT_DEFAULT_CONFIG"
```

Start Revit RADKIT_DEFAULT_YEAR: the **TemplateTab** tab has a **TemplateDisplay** panel with a **Hello** button. Click it, give
your name, and the greeting appears in RAD·kit's Output window.

Each configuration builds one Revit year: `Debug R25`/`Release R25` for 2025, `* R26` for 2026, `* R27` for 2027.

## The sample command: a functional core and a thin shell

`Commands/HelloLogic.cs` is the **functional core**. It makes every decision the command makes, takes plain values
(the document title) and RAD·kit's Revit-free services (`IRadKitUiService`, `IRadKitLogger`), and returns what
happened. It names no Revit type, so the headless tests run it in milliseconds with fakes.

`Commands/HelloCommand.cs` is the **imperative shell**. It reads what the core needs from Revit, calls the core,
writes the greeting to the Output window and turns the outcome into a Revit `Result`. It stays small enough that
the in-Revit test, or a glance, is enough to trust it.

Write new commands the same way: the more of a command lives in its core, the more of it the fast tests cover.

## Tests

| Tier | Project | Runs | Command |
|---|---|---|---|
| Headless | `TemplateAuthor.Modules.TemplateModule.Tests` | anywhere, in milliseconds; in CI | `dotnet test --project TemplateAuthor.Modules.TemplateModule.Tests/TemplateAuthor.Modules.TemplateModule.Tests.csproj -c "Release R26"` |
| In Revit (if generated) | `TemplateAuthor.Modules.TemplateModule.RevitTests` | on a machine with Revit and RAD·kit; Revit starts in Viewer mode (2027: licensed, as it has no Viewer mode) | `cd TemplateAuthor.Modules.TemplateModule.RevitTests; dotnet test -c "Release R26"` |

The headless tests use the fakes in `RadKit.Revit.SDK.Testing`: `FakeRadKitUiService` answers the dialogs and
`FakeRadKitLogger` records the log. The in-Revit tests run the command's shell inside Revit with
`RevitCommandRunner`, on a copy of the sample model `SampleModels.Basic`.
`ManifestTests` checks `module.huml` against the built assembly: its `assembly`, its `entry-type` and every
button's `command`. A misspelt one would otherwise build cleanly and only fail in Revit.

The in-Revit tests (if generated) also run while the module is deployed for that year, which a plain build does.
- **Without `DeployedModuleBinding.cs`,** every test would fail at once with "A non-collectible assembly may not
  reference a collectible assembly": on Revit 2025 and 2026, add-ins that ship with Revit hand the tests the
  deployed copy. That file binds the tests to their own copy of the module. Keep it, whatever ricaun.RevitTest
  version you use.
- **The deployed copy's start-up code still runs,** so a test of what the module does at start-up can see that copy
  at work too. To test without it, move `%APPDATA%\RadKit\Revit\{year}\Modules\TemplateAuthor.Modules.TemplateModule`
  aside, and run `dotnet test` with `-p:RadKitDeployModule=false`.

## Deploy and hot reload

Every build deploys the module to `%APPDATA%\RadKit\Revit\{year}\Modules\`. Add `-p:RadKitDeployModule=false` to
build without deploying. With `developer-mode: true` in `%APPDATA%\RadKit\Revit\config.huml`, RAD·kit offers to
reload a module in a running Revit when you rebuild it.

## Pack and publish

```powershell
dotnet build TemplateAuthor.Modules.TemplateModule/TemplateAuthor.Modules.TemplateModule.csproj -t:RadKitPack
```

writes one zip per year, `{id}-{version}-revit{year}.zip`, to the module's `bin\RadKitPackages\`, with the id and
version from its `module.huml`. CI builds the same zips and keeps them as the run's artefacts.

To publish a version:

1. Raise `version` in `module.huml`, and commit.
2. Tag that commit `{id}/v{version}` with the update notes as its message, and push the tag:
   `git tag -a template-module-id/v0.2.0 -m "What changed"`, then `git push origin template-module-id/v0.2.0`.
   `.github/workflows/release.yml` builds and tests every year, then publishes a GitHub release with the module's
   zips and the tag's message as its notes, which RAD·kit shows as the update notes. It stops if the tag's id or
   version doesn't match a `module.huml`. Or copy the zips to a shared folder.
3. Users add your repository or folder to `sources` in `%APPDATA%\RadKit\Revit\config.huml`:

```huml
sources::
  - ::
    type: "github-repo"
    repo: "owner/repository"
```

RAD·kit › Modules › **Update all** then offers the new version to everyone who has the module. To install it the first
time, unzip the zip for your Revit year into a new folder of its own,
`%APPDATA%\RadKit\Revit\{year}\Modules\TemplateAuthor.Modules.TemplateModule\`: the zip has no top folder, and
RAD·kit only looks in the Modules folder's subfolders.

## Add a module (family repositories)

A family repository holds several modules; a standalone one (`--standalone`) holds one, and a second module goes in
a family repository of its own. In a family repository,

```powershell
dotnet new radkit-submodule -n Export --org TemplateAuthor --family TemplateFamily --years RADKIT_YEAR_ARGS
```

adds `TemplateAuthor.Modules.TemplateFamily.Export` with its tests to the solution. Give `--years` the repository's
years (RADKIT_YEAR_LIST) or a subset of them; CI packs each module only for the years in its range. Restore each
year again and commit the new lockfiles.
