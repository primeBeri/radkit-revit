---
paths:
  - "**/Loader/**"
  - "**/Versioning/**"
---

# Loader rules — RadKit

History: `.claude/history/rules/loader.md`. The compatibility gate and path containment: `loader-gate.md`.
Start-up updates (`ResolveStartupUpdates`, `CommitStartupUpdates`, `ReportStartupUpdates`) follow `updater.md`.

## The headless type-load wall

`RevitAPIUI.dll` fails to load outside a running Revit (Win error 126), and the CLR resolves every
**field** type (instance and static) when it loads a type, but a **method-body** reference only when
that method is first JIT-compiled.

- Never add an `Autodesk.Revit.*` **field** to `ModuleRecordState`, `ModuleLoader`, or any type they
  force to load — `new ModuleLoader()` then loads `RevitAPIUI` and every headless loader test dies.
  Keep `System.Windows.*` fields out too, so these types stay testable without an STA thread.
- Pass the Revit application through the loader typed as `object`; cast only inside method bodies
  the headless tests never execute.
- Never derive the running Revit year inside the loader by casting the Revit application — the gate
  path runs headless; take it from the `runningRevitYear` ctor parameter (`App.OnStartup` resolves it
  from `ControlledApplication.VersionNumber`).
- Keep `CommandRegistry` free of Revit-typed fields (it holds `UIApplication` via an AppDomain-store
  property) — `LoadModule` touches it on the success path.
- Keep owned panels / tracked buttons out of the loader record: `ModuleRibbonState` in
  `ModuleRibbonRegistry`, keyed by the module's GUID (`RibbonStateKey`) so they survive `ReloadAll` and a renamed
  folder: live items are named after the GUID (a plain static dictionary, UI thread only).
- Keep `ModuleCompatibilityGate`, `SemVersion`, `CoreVersionInfo` and `PathContainment` free of
  `Autodesk.Revit.*` / `System.Windows.*` — all are headless-tested.

**Headless-safe:** all of `ModuleLoader` (reload, update, disable, enable) once a test injects a fake
`IModuleRibbonSync`. **Reach the ribbon from the loader only through it**; a `RibbonBuilder`,
`ModuleRibbonRegistry` or Revit call in `ModuleLoader` puts the lifecycle back behind the wall
(`ModuleLifecycleTests` fail with `FileNotFoundException: RevitAPIUI`).

## Collectible ALC unload — what pins it

- Keep `InitiateUnload` `[MethodImpl(NoInlining)]`, and keep it nulling `record.LoadContext`,
  `record.Module` and `record.Services` after `Unload()` — a JIT-introduced local or a surviving
  record reference keeps the ALC alive.
- **Never touch the module in the frame that runs `WaitForUnload`** — not even `record.LoadContext is null`
  (use `HoldsLoadContext`): the JIT keeps what the frame read live across the wait and the unload times out.
  `OnUnload` lives in the `NoInlining` `ShutDownAndInitiateUnload`, which returns before the wait; a failed
  load is released only after `LoadModule` returns (`ReleaseIfLoadFailed`). Pinned by `ModuleUnloadCollectionTests`.
- **Call `WpfAssemblyCacheScrubber.Release` before every `Unload()`.** WPF caches every loaded
  assembly strongly once any XAML is parsed (Revit does this constantly), so without it no module
  ALC can ever collect; its canary test fails if a future WPF stops doing this.
- Anything still referencing a module type pins its ALC: static fields, event subscriptions
  (module `OnUnload` must release every one it made), WPF objects, any WPF class the module defined and
  showed, and a module type WPF described through `TypeDescriptor` (a bound source without `INotifyPropertyChanged`, a module
  enum property, a module object shown as content; TASK-327), which .NET never lets go; `WpfAssemblyCacheScrubber`
  clears only the UI thread's binding-engine caches. An unload that misses the bounded GC wait marks the module `Error` ("restart
  Revit"), never silently `Unloaded`, and names what held it (`WpfTypeCachePins`, `TypeDescriptorPins`).
- In a test asserting collection, take the `WeakReference` in a `NoInlining` helper that returns
  **before** the unload/reload call (never in the same frame, as above), then assert the weak reference
  with no extra GC —
  `State == Active` after reload proves nothing (`LoadModule` overwrites the `Error`).
- **Never count on collecting a real module that threw, nor assert it in any test.** Revit's first-chance
  exception logger (`UIFramework.ExceptionLogger`), and headless the `LogCapture` sink, keep the exception, whose
  stack trace pins the ALC. Drop Core's references (`record.Error`), wait briefly (`ReleaseFailedLoad`, which keeps a
  missed ALC in `LeakedLoadContexts`, beside any older one), and load a replacement in a fresh ALC.
- `DefaultContextPolicy.ContractPrefixes` (SDK, Revit, `Wpf.Ui`, WPF) always resolve from the Default
  ALC — a second copy breaks type identity. `_RadKitSharedAssemblyPrefixes` in the SDK targets mirrors
  it (payload filter, `RADKIT005`); `DefaultContextPolicyTests` fails if the two drift, so edit both.
- Revit's .NET platform (`RuntimePlatform`: `Microsoft.NETCore.App` and `Microsoft.WindowsDesktop.App` on the
  TPA list) resolves from Default when the runtime's copy is at least as new as the module's: the Revit API
  returns its types (`Bitmap`). A newer shipped copy serves every reference to that name (Warning); key on
  the shipped copy, never per reference, or one module holds two copies.
  Every other shipped name loads privately; never decide by what Default has loaded, which splits package
  families (decision-024). `ContractSurfaceTests` fails if a shared assembly exposes anything else.

## Core's own dependencies stay un-isolated (1.x; TASK-218, decision-022)

Don't build a Core ALC: it breaks the Default-ALC type-identity contract above. Core's NuGet deps
load into Revit's Default context, so keep Core's `PackageReference` surface minimal — each one is
process-wide collision surface. Decision: `docs/decisions/2026-07-04-core-dependency-isolation.md`.

## Year-scoped runtime state

Side-by-side Revit versions never touch each other's state: everything per-year hangs off the `runningRevitYear`
resolved in step 0 of `App.OnStartup`. Build its paths only through `RadKitPaths` (`src/Shared`), never by hand.

- Shadow copies go to `ShadowCopy\{year}\{pid}\`; `CleanStale` deletes only ended processes' folders (a
  same-year Revit may use one, TASK-172); nothing for a null year.
- `ConfigLoader.Load(…, revitYear)` with a null year leaves `{year}` literal — never guess a year,
  and never bake a year literal into `CoreConfig.DefaultModulesDirectoryRaw`.
- `FileDisabledModulesStore(year)` reads and writes only the year's file. A loader with no year keeps
  disables in memory; a test needing them on disk injects `FileDisabledModulesStore(path)`.
- Module data dirs (`…\RadKit\Revit\Data\{id}`) stay **shared** across years on purpose (settings
  survive an upgrade; `core-config.md`). Never write into a module's own folder at run time: the dev
  deploy deletes every file it did not produce (TASK-112).
- `ShadowCopyHelper.TryDeleteCopy` is best-effort and never throws; call it only after a reload
  reached `Active` on a *different* path, or a disable reached `Unloaded`. `CleanStale` is the backstop.
- Call a module's `OnLoad` / `OnRevitStartup` only inside its load marker (`LoadModule` step 5,
  `RunOnRevitStartup`): a call outside one hides a crash there from the next start (TASK-178). Markers
  are per process, under `%LOCALAPPDATA%` (a PID is machine-local); only a version's returned call clears its ended markers.

## Module identity

- Find the record a destructive action, a reload or the dev loop acts on by its folder (`FindRecordByDirectory`), never
  by GUID: a duplicate folder (TASK-179) shares the GUID, and a module whose module.huml never parsed has none (TASK-304). Change GUID-keyed state (staged update, disabled list, commands,
  pending markers) only when `OwnsGuid`; delete an id-named data dir only when `OwnsIdentity` (TASK-171).

## Test seams

- `IModuleActivator` must own the **whole** load-and-instantiate step (path resolution, containment,
  `new ModuleLoadContext`, `LoadFromAssemblyPath`, `GetType`, `CreateInstance`) — a seam at
  `CreateInstance` alone would still demand a real DLL.
- `RadKitCommandProxy` is constructed by Revit, so its seam is the ambient static
  `RadKitCommandProxy.CommandActivator`, not a ctor parameter.
- `ModuleLoader`'s ctor seams (`IModuleActivator`, `IDisabledModulesStore`, `runningRevitYear`,
  `IModuleRibbonSync`, `IModuleLoadMarkers`) are optional and internal to Core (reached via `InternalsVisibleTo`) — infrastructure, not SDK contract.
- Any test driving a module to `Active` must, in `finally`, `CommandRegistry.UnregisterModule(guid)`
  and `LoadContext.Unload()` every record (the `CleanUp` helper) — the AppDomain-backed registry and
  collectible ALCs otherwise leak between tests.
- Don't re-assert `Validate()` messages in loader tests (`ModuleManifestValidationTests` owns them);
  assert only that validation failure → `Error`. Keep loader tests unskipped.
