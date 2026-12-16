# RAD·kit — Module Naming Convention

**Status:** Established 2026-06-19 (TASK-3)  
**Applies to:** Production and community modules. Alpha/Beta sample modules in `src/modules/` are exempt.

---

## Why this convention exists

RAD·kit supports two patterns that simple flat naming cannot express cleanly:

1. **Module families** — a group of related sub-modules (e.g. PyRevit Tools: Project, Analysis, DrawingSet, …) that share one ribbon tab but are separate assemblies deployed and versioned independently.
2. **Standalone modules** — a single-purpose tool by one author (e.g. a room-sync utility).

Both patterns need unambiguous names at four levels: HUML `id`, C# namespace, DLL filename, and repository name. Writing them down once avoids drift.

**"Revit" is dropped from module identity** — it is redundant inside a Revit plugin system and pollutes every name.

**GUID is the authoritative identity key.** The namespace and DLL name are for humans, file systems, and log filters. The loader keys every module by `Manifest.Guid` (state, command dispatch, the disabled set), and it holds one identity rule (`ModuleIdentity`): a GUID belongs to one `id` and one folder, and an `id` belongs to one GUID. When two folders in one year's Modules folder break that rule (for example a dev deploy named by `AssemblyName` beside an install named by `id`), the folder scanned first loads and the other goes to Error, naming the first. Remove one of the two.

---

## Naming table

| Concern | Family member | Standalone module |
|---|---|---|
| HUML `id` (kebab-case) | `{author}.{family}.{submodule}` | `{author}.{module}` |
| C# namespace | `{Author}.Modules.{Family}.{SubModule}` | `{Author}.Modules.{Module}` |
| DLL / `assembly` | `{Author}.Modules.{Family}.{SubModule}.dll` | `{Author}.Modules.{Module}.dll` |
| `entry-type` (FQN) | `{Namespace}.{SubModule}ModuleEntry` | `{Namespace}.{Module}ModuleEntry` |
| Repository | `radkit-module-{family}` | `radkit-module-{module}` |
| Ribbon `tab` | declared in HUML `tab`; shared tabs auto-merged | author's choice |
| Release asset (one per Revit year) | `{id}-{version}-revit{year}.zip` | `{id}-{version}-revit{year}.zip` |

The `id` names the module's folders, so the loader rejects one Windows cannot use as a folder name: a path, a
character from `< > : " | ? *`, a name ending in a dot or space, or a reserved device name such as `con` or `nul`,
alone or before a dot (`con.tools`), or one starting with `.radkit-`, which RAD·kit reserves for an update's temporary
folders. The convention above never produces one.

### Worked examples

**Family member** — PyRevit Tools, Project sub-module:

| Concern | Value |
|---|---|
| HUML `id` | `pyrevit.tools.project` |
| C# namespace | `PyRevit.Modules.Tools.Project` |
| DLL | `PyRevit.Modules.Tools.Project.dll` |
| `entry-type` | `PyRevit.Modules.Tools.Project.ProjectModuleEntry` |
| Repository | `radkit-module-pyrevit-tools` |
| Ribbon `tab` | `"PyRevit Tools"` |

**Standalone module** — a room-sync tool by Acme:

| Concern | Value |
|---|---|
| HUML `id` | `acme.roomsync` |
| C# namespace | `Acme.Modules.RoomSync` |
| DLL | `Acme.Modules.RoomSync.dll` |
| `entry-type` | `Acme.Modules.RoomSync.RoomSyncModuleEntry` |
| Repository | `radkit-module-roomsync` |
| Ribbon `tab` | author's choice |

---

## Grouped module family

A module family is a set of related sub-modules that share a ribbon tab name. Each sub-module is:

- Its own `.csproj` producing its own DLL.
- Its own `module.huml` with a unique GUID and unique `id`.
- Independently versioned, built, and deployed to `%APPDATA%\RadKit\Revit\{year}\Modules\`.
- Loaded by RAD·kit Core as a separate `AssemblyLoadContext` instance.

Shared ribbon tab merging is automatic — any two modules declaring the same `tab:` value in their `module.huml` will appear under one tab in Revit's ribbon, their panels ordered by the `order:` field. **A panel belongs to one module** (decision-016): give each sub-module's panels their own names. If two modules declare the same panel name in one tab, the first built in the session keeps it until Revit restarts (at start-up: ribbon order, then module `id`) and the other's panel is skipped, with a Warning in the log naming both modules. RAD·kit's own `Core` panel is claimed the same way. (One module's disable or failed reload hides only its own panels.)

### Example: PyRevit Tools family

Family identifier: `tools`  
Author segment: `pyrevit`  
Sub-modules: Project, Analysis, DrawingSet, Modify, Selections, Toggles

`module.huml` head for the **Project** sub-module:

```huml
%HUML v0.2.0
guid: "AAAAAAAA-0001-0001-0001-000000000001"
id: "pyrevit.tools.project"
name: "PyRevit Tools — Project"
version: "1.0.0"
status: "production"
author: "pyrevit"
assembly: "PyRevit.Modules.Tools.Project.dll"
entry-type: "PyRevit.Modules.Tools.Project.ProjectModuleEntry"
min-core-version: "0.9.0"
min-revit-version: 2026
ribbon::
  - ::
    tab: "PyRevit Tools"
    panels::
      - ::
        name: "Project"
        order: 10
        buttons::
          - ::
            type: "push"
            name: "Wipe"
            text: "Wipe"
            command: "PyRevit.Modules.Tools.Project.Wipe.WipeCommand"
            tooltip: "Wipe unused elements from the project"
            icon: "delete_sweep"
```

The `tab: "PyRevit Tools"` value is identical across all sub-modules in this family. RAD·kit merges them automatically — no central registration required.

---

## Mono-repo structure

One Git repository houses one module family. Each sub-module is a directory containing its own `.csproj` and `module.huml`.
`dotnet new radkit-family` generates this layout, and `dotnet new radkit-submodule` adds a sub-module to it
([module-csproj.md](module-csproj.md) › *Start from the template*).

```
radkit-module-pyrevit-tools/          # repo root (radkit-module-{family})
  PyRevit.Modules.Tools.Project/      # sub-module directory
    PyRevit.Modules.Tools.Project.csproj
    module.huml                       # id: "pyrevit.tools.project"
    ProjectModuleEntry.cs
    Wipe/
      WipeCommand.cs
      WipeViewModel.cs
    icons/
  PyRevit.Modules.Tools.Analysis/     # independent sub-module
    PyRevit.Modules.Tools.Analysis.csproj
    module.huml                       # id: "pyrevit.tools.analysis"
    AnalysisModuleEntry.cs
    icons/
  PyRevit.Modules.Tools.DrawingSet/   # … and so on
  README.md
```

Each sub-module is built, tested, and released independently. A patch to the Wipe command in `Project` does not force a version bump on `Analysis`.

The root of the mono-repo does **not** contain a single `.sln` that references all sub-modules unless you want IDE convenience — it is purely optional. Each `.csproj` is self-contained: it references the `RadKit.Revit.SDK`
package and sets `<RadKitModule>true</RadKitModule>`, which supplies the per-year deploy and the
reference checks — don't hand-copy a deploy target. See [module-csproj.md](module-csproj.md).

---

## Runtime note

The convention is an **authoring standard only**: the loader does not check that names follow it. It does check the
`id` itself, which names the module's folders: it must be a name Windows can use as a folder, and must not start
with `.radkit-` (the [manifest reference](module-manifest.md) has the exact rule). `ModuleLoader.LoadModule` (in
`src/RadKit.Revit.Core/Loader/ModuleLoader.cs`) resolves a module from three manifest fields:

- `Manifest.Assembly` — DLL filename, combined with the shadow-copy path.
- `Manifest.EntryType` — passed to `Assembly.GetType(...)` and instantiated via `Activator.CreateInstance`.
- `Manifest.Guid` — primary identity key for state tracking, command dispatch and ALC registration. The duplicate check pairs it with `Manifest.Id` (see above).

A module that violates this convention still loads correctly, as long as `assembly` matches the actual DLL filename and `entry-type` matches the actual fully-qualified class name. The convention exists so humans can reason about modules at a glance.

**One name is enforced: the release asset.** Update sources find a module by its zip's name alone, so
publish each year's package as `{id}-{version}-revit{year}.zip`, where `{id}` and `{version}` equal the
`id` and `version` in that package's `module.huml`. A zip named otherwise is ignored (the user's log names
it at each update check). The rule is frozen for 1.x: [`compatibility.md`](compatibility.md) › Asset names.

---

## Related references

- Manifest reference (every field and how it fails): [module-manifest.md](module-manifest.md)
- Design spec (Module Identity section): [`docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`](https://github.com/primeBeri/radkit-revit/blob/master/docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md)
- First family implementation: TASK-4 — PyRevit Tools repo setup
