# History: .claude/rules/loader.md

Condensed into rules-plus-history form on 2026-11-08. Entries below hold the narrative, task IDs and
reasoning removed from the rule file; the original text is preserved near-verbatim where it carried
reasoning.

## Core dependency isolation · Core's NuGet deps stay in the Default ALC until Revit 2027
- **Date / task:** 2026-07 · TASK-082 (MV-11); follow-up PV-12 → TASK-109
- **Rule now:** loader.md › *Core's own dependencies stay un-isolated (until Revit 2027)*
- **Why:** Core's NuGet deps load into Revit's **default** context (DLL-hell exposure accepted for
  V1). A hand-rolled Core ALC breaks the `DelegateToDefaultPrefixes` type-identity contract
  (SDK/Wpf.Ui MUST resolve from the Default ALC for modules and split-scope theming to work).
- **Evidence:** The Nice3point Toolkit removed its ALC isolation (2026.0.0, and empirically from
  2025.2.0 too — verified, so the R25 build is NOT silently isolated). Revit 2027 ships native
  isolation. Decision record: `docs/decisions/2026-07-04-core-dependency-isolation.md`.
- **Rejected:** a hand-rolled Core `AssemblyLoadContext` (breaks type identity with modules);
  relying on Toolkit isolation (gone).
- **Superseded entries:** —

## Year-scoped runtime state · everything per-year flows from App's step-0 year
- **Date / task:** 2026-07 · TASK-081 (MV-03), TASK-041
- **Rule now:** loader.md › *Year-scoped runtime state*
- **Why:** side-by-side Revit versions must never touch each other's state. `runningRevitYear` is
  resolved by App in **step 0** of `OnStartup` (before config load — the config needs it for the
  `{year}` token).
  - Shadow copies: `ShadowCopyHelper.Copy/CleanStale(int? revitYear)` scope to
    `%TEMP%\RadKit\ShadowCopy\{year}\`. `CleanStale(null)` deletes nothing because the un-scoped
    base root *contains* the year subtrees; a null-year sweep would wipe every running version's
    copies — this was the pre-MV-03 bug.
  - `{year}` token: `ConfigLoader.Load(path, out problems, int? revitYear)` expands `{year}` in
    `modules-directory`/`log-directory`; null leaves it literal. The generated default uses the
    token.
  - Disabled store: `FileDisabledModulesStore(int? revitYear)` →
    `%APPDATA%\RadKit\Revit\{year}\disabled-modules.txt`, with a read fallback to the legacy
    un-scoped file when the scoped one doesn't exist yet (one-time migration; first Save writes the
    scoped file, which then wins). `ModuleLoader`'s default store is
    `new FileDisabledModulesStore(runningRevitYear)`, so a bare `new ModuleLoader()` (tests,
    integration fixtures) uses the legacy path.
  - Data dirs stay shared (`…\RadKit\Revit\Data\{id}`) — policy decision so module settings survive
    a Revit upgrade; `docs/conventions/core-config.md`.
- **TASK-041 riding the same file:** `ShadowCopyHelper.TryDeleteCopy(path)` best-effort-deletes one
  no-longer-in-use copy — containment-checked against the shadow **base** root (refuses anything
  outside), never throws. Called from `ReloadModule` (old copy, only when the reload reached `Active`
  and produced a *different* path) and `DisableModule` (only when unload reached `Unloaded` — an
  unload-timeout `Error` means files may still be locked). Startup `CleanStale` remains the backstop.
- **Evidence:** `ShadowCopyTests`, `DisabledModulesStoreTests`, `ConfigLoader` tests.
- **Rejected:** guessing a year when none is known; year-scoping module data dirs (would lose
  settings on upgrade).
- **Superseded entries:** the pre-TASK-081 un-scoped shadow root and disabled-store path.

## Compatibility gate · environment checks live in the loader, not `Validate()`
- **Date / task:** 2026-07/08 · TASK-078, TASK-079 (`min/max-revit-version`), TASK-062
  (`min-core-version`) — milestone RV1-C
- **Rule now:** loader-gate.md › *Compatibility gate — in the loader, never in `Validate()`*
- **Why:** `ModuleCompatibilityGate.Check(manifest, runningRevitYear, coreVersion)`
  (`Loader/ModuleCompatibilityGate.cs`) runs in `LoadModule` after `Validate()` and before shadow
  copy / activator, so an incompatible module is a clear `Error` ("Incompatible module: …" naming
  both sides) before any file I/O or assembly load, instead of a `MissingMethodException` deep inside
  a command after the ALC whitelist rebinds RevitAPI across versions. `Validate()` checks manifest
  *shape* only (SDK-side, environment-free).
- **Year plumbing:** the running Revit year enters `ModuleLoader` as an optional ctor param
  (`runningRevitYear`, third seam alongside `IModuleActivator`/`IDisabledModulesStore`), resolved by
  `App.OnStartup` from `ControlledApplication.VersionNumber`. Deriving it in the loader by casting
  `_revitApplication` was rejected: the gate path executes headless, and a method body that casts to
  `UIControlledApplication`/`UIApplication` JIT-loads `RevitAPIUI` at first call (win-error-126).
  `null` year = unknown → skip Revit-year checks; existing `new ModuleLoader()` call sites keep
  pre-gate behaviour for the year checks.
- **`min-core-version`:** malformed → hard error — the hard-fail contract from the TASK-061 audit
  (a compatibility gate that cannot be read must not be silently ignored).
- **Versioning:** `Versioning/CoreVersionInfo.Current` comes from the central `<Version>` in
  `Directory.Build.props` via `AssemblyInformationalVersion`; the .NET SDK appends a SourceLink
  `+sha` suffix, which `SemVersion` treats as build metadata and ignores. `Versioning/SemVersion` is
  the repo's only SemVer parse/compare (full SemVer 2.0 §11 precedence, lenient 1–3-component core,
  e.g. `"1.0"`); intended for reuse by the RV1-F updater. `System.Version` rejected — can't rank
  prerelease tags.
- **Evidence:** `ModuleCompatibilityGateTests`, `SemVersionTests`, `CoreVersionInfoTests`, plus
  loader-level cases in `ModuleLoaderTests`. Test-fixture consequence at the time: pre-RV1-C fixtures
  declared `min-core-version: "1.0.0"`, which now gated out; `WriteValidModule` was changed to
  default to `"0.9.0"` (the central version as of 2026-11-08) and parameterises all three fields.
- **Rejected:** putting the comparisons in `ModuleManifest.Validate()` — would drag Core's version
  identity into the SDK contract assembly.
- **Superseded entries:** huml.md's earlier note that the compatibility fields were an "unenforced
  gap until RV1-C".

## Path containment · one helper for every manifest-supplied segment
- **Date / task:** 2026-06/07 · TASK-067, TASK-068 (review findings QC-05, QC-06); updater site
  added later (RV1-F, `UpdateStaging`)
- **Rule now:** loader-gate.md › *Path containment — one helper for every manifest-supplied segment*
- **Why:** `PathContainment.ResolveContained(root, relative, description)` (`Loader/PathContainment.cs`)
  is a purely lexical `GetFullPath` + `root + separator` prefix check that throws
  `InvalidOperationException` on escape. Original three sites:
  1. `ReflectionModuleActivator.CreateModule` — `ShadowCopyPath + Manifest.Assembly` (pre-existing
     inline check, moved here verbatim).
  2. `RadKitCommandProxy.ResolveAndInitialize` — the cross-ALC dispatch load of the same pair
     (previously had **no** check — QC-06; the two sites enforced different invariants on the same
     operation).
  3. `ShadowCopyHelper.Copy` — the shadow destination built from `Manifest.Id` (QC-05). Defence in
     depth: the primary gate is `ModuleManifest.Validate()`, which now rejects an `id` containing
     separators/traversal/rooted values (mirroring the `Assembly` bare-filename rule) so a bad id
     lands the module in `Error` before any file I/O. The containment guarantee the `assembly` check
     was built on silently assumed the shadow root itself was escape-proof — it wasn't until this.
  A fourth site, the updater's fresh-install directory (`UpdateStaging`), joined later.
- **Evidence:** `ModuleManifestValidationTests` (hostile-id theory), `ShadowCopyTests` (hostile ids
  throw before any write).
- **Rejected:** per-site hand-rolled checks (they diverged — QC-06).
- **Superseded entries:** —

## Loader record Revit-free · the type-load-vs-JIT field gotcha
- **Date / task:** 2026-06 · TASK-020
- **Rule now:** loader.md › *The headless type-load wall*
- **Why:** the CLR, when it loads a type, eagerly resolves the type of every field (instance and
  static) to compute layout, loading each field type's assembly; a method-body reference is
  JIT-resolved lazily on first invocation. The old `ModuleRecord.OwnedPanels : List<RibbonPanel>` /
  `TrackedButtons : List<(PushButton,…)>` fields forced `RevitAPIUI.dll` to load at
  `new ModuleLoader()` (the loader holds `List<ModuleRecordState>`); `RevitAPIUI.dll` has native
  Revit deps and fails outside Revit (Win error 126) — which is why all four `ModuleLoader` tests were
  `[Fact(Skip=…)]`. Removing those fields made the record (`Loader/ModuleRecordState.cs`) load cleanly.
  The headless path (`LoadAllWithoutStartup` → `LoadModule` error paths → `SnapshotModules`) touches
  only Revit-free types (`ModuleManifest`, `ModuleLoadContext`, `ShadowCopyHelper`,
  `RadKitServiceProvider`). `LoadModule` references `Ribbon.CommandRegistry` (static class) safely
  because it stores its `UIApplication` via an AppDomain object-store property, not a typed static
  field.
- **Evidence:** `ModuleLoaderTests` run headless since TASK-020/021.
- **Rejected:** keeping the fields and skipping the tests.
- **Superseded entries:** —

## Ribbon state moved to the ribbon layer · `ModuleRibbonRegistry`
- **Date / task:** 2026-06 · TASK-020
- **Rule now:** loader.md › *The headless type-load wall* (ribbon-state bullet); details in ribbon.md
- **Why:** owned panels and tracked buttons are held by `ModuleRibbonState` in
  `ModuleRibbonRegistry` (`Ribbon/ModuleRibbonRegistry.cs`), keyed by `DirectoryPath`.
  `RibbonBuilder` resolves via `ModuleRibbonRegistry.GetOrCreate(record.DirectoryPath)`;
  `ModuleLoader.EnableModule` branches on the Revit-free `ModuleRibbonRegistry.HasOwnedPanels(dir)`.
  Keyed by directory (stable across reloads) so ribbon state survives `ReloadAll` re-creating records
  — the snapshot/restore in `ModuleLoader.ReloadAll` was removed. Panels can't be removed from the
  Revit ribbon, so entries persist for the session (matching the previous OwnedPanels-on-record
  semantics). Plain static `Dictionary`, not AppDomain-backed: ribbon construction/theming runs only
  in Core's Default ALC on the UI thread; the cross-ALC dispatch path uses `CommandRegistry`.
- **Rejected:** snapshot/restore of ribbon state across `ReloadAll`.
- **Superseded entries:** —

## Activator seams · inject modules/commands without a DLL
- **Date / task:** 2026-06 · TASK-021 (ref `Review_20260621.md` §3.3 / Phase 1.2)
- **Rule now:** loader.md › *Test seams*
- **Why:** `IModuleActivator` (`Loader/IModuleActivator.cs`, default `ReflectionModuleActivator`)
  owns the whole load-and-instantiate step returning `(ModuleLoadContext, IRadKitModule)`; a seam at
  `CreateInstance` only would still demand a real DLL. `ICommandActivator`
  (`Commands/ICommandActivator.cs`, default `ReflectionCommandActivator`) is an ambient static
  `RadKitCommandProxy.CommandActivator` because Revit constructs the pre-compiled `RadKitProxy_XXXX`
  subclasses. The proxy dispatch path is still verified manually in Revit (needs
  `ExternalCommandData`); the command seam exists for symmetry/future coverage, not a new test. Both
  defaults reproduce the previous inline `Activator.CreateInstance` exactly — zero production change.
  Seams are internal to Core (via `InternalsVisibleTo("RadKit.Revit.SDK.Tests")`).
- **Evidence:** `ModuleLoaderTests.LoadAll_ModuleOnLoadThrows_SetsModuleToErrorState` (LOAD-04 error
  isolation): `FakeModuleActivator` returns a `ThrowingModule` for one id and a `NoOpModule` for
  another — the former ends `Error`, the latter `Active`. After this no loader test remained skipped.
- **Rejected:** seam at instantiation only.
- **Superseded entries:** —

## Headless-testable loader surface · what may run outside Revit
- **Date / task:** 2026-06 · TASK-022; TASK-043 (disabled-store seam); QC-19 characterisation
  tests; ref `Review_20260621.md` §7.1
- **Rule now:** loader.md › *The headless type-load wall* (safe / manual lists) and *Test seams*
- **Why:** `DispatchRevitStartup` is safe because it only calls `module.OnRevitStartup(object)` on
  the fake and does not touch the ribbon. Until TASK-161, `DisableModule`/`EnableModule`/`ReloadModule`/`ReloadAll`
  called `RibbonBuilder`/`AdWindowsBridge` bodies (`HideModulePanels`, `SyncModuleButtons`,
  `RebuildModule`, `BuildModuleRibbon`); the called method's *signature* is Revit-free
  (`ModuleRecordState`), so only executing its body triggers the load.
- **TASK-043:** `ModuleLoader` gained an optional `IDisabledModulesStore` ctor parameter (default
  `FileDisabledModulesStore` → per-user `%APPDATA%` file). The disabled-on-scan branch
  (`disabledGuids.Contains(...)` → `Disabled`, `Module == null`, never instantiated) is
  headless-tested in `ModuleLoaderTests.LoadAll_DisabledGuidOnScan_…` with a fake store. Static
  `DisabledModulesStore` gained explicit-path `Load(path)`/`Save(guids, path)` overloads for the
  QC-19 characterisation tests (`DisabledModulesStoreTests`: round-trip, missing file, malformed
  lines, dedupe); production keeps parameterless forms. TASK-081 then year-scoped the default path
  touching only `FileDisabledModulesStore`/`DefaultPath` — as the seam intended.
- **Evidence:** `ModuleManifest.Validate()` is exhaustively unit-tested in
  `ModuleManifestValidationTests`; loader tests assert only the integration (failure → `Error`).
- **TASK-161 (2026-12, N-06):** the loader's ribbon calls moved behind an internal
  `IModuleRibbonSync` (`HidePanels`, `SyncButtons`, `RestorePanels`), injected like
  `IModuleActivator`; the default `RibbonBuilderModuleSync` wraps the statics unchanged, including
  `EnableModule`'s restore-or-build branch and its `is UIApplication` check, so `ModuleLoader` names no
  Revit type. `CommandRegistry` stays outside the seam (Revit-free; the tests rely on the real one).
  `ModuleLifecycleTests` cover Disable/Enable, reload (and `ReloadAll` from a fixed Error module), and
  the Updated / RolledBack / StagedForRestart update outcomes; run with the default sync, 8 of 9 fail on
  `RevitAPIUI`. Rejected: putting `CommandRegistry.UnregisterModule` behind the seam too.
- **Superseded entries:** the "Manual/in-Revit only" list (`DisableModule`, `EnableModule`,
  `ReloadModule`, `ReloadAll`) — replaced at TASK-161 by "all headless-safe behind the seam".

## ALC-pinning rules · added to the rule file during condensation
- **Date / task:** 2026-11-08 condensation; source material TASK-026 (in-Revit loader tests) and the
  `ModuleLoader.InitiateUnload`/`WaitForUnload` code
- **Rule now:** loader.md › *Collectible ALC unload — what pins it*
- **Why:** several code comments (`LoaderIntegrationTests.cs` "strong local … see loader.md",
  `src/modules/Directory.Build.props` and `RadKit.Revit.SDK.targets` "break type identity
  (loader.md)") cited loader.md for guidance it did not contain; the pinning material lived in
  testing.md's TASK-026 section. Added here so the citations resolve.
- **Evidence:** TASK-026: a strong local to the old ALC pins it through the loader's own
  `WaitForUnload` GC pass; `LoadModule` overwrites the `Error` that `UnloadModule` would have set, so
  a leak hides behind `Active` — assert the `WeakReference`. `WaitForUnload` now does up to 15
  `GC.Collect` passes with a 100 ms yield after the third (RV1-F S3 smoke: back-to-back collections
  starved background unloading); testing.md's TASK-026 note still says "10-iteration".
- **Superseded entries:** —

## Module ALCs never unloaded — two pins · TASK-122
- **Date / task:** 2026-11-08, TASK-122 (live Revit 2026.4 / .NET 8.0.33; rvt-mcp `send_code`,
  `dotnet-dump` + a ClrMD heap-walk)
- **Rules now:** loader.md › *Collectible ALC unload* (split-frame + scrubber bullets);
  integration-testing.md › *Proving ALC collection* (no own GC loop; rvt-mcp caveat)
- **Why:** every reload/update since the project began logged "ALC … did not unload within timeout"
  and marked the module Error; Update Modules always fell back to restart.
- **Evidence:** (1) `UnloadModule` called `OnUnload` in a try/catch in the same frame as
  `WaitForUnload`: real method → timeout 2060 ms; same-frame replica → timeout; OnUnload+initiate in a
  NoInlining callee → collected 101 ms. Bisect modules all timed out inside `ReloadModule` but were
  collected ~90 ms after it returned — which is why `LoaderIntegrationTests` needed its own GC loop.
  (2) gcroot: `WpfSharedXamlSchemaContext._xmlnsInfo` (ConcurrentDictionary<Assembly,XmlNsInfo>) and
  the static `SafeSecurityHelper._assemblies` in PresentationCore/WindowsBase/System.Xaml held the
  module `RuntimeAssembly` → `LoaderAllocator`; WPF's weak table is used only for `IsDynamic`
  assemblies. Removing the entries → collected immediately.
- **Ruled out:** bare collectible ALC; Revit event subscribe/unsubscribe; DeveloperMode/file logging;
  real ribbon build ± icons; `CommandRegistry`; profiler/debugger.
- **Trap hit during the investigation:** modules loaded while rvt-mcp compiled a script stayed pinned
  with no managed path (ClrMD BFS over all non-weak roots + dependent handles found nothing) — an
  artefact of the tool, not RAD·kit.
- **Superseded entries:** the "drive your own GC loop" guidance (integration-testing.md) and the
  RV1-F S3 belief that unload failures were GC pacing.
- **Follow-up (same day):** with the production fix deployed, the in-Revit reload/update tests still
  timed out. Cause: the TASK-026 test helper read `record.LoadContext` (for the WeakReference) in the
  SAME frame that called `ReloadModule`, so its JIT temp pinned the ALC through the loader's wait —
  the same mechanism as defect (1), in the test. Measured: alive after `UnloadModule` and after a GC
  inside that helper; collected after 1 GC once the helper returned. Headless was immune because its
  `WeakRefToAlc` helper returns before `UnloadModule`. Proven both ways: pre-fix ModuleLoader → both
  in-Revit tests fail; fixed → 12/12 pass (reload 103 ms, in-session update 112 ms).

## A module that threw cannot be relied on to unload (TASK-162, 2026-12-08)

- **Found:** the start-up rollback's `ReleaseFailedLoad` never collected the failed version's ALC in
  Revit 2026 ("did not unload" in every in-Revit run).
- **Tried and rejected:** clearing `record.Error` alone, and displacing the thread's last thrown
  exception with a throw/catch of Core's own: neither changed it.
- **Measured:** an in-Revit diagnostic listed `AppContext.FirstChanceException` subscribers:
  `UIFramework.ExceptionLogger.FirstChanceHandler` (Revit itself) and an Enscape handler. Both receive
  every exception thrown in the process; the exception's stack trace pins the collectible code.
- **Now:** Core drops its own reference (`record.Error`), waits 3 GC passes instead of 15 (the restore
  no longer blocks start-up for ~1.5 s), logs at Information, and the in-Revit test asserts no stale
  error instead of collection. The restored version loads in a fresh ALC from its own shadow copy.
- **Also:** `loader.md` was over its 8 KB budget; the compatibility gate and path containment sections
  moved to `loader-gate.md`, scoped to their call sites.

## Shipped names load privately, except the contract and Revit's .NET platform (TASK-220, 2026-12-08)

- **Replaced:** TASK-181's rule (a shipped `System.*`/`Microsoft.*` name delegates when the Default ALC
  serves it at >= the referenced version, read from the TPA list and `AssemblyLoadContext.Default.Assemblies`,
  never `AppDomain.GetAssemblies()`).
- **Why:** TASK-126/181's review showed a per-name choice can split a package family (`X` from Default,
  `X.Abstractions` private) and fail as InvalidCast/MissingMethod deep in module code. Revit's TPA list
  carries the ASP.NET Core shared framework, so most `Microsoft.Extensions.*` names would be served. The
  owner chose "a module always uses the copies it ships".
- **First cut, wrong:** everything shipped loaded privately. The check behind it read only NuGet
  dependency lists, which never show inbox framework assemblies; the readiness review read the shared
  assemblies' public signatures: `RevitAPI` returns `System.Drawing.Bitmap`, `Nice3point.Revit.Extensions`
  returns `ImmutableDictionary`. A module's own newer copy would bind a different type.
- **Second cut, wrong:** platform names always delegated. The re-check: `Microsoft.Extensions.*` 11 (current
  since .NET 11 in November 2026) references `System.Text.Json` 11 and friends; Revit runs .NET 10, whose
  binder refuses the higher reference, lazily, mid-command, after other add-ins' `AssemblyResolve`
  handlers. Master's rule had loaded the private copy. Reproduced headless with .NET 10's System.Text.Json
  in the .NET 8 test process (FileNotFoundException).
- **Now:** decision-024. Contract names and unshipped names delegate. Revit's .NET platform
  (`RuntimePlatform`: the `Microsoft.NETCore.App` and `Microsoft.WindowsDesktop.App` folders on the TPA list,
  so no list to keep) delegates when the TPA copy is at least as new as the shipped copy, otherwise the
  shipped copy serves every reference (Warning). Keyed on the shipped copy because the third review showed
  a per-reference gate puts a helper's 10.0 reference on Default and the 11.0 ones on the private copy: two
  System.Text.Json in one module. Everything else loads privately. `ContractSurfaceTests` scans the shared
  assemblies' public signatures by metadata; on its first run it found `AdskRcManaged`, now a contract name.
- **Also:** linking the Revit API reference assemblies into the test project as `None` items made
  reference resolution copy `RevitAPI.dll` into the test output root; they are copied after the build instead,
  and `ContractSurfaceTests` fails if `RevitAPI.dll` appears beside the tests.

## 2026-12-09: never write into a module's folder at run time (TASK-112)

- RadKitDeployModule now mirrors the payload, deleting every other file in Modules\{AssemblyName}, so a dropped
  dependency can't keep resolving in the dev deploy. A grep of Core showed nothing writes inside a module folder
  (updates move the whole folder; data lives in Data\{id}). The rule keeps it that way. Rejected: an opt-out
  property (AC#4 freezes the SDK's MSBuild surface).

## 2026-12-10, TASK-180: one builder for year-scoped paths

The staging root, update cache, disabled-modules list and shadow-copy root were each built by hand: in
`CoreStagingLayout`, `UpdateCatalogue`, `DisabledModulesStore` and `ShadowCopyHelper`. `RadKitPaths` (`src/Shared`,
linked into the Bootstrap and Core) now builds them all, and `RadKitPathsTests` pins every value in both copies. The
task asked for it "in the Bootstrap assembly". That was rejected: Core may not bind a Bootstrap type (decision-017's
binding rule). The year-scoped intro in `loader.md` now names the builder. Smoke note: Revit gives each process its
own `%TEMP%\{guid}\`, so look for shadow copies through the process (`Path.GetTempPath()` in rvt-mcp), not the user's
TEMP.

## TASK-178: crash-on-load markers (2026-12-10)

A module that crashed Revit in `OnLoad` or `OnRevitStartup` was loaded again at every start. A marker,
`{year}\Loading\{guid:N}-{pid}`, is now on disk during each such call; one whose process has ended keeps that module
version out at the next start until the user retries. Rejected: one file per module (`{guid}`, the task's wording) —
two same-year Revits load the same modules at once, and one would delete the other's marker; deleting the marker
when it is first found — a module that crashes at every start would then alternate crash and skip. Kept: a version
installed since the crash (a staged update) is not kept out, or the start-up update path would roll back what may
be the fix. The rule added to `loader.md`: every `OnLoad` / `OnRevitStartup` call goes through the marker.
Review (Pass 1) changes: the markers moved to `%LOCALAPPDATA%` (redirected roaming AppData would make another
machine's live marker look like a crash); `Leave` clears ended processes' markers only after a call that returned (a
throwing new version had erased the crash evidence of the version a start-up rollback then restored); the start's
markers hold for its rollbacks too, and the Output block is written after them; the retry is Reload Modules only
(Module Management offers no action on an Error row).
Re-check: the sweep is per version (v2's `OnLoad` returning had erased v1's marker before an AfterStartup rollback
restored v1), and `EndStartup` ends the start's evidence (an Enable retry, then an in-session rollback, kept a
running version out). An older version's marker now stays until that version runs again: tiny, and still true.

## A failed load's ALC is released, and the wait no longer pins it (TASK-207, TASK-271, 2026-12-10)

- **Found:** a module whose `OnLoad` threw kept its ALC on the record until its next load, and an instance whose
  `OnRevitStartup` threw never got `OnUnload`. Headless, `ReleaseFailedLoad` never collected anything: its
  `record.LoadContext is null` check sat in the frame that ran `WaitForUnload`. Measured: weak reference alive
  after 15 GC passes; collected after 1 once the read moved into the `NoInlining` `HoldsLoadContext`. So
  TASK-162's "Revit's exception logger pins it" was never measured apart from this pin; it may still hold.
- **Also measured:** a collectible ALC that is never `Unload()`ed is collected once unreferenced, so the
  activator's abandoned ALC (missing entry type) needs nothing.
- **Now:** the release runs after `LoadModule` returns (`ReleaseIfLoadFailed`); `OnUnload` only when `OnLoad`
  returned; a missed wait keeps the weak reference so `HoldsLoadedCode` stays true and the copy is kept.
  Disable, Reload Modules and an inactive update release an Error instance; the update only after
  `CheckStaged`, inside the staging lock (review I-1).

## Destructive actions are keyed by folder, not GUID (TASK-171, 2026-12-11)

- **Found (review Pass 1):** Remove looked its module up by GUID, as Disable, Enable and Update do. A module folder
  copied in Explorer is a second record with the same GUID, in Error, whose message says "Remove one of the two
  folders"; Remove on that row would have removed the original, and with the box ticked deleted its settings.
  Harmless for undoable actions, data loss for a destructive one.
- **Now:** Remove finds the record by its folder. `OwnsGuid` (no other record has the GUID) gates everything keyed
  by the GUID; `OwnsIdentity` (GUID and id both unique) gates the id-named data dir. A record without its own GUID
  is removed by folder only, and a held file refuses instead of leaving a GUID-keyed pending marker.
- **Rule:** one line in `loader.md` › Module identity, as a new destructive action would be designed around the GUID
  lookups before any test caught it. The duplicate test in `ModuleLifecycleTests` pins Remove. TASK-300 covers
  the undoable actions. Also from Pass 1, not a new rule: `updater.md` already said to delete module folders only
  through the rename-first helpers; the first version used `Directory.Delete` across volumes anyway.
- **Condensed for budget:** the "Start-up updates" section (a pointer to `updater.md`) moved into the header line.

## TASK-105 (2026-12-11): a module that threw is not collected headless either

- **Task:** a retry from Error releases the instance whose `OnRevitStartup` threw, then loads the fix. Pass 1
  suggested a real-ALC headless test of that release, since the fake activator's modules sit in the Default ALC.
- **Measured:** with HappyEntry's `UIApplication` branch moved into its own method so it compiled headless, the test
  passed alone and failed in the full suite, the ALC still alive. A reference kept across the release (the mutation)
  failed it alone too. The full-suite cause: `LogCapture` keeps every `LogEvent`, so the exception Core logs for the
  failed start-up stays alive and its stack trace pins the ALC. The same mechanism as the boxed-enum case in
  `testing.md`.
- **Rule:** the `loader.md` line said "nor assert it in an in-Revit test", which read as permission to assert it
  headless; it now says any test, naming both holders. `testing.md` gains the exception case. Test removed.
