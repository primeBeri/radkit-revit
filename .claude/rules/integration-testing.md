---
paths:
  - "src/RadKit.Revit.SDK.IntegrationTests/**"
  - "tools/run-integration-tests.ps1"
  - "src/RadKit.Revit.SDK.Testing/build/**"
---

# In-Revit integration-test rules — RadKit

The NUnit + ricaun.RevitTest tier. Headless load wall and tier split: [`testing.md`](testing.md).
Runbook: `docs/conventions/integration-testing.md`. Rationale: `.claude/history/rules/testing.md`.

## Harness configuration

- **Keep NUnit pinned to exactly `3.13.3`** in `Directory.Packages.props`: the in-Revit runner rejects
  any other version and every test *fails* with `FileLoadException: 'nunit.framework' version 3.14.0 is
  not allowed`. Don't bump it without confirming the adapter accepts the new version.
- **The Revit version comes from the assembly's `RevitAPI` reference** (the per-year
  `Nice3point.Revit.Api.RevitAPI` pin), not `NUnit.Version` — keep it the single source of truth; add
  `NUnit.Version` metadata only to target a *different* Revit.
- Supply adapter knobs (`NUnit.Open/Close/Language/Version/Timeout/Verbosity`) as
  `<AssemblyMetadata Include="NUnit.X" Value="…"/>` items.
- **Inject `UIApplication` into `[OneTimeSetUp]`/`[SetUp]` parameters** and store it in a field;
  `[Test]` methods stay parameterless (older ricaun samples differ — don't copy them).
- Keep the MSB3277 suppression (benign Revit transitive assembly-version conflicts).

- **Never throw an uninitialised Revit exception** (`GetUninitializedObject`; they have no public constructor):
  Revit hangs on the throw and every later test times out. Provoke a real one instead (`CreateRibbonTab` of an
  existing tab, `Commit` of a transaction never started).
- **Project a collection to plain values before asserting** (`.Select(t => t.Button.Name)`, then `Does.Contain`),
  never `Has.Some.Matches<T>` with a guessed `T`: NUnit 3.13 throws `ArgumentException` (`Expected: ValueTuple`3 But
  was: ValueTuple`3`) on an item that isn't exactly `T`, so the assertion never tests its predicate.

## Viewer mode needs BOTH knobs

ricaun has no `/viewer` option and no Revit-argument passthrough. Both of these are required:

1. **`RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer` set in run settings
   `<EnvironmentVariables>`** (SDK.Testing's `build/RadKit.InRevit.runsettings`, which
   `RadKitInRevitTests=true` wires via `<RunSettingsFilePath>`) — never a shell `$env:` export: the
   console is a grandchild of `dotnet test` and the shell var is dropped, so Revit launches licensed.
2. **`NUnit.Open=true`** — forces a fresh Revit; without it the console attaches to an already-running
   Revit and `/viewer` is silently ignored. `NUnit.Close=true` kills the spawned Revit.

- Never put `/language` in that env var: the adapter already adds `/language` from `NUnit.Language`
  (default ENU), so it would double the switch.
- **Tests must stay read-only.** Viewer mode blocks save/sync only on 2025 and 2026 (2027 has none, TASK-258);
  inside `RevitCommandRunner.Run` or a `RevitSaveGuard` saves are refused on every year (TASK-322), but a test's own
  `doc.Save()` outside one writes the model on 2027. Never save.
  `RevitSmokeTests` is the read-only reference.

## Unattended runs and the unsigned-add-in prompt

- All tests reporting **"Timeout"** after 10 minutes = a session-wide block, almost always Revit's
  modal *"publisher could not be verified"* prompt on an unsigned build — not an assertion failure.
- Fix it with a **trusted** signing cert (config in `radkit.signing.local.props`; see
  [`build-release.md`](build-release.md) § Authenticode signing). Without one, click **Load Once** from a poll loop
  running beside the suite (`revit-manual-test-checklist` › *Running it yourself*).
- Never try to suppress it with `HKCU\…\CodeSigning\<ClientId>=1` registry trust — it doesn't work.

## Loader tests (real ALC, real `ModuleLoader`)

- Internal Core types are reached via `[InternalsVisibleTo("RadKit.Revit.SDK.IntegrationTests")]`; the
  test-bin `Core.dll` is inert — the runtime binds to the production add-in's already-loaded Core, so
  `ModuleLoader`/`CommandRegistry` are shared singletons. Use unique fixture GUIDs and `finally`
  cleanup so nothing leaks between tests.
- **Proving ALC collection on reload/update:** take the `WeakReference` in its **own**
  `[MethodImpl(MethodImplOptions.NoInlining)]` helper (`WeakRefToAlc`) that **returns before** you
  call `ReloadModule`/`UpdateModule` — never read `record.LoadContext` in a frame that is still on the
  stack during the call: the JIT temp pins the ALC through the loader's wait (TASK-122; the old
  "weak ref + reload in one helper" pattern did exactly this). Then assert the `WeakReference`
  **straight after the call, with no GC loop of your own** — a test that needs its own loop is hiding
  a pin. Parse XAML while the module is loaded
  (`ParseXamlWhileLoaded`) so WPF's assembly caches are exercised as in real Revit. Never assert
  `record.State == Active` — `LoadModule` overwrites the unload `Error`, so a leak hides behind Active.
- **Never measure unload in a Revit session where rvt-mcp has run a script:** from then on every
  module's unload times out, start-up-loaded ones included. Use this tier, or drive the session without
  rvt-mcp (`revit-manual-test-checklist` › *Running it yourself*, step 4a).
- **Fixture projects are nested under the test project:** keep `<Compile Remove="Fixtures\**" />` (+
  `None`/`EmbeddedResource`) or their sources and generated `obj` attributes are swept in (CS0579).
- A test that disables a module injects a temp store, `new ModuleLoader(disabledStore: new
  FileDisabledModulesStore(path, legacyPath))`: a bare loader writes the user's real `%APPDATA%` list.

## Ribbon / dispatch / availability tests

- **Build into the existing "RAD·kit" tab, each fixture identity once per session.** Tests only have
  `UIApplication`, so use `BuildModuleRibbon` (not startup-only `BuildAll`). Revit's item-name registry is
  append-only: a second build of the same GUID and panel fails on every button, logged and not thrown, so a
  test can pass on another test's buttons. Give each building test its own identity
  (`RetargetedRibbonFixture`), and keep build + reload assertions for one identity in one test.
- **Test dispatch via `RadKitCommandProxy.ResolveAndInitialize(...)`**, never `Execute` (it
  dereferences the unconstructable `ExternalCommandData`); invoke the resolved command with `null`
  command data. See [`commands.md`](commands.md).
- Availability slots are directly testable: instantiate a `RadKitAvail_*` slot,
  `CommandRegistry.RegisterAvailability(slot.FullName, preset)`, call `IsCommandAvailable(uiApp, null)`.
- **Document-dependent presets need a real opened model:** `NewProjectDocument` never becomes
  `ActiveUIDocument`, so open `SampleModels.Basic` (committed at `src/RadKit.Revit.SDK.Testing/build/samples/sample.rvt`,
  and shipped to module repositories in SDK.Testing, so keep it free of user paths and names). Prefer a link-free model; otherwise a
  `DialogBoxShowing` handler must dismiss the unresolved-references prompt
  (`OverrideResult(CommandLink1)`) or the run hangs to the timeout.
- A document opened with `OpenAndActivateDocument` **cannot be closed** from the API: assert no-document
  presets first, then open it and leave it open. Close what `OpenDocumentFile` opened, in `finally`.
- Keep the sample model in the **oldest supported year's format** (2025 now), and the fixture modules'
  `min-revit-version` at that year: Revit opens older formats but never newer ones, and the update path
  gates on the running year, so either one pinned higher fails every older year's run. Re-save it from Revit with `TEMP` outside the user
  profile and into a neutral folder (`C:\temp`): Revit stores both paths, and the username, in the file.
  The smoke test derives the
  expected year as `2000 + RevitAPI major` — never hard-code a year.
