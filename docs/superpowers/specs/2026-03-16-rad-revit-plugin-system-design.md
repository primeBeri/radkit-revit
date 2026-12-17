# RAD·kit — Modular Revit Plugin System

**Date:** 2026-03-16
**Status:** Design record, corrected where it contradicted shipped behaviour. **Last checked against `9335e71` (2026-12-13, TASK-108).**
Where this spec and a convention disagree, the convention wins: `docs/conventions/` (core-config, versioning,
module-manifest, command-authoring) describes what ships. Sections marked **Post-v1** describe work not in 1.0.
**Replaces:** ESA_Tools (monolithic Revit 2024 add-in)

## Branding

| Context | Form |
|---------|------|
| Brand / display | RAD·kit |
| Namespaces / classes | RadKit (PascalCase) |
| CLI tools | radkit (lowercase) |
| Repository | radkit-revit |
| Store tab | RAD·kit Modules |

## Overview

RAD·kit is a modular, open-source Revit plugin system targeting .NET 10 and Revit 2025.5+, 2026.5+ and 2027 (decision-023). It provides a core framework that dynamically loads, unloads, and updates independent modules — allowing rapid prototyping, project-specific toolsets, and community contributions without Revit restarts.

> **Version status (2026-07):** the authoritative build target is `RevitYear` in
> `Directory.Build.props` — currently Revit **2026** only. V1 ships Revit **2025 + 2026**
> support via the RV1-D multi-version work (`plans/route-to-v1/03-multi-version-and-deployment.md`).

RAD·kit aims to be a PyRevit-style ecosystem for .NET: opinionated about structure, minimal about boilerplate, and focused on letting developers write commands rather than plumbing.

## Goals

1. **Modular architecture** — Core is stable and rarely updated. Modules load/unload/update without restarting Revit.
2. **Zero-boilerplate modules** — HUML config drives ribbon setup, icons, and metadata. Developers write commands, not infrastructure.
3. **Hot-reload** — Both development and production module reloading via AssemblyLoadContext isolation.
4. **Theme-aware** — Dark/light mode support for ribbon icons and WPF dialogs.
5. **Universal logging** — Rich structured logging with a dockable viewer, filterable by module/command/severity.
6. **Module store** — Decentralised, hosting-agnostic module distribution with versioning and release channels.
7. **Open-source friendly** — Generic naming (RAD·kit), no company-specific dependencies, MIT-licensable.

## Non-Goals

- Supporting Revit 2024 or earlier (.NET Framework 4.8)
- Cross-platform (Revit is Windows-only)
- Runtime SVG rendering (icons are pre-rendered at build time)
- Sandboxing or restricting module capabilities (trusted-module model — see Security section)

---

## Multi-Revit Version Support

Revit 2025.5, 2026.5 and 2027 all run add-ins on .NET 10, so every RAD·kit project targets `net10.0-windows`
(decision-023); earlier 2025 and 2026 releases run .NET 8 and are refused at start-up with a message naming the update
to install ([installation.md](../../installation.md), *Requirements*). The Revit year is a separate axis from the
framework: one build configuration per year (`Release R25`, `R26`, `R27`) selects the Revit API packages and the
`REVIT2025`/`REVIT2026`/`REVIT2027` constants.

### Core Versioning

The RAD·kit core ships one build per Revit year, from the per-year build configurations (not multi-targeting):
- `RadKit.Revit.Core` targets `net10.0-windows`; the year comes from the configuration. The Bootstrap alone targets
  `net8.0-windows` on 2025 and 2026, so a Revit below the .NET 10 floor still loads it and can say why RAD·kit stops.
- One ApplicationPlugins bundle carries every year's Core ([distribution.md](../../distribution.md))
- Nice3point provides version-specific NuGet packages that handle Revit API reference differences

### Module Versioning Strategy

Two approaches, documented for module developers:

1. **Single-target (recommended for most modules):** Build for one .NET version. Ship separate ZIPs per Revit version with distinct sidecar HUML files. Store file naming: `{id}-{version}-revit{year}.zip`. Simple, predictable, avoids cross-version API issues.

2. **Per-year configurations (what the module template does):** one csproj, built once per year with
   `-c "Release R25"` / `"R26"` / `"R27"`; `<RadKitModule>true</RadKitModule>` supplies the per-year deploy and checks
   ([module-csproj.md](../../conventions/module-csproj.md)). Multi-targeting is not used: every year is `net10.0-windows`.

### Store Compatibility Filtering (Post-v1)

> **Post-v1.** 1.0 has no store dialog; update sources offer only what suits the running year and Core
> ([update sources model](../../decisions/2026-07-05-update-sources-model.md)).

- Module sidecar HUML files include `min-revit-version` and optional `max-revit-version`
- The core detects the running Revit version via `application.ControlledApplication.VersionNumber`
- The store dialog only shows modules where `min-revit-version ≤ current ≤ max-revit-version`
- Incompatible modules are hidden by default, with a toggle to "show all" (greyed out, with a reason badge)

### Revit API Breaking Changes

When Autodesk introduces breaking API changes between Revit versions, module developers handle this via:
- Conditional compilation: `#if REVIT2026_OR_GREATER` (Nice3point.Revit.Toolkit defines these symbols)
- Or separate source files per version using `<Compile Include="..." Condition="..." />`
- RAD·kit documentation will include a migration guide template for each new Revit version

---

## Architecture

### Solution Structure

```
RadKit.Revit/
├── RadKit.Revit.sln
├── src/
│   ├── RadKit.Revit.Core/              # Revit Application add-in (the framework)
│   │   ├── RadKit.Revit.Core.csproj    # net10.0-windows
│   │   ├── App.cs                    # ExternalApplication entry point
│   │   ├── Loader/
│   │   │   ├── ModuleLoader.cs       # Module discovery, loading, state management
│   │   │   ├── ModuleLoadContext.cs  # AssemblyLoadContext per module (collectible)
│   │   │   └── ModuleState.cs        # lifecycle states; allowed changes: ModuleStateTransitions.cs
│   │   ├── Ribbon/
│   │   │   ├── RibbonBuilder.cs      # Assembles ribbon from module manifests
│   │   │   ├── RibbonWeightResolver.cs # Tab sharing + panel weight ordering
│   │   │   └── ResourceLinkHandler.cs  # Handles resource-link button clicks (Process.Start)
│   │   ├── Icons/
│   │   │   ├── IconResolver.cs       # Resolves icon name → file path (theme-aware)
│   │   │   └── ThemeManager.cs       # UIThemeManager subscription + icon refresh
│   │   ├── Logging/
│   │   │   ├── LogManager.cs         # Singleton, ring buffer, file output
│   │   │   ├── LogEntry.cs           # Rich metadata model
│   │   │   └── Views/
│   │   │       └── LogViewerPane.xaml # Dockable WPF log viewer
│   │   ├── Store/
│   │   │   ├── ModuleRegistry.cs     # Scans remote source, parses HUML sidecars
│   │   │   ├── ModuleUpdater.cs      # Download, unload, replace, reload flow
│   │   │   └── Views/
│   │   │       └── StoreDialog.xaml  # Modal WPF module store
│   │   └── Config/
│   │       └── CoreConfig.cs         # Core settings (module dir, store URL, developer mode)
│   │
│   ├── RadKit.Revit.SDK/               # Shared contract (no Revit API dependency)
│   │   ├── RadKit.Revit.SDK.csproj     # net10.0-windows, lightweight
│   │   ├── IRadKitModule.cs            # Module lifecycle interface
│   │   ├── IRadKitLogger.cs            # Logging interface for modules
│   │   ├── IRadKitServiceProvider.cs   # Service locator for module initialisation
│   │   ├── ModuleManifest.cs        # Strongly-typed module.huml model
│   │   ├── ModuleStatus.cs          # Development | Beta | Production enum
│   │   └── Config/
│   │       ├── RibbonConfig.cs      # Tab, panel, button config models
│   │       └── ButtonType.cs        # Push | Pulldown | ResourceLink | Separator
│   │
│   └── modules/                      # Local test/sample modules only (flat naming — exempt from convention)
│       ├── AlphaModule/              # Minimal IRadKitModule sample
│       └── BetaModule/               # WPF window + command sample
│       # Production module families live in separate radkit-module-{family} repos.
│       # See docs/conventions/module-naming.md for the family mono-repo layout.
│
├── tools/
│   └── RadKit.Revit.IconHelper/        # CLI: Material Symbols → PNG generation
│       ├── RadKit.Revit.IconHelper.csproj  # net10.0 console app
│       └── Program.cs
│
└── docs/
```

### Key Dependencies

| Package | Purpose |
|---------|---------|
| Nice3point.Revit.Toolkit (2025+) | ExternalApplication/Command base classes, async event handlers, ALC dependency resolution |
| Nice3point.Revit.Extensions | Revit API extension methods |
| Huml.Net 0.2.0-alpha.1 | HUML parsing for module manifests and configs |
| Material.Icons | Strongly-typed Material Symbol enum + SVG path data (used by Icon Helper) |
| SkiaSharp | SVG path → PNG rasterisation (used by Icon Helper only, not shipped with core) |
| EPPlus | Excel I/O (used by RoomSync module, not the core) |
| Microsoft.Extensions.Logging.Abstractions | Optional — align IRadKitLogger with standard .NET logging patterns |
| Serilog (optional) | Structured logging backend for file output |

---

## Module Contract

### IRadKitModule Interface

```csharp
namespace RadKit.Revit.SDK;

public interface IRadKitModule
{
    /// Called when the module assembly is loaded. Receive services (logger, config).
    void OnLoad(IRadKitServiceProvider services);

    /// Called during Revit startup after all modules are loaded, and again after every reload.
    /// A UIControlledApplication at start-up, a UIApplication on reload (decision-015):
    /// pass it to RevitHost.WhenReady for a UIApplication either way.
    void OnRevitStartup(object application) { }

    /// Called before Revit shutdown. Clean up Revit event subscriptions.
    void OnRevitShutdown(object application) { }

    /// Called before the module is unloaded. Dispose resources, close dialogs.
    void OnUnload() { }
}
```

Only `OnLoad` is required: the other three hooks are default interface members with empty bodies (TASK-185).
The lifecycle order (start-up, reload, update, enable, disable, shutdown) is documented on the interface.

### IRadKitServiceProvider Interface

```csharp
namespace RadKit.Revit.SDK;

public interface IRadKitServiceProvider
{
    /// Get a logger pre-configured with the module's ID.
    IRadKitLogger GetLogger();

    /// Get the module's own manifest.
    ModuleManifest GetManifest();

    /// Get the module's local data directory (for its own files; shared by every Revit year).
    string GetDataDirectory();

    /// Read and save the module's settings in {data directory}/settings.huml (TASK-086; default members).
    T GetSettings<T>() where T : class, new();
    void SaveSettings<T>(T settings) where T : class;

    /// The same in {data directory}/settings.{name}.huml, for a clean break in a settings class (TASK-279; default members).
    T GetSettings<T>(string name) where T : class, new();
    void SaveSettings<T>(T settings, string name) where T : class;

    /// Get a shared service by type (extensibility point for future services).
    T? GetService<T>() where T : class;
}
```

### Module Identity

> **Authoritative reference:** `docs/conventions/module-naming.md`

- **GUID** is the authoritative unique identifier for each module. Generated once when the module is created, never changes across versions. Used for: module state tracking, store version matching, conflict detection, dockable pane IDs. Other naming fields are for humans, except that the loader also refuses a second folder whose `id` belongs to another GUID (`ModuleIdentity`, TASK-179).
- **Human ID** (`id` field) is a lowercase kebab-case dot-separated label used for: file naming, log filtering, display, and store file paths. Convention: `{author}.{family}.{submodule}` for a family member (e.g. `pyrevit.tools.project`), or `{author}.{module}` for a standalone module (e.g. `acme.roomsync`). Not enforced as unique — the GUID is the deduplication key.
- **Namespaces** follow the `{Author}.Modules.{Family}.{SubModule}` pattern for family members and `{Author}.Modules.{Module}` for standalone modules. "Revit" is dropped — it is redundant inside a Revit plugin system. The assembly DLL name matches the root namespace (e.g. `PyRevit.Modules.Tools.Project.dll`). See `docs/conventions/module-naming.md` for the full naming table and worked examples.
- **Discipline** is an optional grouping tag in the manifest. Used for store filtering and ribbon tab suggestions, not for identity.

### Module Manifest (module.huml)

```
%HUML v0.2.0
# RAD·kit Module Manifest
guid: "8B013059-428E-4BA0-BBEE-E1A9DDA7E9A9"
id: "acme.roomsync"
name: "Room Sync"
description: "Synchronise room data between Revit and Excel spreadsheets"
version: "1.2.0"
status: "production"
author: "Acme"
discipline: "Architecture"
min-core-version: "1.0.0"
min-revit-version: 2026
assembly: "Acme.Modules.RoomSync.dll"
entry-type: "Acme.Modules.RoomSync.RoomSyncModuleEntry"
ribbon::
  - ::
    tab: "Acme Architecture"
    panels::
      - ::
        name: "Room Tools"
        order: 20
        buttons::
          - ::
            type: "push"
            name: "SyncRooms"
            text: "Sync Rooms"
            command: "Acme.Modules.RoomSync.Commands.SyncRoomsCommand"
            tooltip: "Synchronise room data with Excel"
            icon: "sync"
          - ::
            type: "push"
            name: "ImportExport"
            text: "Import/Export"
            command: "Acme.Modules.RoomSync.Commands.ImportExportCommand"
            tooltip: "Import or export room data"
            icon: "import_export"
      - ::
        name: "Project Links"
        order: 90
        buttons::
          - ::
            type: "pulldown"
            name: "Links"
            text: "Project Links"
            icon: "link"
            items::
              - ::
                type: "resource-link"
                name: "SharePoint"
                text: "Project SharePoint"
                url: "https://example.sharepoint.com/sites/project"
                icon: "cloud"
              - ::
                type: "resource-link"
                name: "ACC"
                text: "Autodesk Build"
                url: "https://acc.autodesk.com"
                icon: "construction"
```

### Ribbon Assembly Rules

1. **Tabs are shared.** The first module to reference a tab name creates it. Subsequent modules add panels to the same tab.
2. **Panels are owned by modules.** Each panel belongs to exactly one module. Panel names must be unique within a tab.
3. **Panel ordering** is determined by the `order` weight (integer). Lower weight = further left. Ties broken by alphabetical panel name.
4. **Resource-link buttons** require no module code. The core intercepts clicks and opens the URL.

---

## Module Loading & Hot-Reload

### Loading Flow (Revit Startup)

1. `App.OnStartup()` initialises `ModuleLoader`
2. `ModuleLoader` scans the `modules-directory` (default `%APPDATA%\RadKit\Revit\{year}\Modules`, the token
   expanded to the running year, which comes from `ControlledApplication.VersionNumber` and is passed through the
   `ModuleLoader` constructor) for subdirectories containing `module.huml`,
   skipping an update's transient `.radkit-*` folders
3. For each discovered module:
   a. Deserialise `module.huml` → `ModuleManifest`
   b. `Validate()` (manifest shape), then `ModuleCompatibilityGate`: `min-revit-version`/`max-revit-version`,
      `min-core-version` (a malformed value is a load error, not ignored), the assembly's compiled RevitAPI major
      against the running year, and its `RadKit.Revit.SDK` reference against Core's. A module that fails any gate is
      set to `Error` with a message naming both values; it is never loaded
      ([versioning.md](../../conventions/versioning.md), *Module manifests*)
   c. Create `ModuleLoadContext` (inherits `AssemblyLoadContext`, `isCollectible: true`)
   d. Shadow-copy the module directory to a temp location (unlocks original files for updates)
   e. Load the module assembly from the shadow copy into its isolated ALC
   f. Instantiate the `IRadKitModule` entry type
   g. Call `module.OnLoad(services)` — inject logger, config
   h. Set state to `Active`
4. `RibbonBuilder` reads all active module manifests and assembles the ribbon (tabs → panels by weight → buttons)
5. Call `module.OnRevitStartup(application)` for each active module. One that throws goes to Error and is released at
   once: its panels hidden, its commands unregistered, `OnUnload` called and its ALC unloaded (TASK-293)

### Unload Flow (Hot-Reload / Update)

1. Call `module.OnUnload()` — module disposes resources, closes dialogs, unsubscribes events
2. `RibbonBuilder` removes the module's panels from the ribbon
3. Call `loadContext.Unload()` — the collectible ALC releases the assembly
4. Trigger GC to ensure file handles are released
5. Delete the shadow copy
6. **For reload:** Copy new files to the modules directory, re-run the loading flow

### Module State Machine

```
Discovered → Loading → Active → Unloading → Unloaded
                ↓                     ↓
              Error                 Error
```

The allowed changes, including the way back (Unloaded, Error or Disabled → Loading) and Disabled, are the table in
`Loader/ModuleStateTransitions.cs`. A record changes state only through `ModuleRecordState.TransitionTo`, which logs and
refuses anything else (TASK-302).

### Hot-Reload Triggers

Module reload can be triggered by:
1. **Module Store dialog** — the primary mechanism. User clicks "Apply" after selecting updates.
2. **Manual reload button** — a ribbon button in the RAD·kit core panel: "Reload Modules". Unloads all modules, re-scans the modules directory, and reloads. Useful during development after manually replacing DLLs.
3. **File system watcher (dev mode only)** — when `developer-mode: true`, core watches the modules directory for changes. On detecting modified DLLs, shows a toast/notification offering to reload the affected module. Not automatic — requires user confirmation to avoid mid-operation reloads.

### Ribbon Panel Management During Hot-Reload

The Revit API does not support removing ribbon panels once created. RAD·kit handles this with a **disable-and-hide** strategy:
1. When a module is unloaded, its ribbon panels are not removed but **all buttons are disabled** and the panel is hidden (set `Visible = false` on the `RibbonPanel` via the AdWindows API).
2. When the module is reloaded, the existing panels are **re-enabled and shown** rather than recreated. Button data (command class, icons, tooltips) is updated in-place.
3. If the reloaded module's HUML defines different panels than before, hidden orphan panels remain invisible until Revit restarts.
4. For new panels in a reloaded module that didn't exist before, they are created fresh.

This avoids fighting the Revit API while providing a functional hot-reload experience. Full ribbon cleanup occurs naturally on the next Revit restart.

### ALC Unload Reliability

Collectible `AssemblyLoadContext.Unload()` is non-deterministic — it depends on all references being released. RAD·kit mitigates this:
1. **Module developer guidance:** Documentation will emphasise that modules must not hold Revit API objects beyond command execution, must unsubscribe all events in `OnUnload()`, and must close all WPF windows.
2. **Timeout:** After calling `Unload()` and triggering GC, the loader waits up to 5 seconds for the ALC to fully unload (checking `AssemblyLoadContext.IsCollectible` and weak reference).
3. **Graceful degradation:** If the ALC fails to unload within the timeout, the module is marked as `Error` state with the message "Failed to unload — restart Revit to complete the update". The new version is staged but not loaded until the next Revit session.
4. **Logging:** All unload attempts are logged with detail for debugging stuck references.

### Shadow Copying

Module DLLs are shadow-copied before loading (similar to RevitAddInManager's approach). This ensures:
- Original module files are never locked by the running process
- Updates can replace files while the module is loaded
- The unload → update → reload cycle doesn't require file locking workarounds

Shadow copies are stored in `%TEMP%/RadKit/ShadowCopy/{year}/{pid}/{moduleId}-{timestamp}/`, under the user's TEMP rather than Revit's per-session `%TEMP%/{guid}/` (TASK-172, TASK-233). On Revit startup, stale shadow copy directories from previous sessions of that year are cleaned up.

---

## Icon System

### Build-Time Generation

> **As shipped:** no build step runs the Icon Helper. Icons are PNGs committed with the module, made by hand with the
> CLI below; the build copies them.

Icons are generated at build time, not at runtime. This keeps the core simple and predictable.

**Module manifest** references icons by Material Symbol name (inside `module.huml`):
```
icon: "sync"           # Material Symbol name
icon: "import_export"  # Material Symbol name
icon: "./my-icon"      # Custom icon (relative path, auto-resolves to themed variants)
```

**Icon Helper CLI** (`radkit-icons`):
```bash
# Generate icons for a module from its manifest
dotnet run --project tools/RadKit.Revit.IconHelper -- generate --manifest ./module.huml --output ./icons

# Generate specific icons
dotnet run --project tools/RadKit.Revit.IconHelper -- generate sync import_export link --output ./icons

# Core's fallback icon, the RAD·kit mark, from docs/assets (run from the repository root; TASK-345)
dotnet run --project tools/RadKit.Revit.IconHelper -- mark
```

For each icon name, generates 4 files:
- `{name}_16_D.png` — 16px, dark theme (light icon on dark background)
- `{name}_16_L.png` — 16px, light theme (dark icon on light background)
- `{name}_32_D.png` — 32px, dark theme
- `{name}_32_L.png` — 32px, light theme

Each glyph is drawn on Material's 24-unit grid, so every icon has the same optical size, and centred on its square.

**MSBuild integration** — modules can add a build target:
```xml
<Target Name="GenerateIcons" BeforeTargets="Build"
        Inputs="module.huml" Outputs="icons/.generated">
  <Exec Command="dotnet run --project $(SolutionDir)tools/RadKit.Revit.IconHelper -- generate --manifest module.huml --output icons" />
</Target>
```

### Runtime Icon Resolution

1. `IconResolver` receives an icon name and the current theme
2. Looks for `icons/{name}_{size}_{theme}.png` in the module's directory
3. If not found, or the button declares no icon, falls back to the RAD·kit mark, embedded in Core (TASK-345): the dark
   variant in the dark theme, the ink one in light, the heavy cut at 16 px. A missing file is logged once. The fallback
   is tracked like any icon, so it switches theme too. `radkit-icons mark` renders it from `docs/assets`.
4. Custom icons (hand-crafted PNGs following the naming convention) take precedence — the Icon Helper skips existing files unless `--force` is passed

### Theme Switching

- Core subscribes to `UIThemeManager.ThemeChanged`
- On theme change, iterates all ribbon buttons, re-resolves icons with the new theme suffix (`_D` or `_L`), updates `LargeImage` and `Image` properties

---

## Logging System

### Architecture

- `RadKit.Revit.SDK` defines `IRadKitLogger` — the interface modules consume
- `RadKit.Revit.Core` implements `LogManager` singleton collecting entries from all modules
- Entries stored in an in-memory ring buffer (configurable, default 10,000 entries)
- Optionally written to structured log files via Serilog

### Log Entry Model

```csharp
public record LogEntry
{
    public DateTimeOffset Timestamp { get; init; }
    public LogLevel Level { get; init; }      // Trace, Debug, Info, Warning, Error, Fatal
    public string ModuleId { get; init; }
    public string? CommandName { get; init; }
    public string Message { get; init; }
    public string? Details { get; init; }
    public string? User { get; init; }         // Revit username
    public string? Document { get; init; }     // Active document name
    public Exception? Exception { get; init; }
}
```

### IRadKitLogger Interface

```csharp
public interface IRadKitLogger
{
    void Trace(string message, params object[] args);
    void Debug(string message, params object[] args);
    void Info(string message, params object[] args);
    void Warning(string message, params object[] args);
    void Error(string message, params object[] args);
    void Error(Exception ex, string message, params object[] args);
    void Fatal(string message, params object[] args);
}
```

Message format uses structured logging templates (Serilog-style): `_log.Info("Syncing room {RoomId}", room.Id)`. Named placeholders are captured as structured properties in the log entry for filtering and searching.

The logger implementation auto-tags entries with:
- `ModuleId` — from the module that created the logger instance
- `CommandName` — from the currently executing command (if within an `Execute()` call)
- `User` — from `application.Application.Username`
- `Document` — from the active document title

### Dockable Log Viewer (WPF)

- Registered as a dockable pane by the core on startup
- Bound to `ObservableCollection<LogEntry>` for real-time updates
- **Filters:** Severity level dropdown, module dropdown, command dropdown, free-text search
- **Tabs:** "All Logs" default tab + per-module tabs opened on demand
- Colour-coded severity (Info=default, Warning=amber, Error=red)
- Expandable detail row on click
- "Export" button → CSV or plain text file
- "Clear" button to reset the view (not the buffer)

---

## Module Store & Updater

> **Superseded for 1.0** by the [update sources model](../../decisions/2026-07-05-update-sources-model.md): configured
> path and GitHub sources, Update Modules, Install from file and Available modules. The store dialog and the
> decentralised registry below are **Post-v1**.

### Decentralised Registry

No central manifest file. Each module version exists as a HUML + ZIP pair in the module store:

```
/RAD·kit Modules/                          # SharePoint document library (or any file server)
├── rad.architecture.roomsync-1.2.0-revit2025.huml
├── rad.architecture.roomsync-1.2.0-revit2025.zip
├── rad.architecture.roomsync-1.2.0-revit2026.huml
├── rad.architecture.roomsync-1.2.0-revit2026.zip
├── rad.architecture.roomsync-1.1.0-revit2025.huml
├── rad.architecture.roomsync-1.1.0-revit2025.zip
├── rad.architecture.links-1.0.0-revit2025.huml
├── rad.architecture.links-1.0.0-revit2025.zip
└── ...
```

**HUML sidecar** (same fields as module.huml plus release-notes):
```
%HUML v0.2.0
guid: "8B013059-428E-4BA0-BBEE-E1A9DDA7E9A9"
id: "rad.architecture.roomsync"
name: "Room Sync"
description: "Synchronise room data between Revit and Excel"
discipline: "Architecture"
version: "1.2.0"
status: "production"
min-core-version: "1.0.0"
min-revit-version: "2025"
max-revit-version: "2025"
release-notes: "Fixed sync issue with merged cells; Added support for multi-sheet workbooks"
```

### Store Dialog (Modal WPF)

- Opened from a ribbon button in RAD·kit's core panel
- Fetches file listing from the store (SharePoint REST API, or any HTTP directory listing)
- Parses all HUML sidecars to build the module catalogue
- **Default view:** Latest Production version of each module
- **Toggles:** Show Beta versions, show all historic versions
- **Development modules** visible only when core is in developer mode
- Each module row shows: name, discipline, description, installed version, latest available version, status badge
- Tick boxes for install/update/remove
- "Apply" button triggers the update flow

### Update Flow

> **Superseded** by the update sources model: updates are staged and applied at the next start (or in session when
> the module unloads), with rollback; see the [update sources model](../../decisions/2026-07-05-update-sources-model.md).

1. User selects changes and clicks "Apply"
2. **Install:** Download ZIP → extract to modules directory → load module
3. **Update:** Unload module → download new ZIP → replace files → reload module
4. **Remove:** Unload module → delete module directory
5. Progress indicator per module in the dialog

### Hosting Agnosticism

The store connector is abstracted behind an `IModuleSource` interface:
```csharp
public interface IModuleSource
{
    Task<IReadOnlyList<ModuleManifest>> ListAvailableModulesAsync();
    Task<Stream> DownloadModuleAsync(string moduleId, string version);
}
```

Initial implementation: `SharePointModuleSource` using SharePoint REST API with Windows Integrated Auth. Alternative implementations (local folder, HTTP server, GitHub Releases) can be added without changing the store UI or update logic.

---

## Resource Link Commands

Modules can define no-code resource links in their `module.huml`:
```
- ::
  type: "resource-link"
  name: "SharePoint"
  text: "Project SharePoint"
  url: "https://example.sharepoint.com/sites/project"
  icon: "cloud"
```

The core's `ResourceLinkHandler` intercepts button clicks for resource-link buttons and opens the URL via `Process.Start`. This enables:
- **Config-only modules** — a `module.huml` with ribbon config and icons, zero C# code
- **Project-specific link bundles** — deploy as a module with just a HUML file and icons folder

---

## Core Configuration

> **Superseded** by [core-config.md](../../conventions/core-config.md), the schema that ships (the `{year}` token,
> `sources`, the update policy, the machine-wide file). The sample below is that file's start.

The core reads its own config from `%APPDATA%\RadKit\Revit\config.huml` (shared across Revit versions):

```
%HUML v0.2.0
# RAD·kit Core Configuration
modules-directory: "%APPDATA%\\RadKit\\Revit\\{year}\\Modules"
developer-mode: false
log-buffer-size: 1000
log-to-file: true
log-directory: "%APPDATA%\\RadKit\\Revit\\Logs"
```

All paths use Windows conventions (`%APPDATA%`, backslashes). Environment variables and the `{year}` token are expanded
at runtime, so each Revit year scans its own modules directory and never loads assemblies built for another year's API.

---

## Theming

### Ribbon Icons
- Build-time generated PNGs in `_D`/`_L` theme variants
- `ThemeManager` subscribes to `UIThemeManager.ThemeChanged`
- On change, `IconResolver` swaps all ribbon button images to the appropriate variant

### WPF Dialogs
- Use WPF dynamic resources and Revit's theme colours where available
- Core provides a `RadKitTheme` resource dictionary that modules can reference
- Adapts to dark/light mode automatically via Revit's WPF theme infrastructure

---

## Error Handling

### Module Loading Errors
- A module that fails to load (bad HUML, missing assembly, exception in `OnLoad`) is set to `Error` state and **does not prevent other modules from loading**. Each module loads independently.
- The error is logged with full exception details via the core logger.
- The user is shown a summary notification after startup: "N modules loaded, M failed" with a link to the log viewer filtered to errors.
- Modules in `Error` state appear in the store dialog with an error badge. Users can attempt to reinstall or remove them.

### Command Execution Errors
- Commands that throw unhandled exceptions are caught by the core's command proxy (`RadKitCommandProxy`) and logged
  with module and command context. Two paths:
  - A command derived from `RadKitCommandBase` writes a traceback to its block in the Output window, and Revit's
    failure message says "Command failed — see the Output window for details."
  - A plain `IExternalCommand`, or a failure before the command is created (no registered command, an inactive
    module), returns `Result.Failed` with a message that Revit shows in its own failure dialog.
- The module remains active — one command failure does not disable the module.

### Unload Errors
- If `OnUnload()` throws, the exception is logged and the unload proceeds (force-style). The ALC unload is still attempted.
- If the ALC fails to unload (stuck references), the module is marked `Error` with a "restart required" message (see ALC Unload Reliability section).

### Core Version Incompatibility
- If a module's `min-core-version` exceeds the installed core version (or is malformed), the module is set to
  `Error` with a message naming both versions; Module Management shows it. The same holds for every gate in the
  loading flow above (Revit year bounds, RevitAPI major, SDK reference). An update source does not offer a module
  version that needs a newer Core until that Core is installed.

---

## Security

RAD·kit uses a **trusted-module model**. Modules are .NET assemblies with full access to the Revit API, filesystem, and network — the same trust level as any Revit add-in.

**Rationale:** Sandboxing .NET assemblies within a Revit process is impractical. The Revit API requires direct access to COM interop, filesystem, and UI. Any module that can call `IExternalCommand.Execute` inherently has full process access.

**Mitigations:**
- The module store URL is configured by the admin/user — only modules from trusted sources are available.
- Module manifests include `author` for attribution and traceability.
- Future consideration: optional SHA-256 hash in HUML sidecars for integrity verification (confirm ZIP matches expected hash before extraction). Not in v1.0 scope.
- Development-status modules are hidden from non-developer builds, reducing exposure to untested code.

---

## WPF Theming Across Module Boundaries

The core ships a `RadKitTheme.xaml` resource dictionary with styles and colours for dark/light mode. Modules access it via:
1. The core merges `RadKitTheme.xaml` into `Application.Current.Resources` at startup (Revit's WPF Application instance).
2. Modules reference theme resources by key in their XAML: `{DynamicResource RadBackgroundBrush}`, `{DynamicResource RadForegroundBrush}`, etc.
3. On theme change, the core swaps the merged `RadKitTheme.xaml` for the alternate variant, and `DynamicResource` bindings update automatically.

This works across ALC boundaries because WPF resources are resolved at runtime via the shared `Application.Resources` dictionary, not at assembly-load time.

---

## Technology Decisions Summary

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Target framework | net10.0-windows (the Bootstrap net8.0-windows on 2025/2026) | Revit 2025.5+/2026.5+/2027 run .NET 10 (decision-023) |
| Min Revit version | 2025.5 | .NET 10 + AssemblyLoadContext isolation |
| Base framework | Nice3point.Revit.Toolkit | Battle-tested, active community, handles ALC deps |
| UI framework | WPF | Aligns with Revit, better theming than WinForms |
| Config format | HUML (Huml.Net 0.2.0-alpha.1) | Human-editable, supports comments, stricter than YAML (no Norway problem, no implicit coercion) |
| Module isolation | AssemblyLoadContext (collectible) | Enables hot-reload and dependency isolation |
| Icon source | Material.Icons (build-time) | 7000+ icons, strongly-typed, no runtime rendering |
| Module distribution | HUML + ZIP pairs (decentralised) | No central registry to maintain, hosting-agnostic |
| Module distribution (1.0) | Update sources: a folder, a share or a GitHub repository | [Update sources model](../../decisions/2026-07-05-update-sources-model.md); a store is Post-v1 |
| Logging | Custom IRadKitLogger + optional Serilog backend | Rich metadata, module-aware, dockable viewer |
| Naming | RadKit.Revit.* (brand: RAD·kit) | Generic, open-source friendly, memorable |
