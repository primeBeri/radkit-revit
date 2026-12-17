# Writing a RAD·kit module: from nothing to a button in Revit

This guide takes you from an empty folder to a module whose button runs in Revit, and explains what you are building
on the way. It links the detailed pages rather than repeating them:

| Page | Covers |
|---|---|
| [module-manifest.md](module-manifest.md) | Every `module.huml` field, its default and what happens when it is wrong |
| [command-authoring.md](command-authoring.md) | Writing a command: the functional core and the thin Revit shell |
| [module-csproj.md](module-csproj.md) | The project file, dependencies, and the build plumbing |
| [module-publishing.md](module-publishing.md) | Packing the per-year zips, publishing them, and the first install |
| [module-naming.md](module-naming.md) | Module ids, namespaces and repository layout |
| [module-settings.md](module-settings.md) | Saving a module's settings |
| [testing.md](testing.md) | Running the headless and in-Revit test tiers |

Modules run inside Revit at full trust: read [the trust model](../trust-model.md) before you ship one.

## 1. Start from the template

You need the .NET SDK that RAD·kit's `global.json` names (10.0.404 or a later patch). You don't need Revit to build,
only to run. Install the templates and generate a family:

```powershell
dotnet new install RadKit.Revit.Templates
dotnet new radkit-family -n Survey --org Acme -o radkit-module-survey
```

That creates the repository `radkit-module-survey` with one module, `Acme.Modules.Survey.Main`, a sample **Hello**
command, its headless and in-Revit tests, CI and a release workflow. The options you are most likely to want:

| Option | Default | Use |
|---|---|---|
| `--org` | (required) | Your organisation or name, PascalCase: the `{Author}` in `{Author}.Modules.{Family}` |
| `--submodule` | `Main` | The first module's name |
| `--standalone` | `false` | One module rather than a family: `{Author}.Modules.{Name}` |
| `--years` | `2025\|2026\|2027` | The Revit years you support |
| `--wpf` | `false` | Reference WPF and WPF-UI, for module windows |
| `--revit-tests` | `true` | Add the in-Revit test project |
| `--licence` | `MIT` | `MIT`, `GPL-3.0` or `none` |

Add a second module to a family later with `dotnet new radkit-submodule`. The generated `README.md` has the first
build in full: restore once per year, commit the lockfiles, then `dotnet build … -c "Debug R26"`. Until the
packages are on nuget.org, build against a local copy as [module-csproj.md](module-csproj.md#building-against-an-unpublished-sdk)
describes.

## 2. What a module is made of

A module is a folder in `%APPDATA%\RadKit\Revit\{year}\Modules\` holding:

| Part | Role |
|---|---|
| The assembly (`Acme.Modules.Survey.Main.dll`) | Your code. The project sets `<RadKitModule>true</RadKitModule>`, which brings the deploy, validation and pack targets ([module-csproj.md](module-csproj.md)) |
| `module.huml` | The manifest: identity, compatibility and ribbon ([module-manifest.md](module-manifest.md)) |
| The entry class | The type `entry-type` names. It implements `IRadKitModule`; see [the lifecycle](#5-the-lifecycle) |
| `icons\` | Button icons, `{name}_{size}_{D\|L}.png`: `star_32_D.png` for the dark theme, `star_32_L.png` for light, at 16 and 32 px. The manifest's `icon: "star"` picks all four. A button with no icon, or a missing file, shows the RAD·kit mark |
| Your dependencies | Copied beside the assembly; the module loads its own copies ([module-publishing.md](module-publishing.md)) |

Each module loads into its own collectible `AssemblyLoadContext`, so it can be reloaded and updated without
restarting Revit.

### Three fields that must agree

`guid`, `assembly` and `entry-type` tie the manifest to the code. When they disagree, the module lands in **Error**,
and the Modules window shows why:

| Field | Must be | When it is wrong |
|---|---|---|
| `guid` | A GUID that never changes for the life of the module | A second folder with the same GUID, or the same `id` under another GUID, is refused: "Duplicate module: GUID … already belongs to …" |
| `assembly` | The DLL's file name, in the module folder | "Failed to load module assembly or instantiate entry type: …" (the file is missing or will not load) |
| `entry-type` | The entry class's full name, namespace included | "Entry type '…' not found in assembly." A type that does not implement `IRadKitModule` fails the same step |

Renaming the project or the namespace is the usual cause: change `assembly` and `entry-type` with it. Never change
`guid`: it is how RAD·kit, and every update source, knows this is the same module.

## 3. Build and deploy, one Revit year at a time

Each build configuration targets one year: `Debug R25`/`Release R25` for Revit 2025, `* R26` for 2026, `* R27` for
2027. Plain `Debug`/`Release` build the default year. Every build deploys the module to that year's
`%APPDATA%\RadKit\Revit\{year}\Modules\{AssemblyName}\`, which RAD·kit scans at start-up:

```powershell
dotnet build Acme.Modules.Survey.slnx -c "Debug R26"
```

Start Revit 2026: the tab and panel from `module.huml` are there, with the **Hello** button. If they are not, open
**Modules** on the RAD·kit tab: a module that failed to load is listed in Error with the reason.

## 4. Your first command

A command is a class deriving from `RadKitCommandBase`, named in full by a button's `command:`. Keep its decisions in
a Revit-free core that the headless tests can run, and its Revit calls in a thin shell: the template's `HelloLogic`
and `HelloCommand` show the shape, and [command-authoring.md](command-authoring.md) explains it.

Things RAD·kit decides for every command:

- **Transactions:** every module command runs under `TransactionMode.Manual`. Open your own `Transaction` when you
  change the model; RAD·kit never opens one for you.
- **Availability:** `availability:` on the button (`always`, `document-open` by default, `active-view`, …) greys
  the button out when it cannot run ([module-manifest.md](module-manifest.md)).
- **Ribbon capacity:** buttons run through pre-compiled proxy slots shared by every module in the session: 256
  command slots, 256 resource-link slots and 256 availability slots. A button past the end of a pool becomes a
  permanently greyed-out placeholder, so the rest of the ribbon and every other module still load.
- **Output:** `Output` writes to the Output window. While the command runs, its lines go to its own block. A
  channel from `services.GetOutputChannel(name)` used outside a command (an event handler, `OnRevitStartup`) gets
  a block of its own, named for the channel. `Output.Clear()` clears only this channel's open block. Writes are
  queued to Revit's UI thread, so any thread may write. A command keeps its first 5,000 lines and counts the rest.

## 5. The lifecycle

Only `OnLoad` is required; the other hooks default to doing nothing. One instance of the entry class is created per
load, so a reload runs `OnLoad` on a new instance.

| Event | Hooks, in order |
|---|---|
| Revit start-up | `OnLoad` for every module, the ribbon is built, then `OnRevitStartup` with a `UIControlledApplication` |
| Reload or update | `OnUnload` on the running instance and its load context is unloaded; then `OnLoad` on a new instance, the ribbon is synced, and `OnRevitStartup` with a `UIApplication`. A failed update restores the previous version the same way |
| Enable | `OnLoad` on a new instance, its panels are restored, then `OnRevitStartup` with a `UIApplication` |
| Disable | `OnUnload`, then the load context is unloaded |
| Revit shutdown | `OnRevitShutdown` on every Active module. `OnUnload` is not called |

A hook that throws is logged and does not stop the other modules. If `OnLoad` or `OnRevitStartup` throws, the module
goes to Error: an `OnLoad` that threw gets no `OnUnload`, so undo partial work before letting the exception escape.

`OnRevitStartup` receives `object`: a `UIControlledApplication` at start-up and a `UIApplication` on every reload.
Never cast it. Pass it to `RevitHost.WhenReady`, which calls you back with a `UIApplication` either way, once Revit
has started, and subscribe to Revit events there, as the template's entry class does.

**Services.** `OnLoad` receives `IRadKitServiceProvider`: `GetLogger()`, `GetManifest()` (a copy: changing it changes
nothing), `GetDataDirectory()`, `GetSettings<T>()`/`SaveSettings<T>()` ([module-settings.md](module-settings.md)),
`GetOutputChannel(name)`, and `GetService<T>()`. Core registers its services, `IRadKitUiService` among them, before
any module loads, so `GetService` resolves them from `OnLoad` onwards, at start-up and on every reload. Revit's window
does not exist yet during start-up, so show a dialog from the `WhenReady` callback, not from `OnLoad`.

**Version.** `version:` should be a semantic version (`1.2.0`, `2.0.0-beta.1`). Anything else still loads, with a
warning, but update checks cannot compare it and skip the module. Raise it for every release:
[versioning.md](versioning.md) has the rules.

### Keep it unloadable

A reload frees the old copy only when nothing outside the module still points into it. In `OnUnload`:

- unsubscribe every Revit and .NET event you subscribed to (the template's `EventTracker` does this);
- close the module's windows, and stop its timers and background work.

And when you build a window: make it a plain `new Window { … }`, never a subclass of a WPF type, and bind only to
objects that implement `INotifyPropertyChanged`, with properties of plain types (text, numbers, `bool`,
`DateTimeOffset`); never show a module object itself as a window's content or as a list item without a
`DisplayMemberPath`. A module that cannot be freed still reloads, but its old copy stays in memory until Revit closes.
The log and the module's row in Module Management say so, and name the window class or bound type that held it
when RAD·kit can tell.

## 6. Rebuild and reload

Turn on developer mode in `%APPDATA%\RadKit\Revit\config.huml`:

```huml
developer-mode: true
```

Rebuild the module while Revit runs: RAD·kit sees the new DLL and offers to reload it in place. A changed icon PNG is
picked up within a second with no prompt. Without developer mode, use **Reload** on the module's row in **Modules**.

**Recovering from Error.** Fix the cause the Modules window shows, rebuild, and either accept the reload prompt
(developer mode prompts for a module in Error too, and accepting retries it) or press **Retry** on its row. A module
that crashed Revit while loading is kept out at the next start; its row says so, and Retry loads it again. Update
Modules leaves that version unticked, with a note, until one of its calls returns, so publish the fix as a new version. This holds
for a module whose `module.huml` did not parse at start-up too: once it parses, the prompt and Retry find it by its
folder. If it now declares the GUID or id of another installed module, it is refused as a duplicate, and the other
module is untouched.

## 7. Test it

Two tiers, both generated by the template:

- **Headless** (`*.Tests`, xUnit): runs the command's Revit-free core with the fakes in `RadKit.Revit.SDK.Testing`
  (`FakeRadKitUiService` answers dialogs, `FakeRadKitLogger` records the log, `FakeOutputChannel` records output).
  It runs anywhere, in milliseconds, and in CI. No Revit type can be loaded in this tier: keep Revit calls in the
  shell.
- **In Revit** (`*.RevitTests`, NUnit with ricaun.RevitTest): runs the shell inside Revit with `RevitCommandRunner`
  on a copy of a sample model. Revit starts in Viewer mode (2027, which has no Viewer mode, needs a licence).

Run both for every Revit year you support: each year is a separate build, and an API that exists in one year may not
in another. [testing.md](testing.md#testing-your-own-module) has the commands and the tier-decision guide.

## 8. Ship it

`dotnet build … -t:RadKitPack` writes one zip per year, `{id}-{version}-revit{year}.zip`. Publish them to a folder, a
UNC share or a GitHub release, and your users install the first one with **Modules › Add › Add from zip file…**:
[module-publishing.md](module-publishing.md).
