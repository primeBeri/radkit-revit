# Integration testing — RAD·kit

> Part of the RAD·kit testing runbook — see [`testing.md`](testing.md) for the overview, the
> unit-vs-integration decision guide, and the Viewer-mode boundary. This page is the **in-Revit
> deep-dive**.

RAD·kit has **two test tiers**. Know which one you are touching:

| Tier | Project | Runner | Speed | Needs Revit running? |
|------|---------|--------|-------|----------------------|
| **Unit (headless)** | `src/RadKit.Revit.SDK.Tests` (xUnit) | `pwsh tools/run-tests.ps1` | milliseconds | No — Revit assemblies cannot even load (see `.claude/rules/testing.md`) |
| **Integration (in-Revit)** | `src/RadKit.Revit.SDK.IntegrationTests` (NUnit) | `pwsh tools/run-integration-tests.ps1` | tens of seconds (Revit startup) | Yes — launches the local Revit of the build's year (2025, 2026 or 2027) |

The two are **separate projects** on purpose: the millisecond TDD loop (`run-tests.ps1`) must never
pay for Revit startup. `run-tests.ps1` targets only the unit csproj, so it never picks up the
integration suite.

## What the integration tier is

The integration suite uses [`ricaun.RevitTest`](https://github.com/ricaun-io/ricaun.RevitTest) — an
**NUnit** test adapter that, on `dotnet test`:

1. reads the target Revit version from the test assembly's `RevitAPI` reference,
2. launches that local Revit, installs a temporary add-in,
3. runs the `[Test]` methods **inside the live Revit process**, and
4. streams results back to the test runner.

This is how the Revit-bound framework paths (loader, ribbon, command dispatch) get automated coverage
that the headless tier physically cannot provide.

## How to run it

```pwsh
pwsh tools/run-integration-tests.ps1
# or directly:
# from INSIDE src/RadKit.Revit.SDK.IntegrationTests (its nested global.json selects VSTest):
dotnet test RadKit.Revit.SDK.IntegrationTests.csproj
```

Requirements:

- **The Revit year you build for, installed locally**: the build configuration picks it (`-c "Debug R25"`,
  `"Debug R26"`, `"Debug R27"`; plain `Debug` is the dev default in `Directory.Build.props` → `RevitYear`), and the
  adapter launches that year's Revit.
- Close any modal dialogs in Revit; the adapter drives the running instance.
- Each run starts a fresh Revit and closes it afterwards (`NUnit.Open` and `NUnit.Close`), so every run
  pays Revit's cold start.

### Viewer mode — how it is enforced

The harness runs against **Revit in Viewer mode** (the free download) — no commercial licence
checkout. This is wired so every run is deterministic, even on a machine that also has a licensed
Revit open.

> **Revit 2027 has no Viewer mode.** Autodesk removed it in 2027, and Revit 2027 ignores `/viewer`: its journal
> records `[Jrn.ViewerMode] 0` and `License mode: User` (TASK-258, 2027.3). On 2027 a run takes a licence, and only
> SDK.Testing's save guard stops a save (below).

**Saves are refused on every year (TASK-322).** `RevitCommandRunner.Run` installs a `RevitSaveGuard` around every
command it runs. The guard cancels Revit's `DocumentSaving`, `DocumentSavingAs` and `DocumentSynchronizingWithCentral`,
so a command's save never starts, and the run lists it in `CommandRun.RefusedSaves` (diagnostic text: assert on the
count, or that a line contains the document's title). A save Revit would not let it refuse fails the run. A command that throws after a
refused save makes the runner throw an `InvalidOperationException` naming the save and `CommandRunOptions.AllowSaves`.
In Viewer mode (2025, 2026) Revit refuses the save itself, with `Autodesk.Revit.Exceptions.InvalidOperationException`
"Saving is not allowed in the current application mode", before the event is raised, so the guard records nothing
there. For code under test that is not a command, install one yourself and dispose it when the test ends:

```csharp
using var guard = RevitSaveGuard.Install(uiapp);
exporter.Run(doc);
Assert.That(guard.RefusedSaves, Is.Empty, "the exporter should not save the model");
```

To test a command that saves, set `AllowSaves = true` on the run, open a copy of the model, and run on a licensed
Revit (2027, or the setting below): Viewer mode still refuses the save on 2025 and 2026.


| Knob | Where | Effect |
|------|-------|--------|
| `RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer` | SDK.Testing's `build/RadKit.InRevit.runsettings` (`<EnvironmentVariables>`), auto-applied via `<RunSettingsFilePath>` when the `.csproj` sets `RadKitInRevitTests=true` | Sets the variable on the **test-host process**; the ricaun console (its child) appends `/viewer` to Revit's launch command line → Revit starts in **Viewer mode**. A shell `$env:` export does **not** reliably reach the console grandchild, so this lives in run settings, not the script. |
| `NUnit.Open = true` | `AssemblyMetadata`: SDK.Testing's default under `RadKitInRevitTests=true` | **Always start a fresh, dedicated Revit** for the run instead of attaching to an already-running (possibly licensed) instance. This is what makes the `/viewer` switch reliable. |
| `NUnit.Close = true` | `AssemblyMetadata`: SDK.Testing's default under `RadKitInRevitTests=true` | Close that Revit after the run — no orphaned instances. |
| `NUnit.Language = ENG` | `AssemblyMetadata` in the `.csproj` | Adapter launches Revit with `/language ENG`. |

Net effect: each `dotnet test` ≈ launching `Revit.exe /viewer /language ENG`, running the tests
inside it, then closing it.

Viewer mode permits in-memory model edits and only blocks **save / sync** (on 2025 and 2026). On 2027 only the save
guard blocks them, and only inside `RevitCommandRunner.Run` or a `RevitSaveGuard` you installed (above): a test's own
save outside one writes the model. So integration tests must stay **read-only**: assert on the model, never write a
transaction or save a document. The smoke test
(`RevitSmokeTests`) is the reference example.

> To run against a full **licensed** Revit instead (e.g. to test a save path), set `RunSettingsFilePath`
> in the project to a settings file without the variable, or pass a different `--settings` file.

## Known limitation — unsigned add-in prompt on launch

Default dev builds ship **unsigned**, so Revit 2025+ shows a modal *"the publisher of this add-in
could not be verified"* dialog at startup. In an unattended run nothing dismisses it, so **click
"Load Once"** when Revit appears ("Always Load" is a lasting trust change and gains nothing here),
or run the clicker in the `revit-manual-test-checklist` skill beside the runner. Revit's per-add-in trust does **not** reliably
persist across the `NUnit.Close` hard-kill or a Core rebuild (which changes the DLL), so the prompt
can recur each run — writing the trust into the registry (`…\CodeSigning\<id>`) was tried and does
**not** suppress it.

**The fix is Authenticode signing, and it works** (TASK-046): build with
`/p:RadKitSigningThumbprint=<cert-store thumbprint>` (or `/p:RadKitSigningCertPath=<pfx>` with the
password in the `RADKIT_SIGN_PFX_PASSWORD` env var) and the deployed `RadKit.Revit.Core.dll` is
signed before the `DeployAddin` copy — see `tools/sign-radkit.ps1`. On a machine where that
certificate chains to a trusted root, Revit shows no prompt and the integration suite runs
unattended — **verified 2026-07-04**: with a locally-trusted self-signed dev certificate, the full
suite ran 11/11 with zero clicks.

The dev machine is set up this way: a self-signed code-signing cert (locally trusted in
CurrentUser Root + TrustedPublisher), configured through the git-ignored
**`radkit.signing.local.props`** at the repo root (imported by `Directory.Build.props`), which
sets `RadKitSigningThumbprint` and `RadKitTimestampUrl=none` (skip per-build network
timestamping). A props file — not environment variables — because it works identically in every
shell and IDE with no restart/propagation caveats. This is **dev-machine trust only** — public
releases still need a real certificate (TASK-114; options in backlog doc-005); on any other
machine, unsigned builds still show one click per run.

## Loader integration tests + fixtures (TASK-026)

`LoaderIntegrationTests` drives the **real** `ModuleLoader` (real shadow-copy, real collectible ALC,
real hot-reload / disable-enable) — the complement to the headless unit tests, which fake the ALC.
Each test news up its own loader against a fresh temp modules directory and asserts on
`SnapshotModules()`, cleaning up the shared `CommandRegistry` and unloading ALCs in `finally`.

The **fixtures** are real compiled modules under `Fixtures/` (`HappyFixtureModule`,
`ThrowingFixtureModule`), each a tiny project producing `module.huml` + a DLL with a deliberately
unique GUID. They are referenced `ReferenceOutputAssembly="false"` (build-only — never loaded into the
test ALC) and the `StageFixtureModules` MSBuild target copies each into `$(OutDir)Fixtures\<name>\`; at
runtime a helper assembles them into a temp modules dir for the loader to load. To add a fixture:
create the project under `Fixtures/`, give it a unique GUID, and add it to the `FixtureModule` item
group + the `ProjectReference` list in the test `.csproj`.

## Ribbon, dispatch & availability tests (TASK-027)

`RibbonIntegrationTests` covers the `RevitAPIUI`-bound ribbon + command-dispatch path that can only be
exercised in a live Revit. Reuses the loader fixtures' staging via a shared `IntegrationTestSupport`
helper and a new `RibbonFixtureModule` (a ribbon manifest + a `PingCommand`). Hard-won points:

- **Ribbon build targets the existing "RAD·kit" tab.** The test uses `RibbonBuilder.BuildModuleRibbon`
  (the post-startup `UIApplication` path). It can create a missing tab too (TASK-210,
  `Ribbon_ATabThatDoesNotExistYet_…`), but the fixture declares its panel under the production Core
  add-in's "RAD·kit" tab, so the tab's presence doubles as proof that Core started. Assert the panel via
  `UIApplication.GetRibbonPanels(tab)` and the button via `RibbonPanel.GetItems()` (matched by the
  proxy slot's `FullName`). Each fixture identity (GUID and panel) is built **once** per session.
  Revit's button-name registry is append-only, so a second build of the same identity fails on every button.
  It is only logged, so the test still passes, on the first build's buttons (TASK-219). Tests that build
  therefore use `RetargetedRibbonFixture` for an identity of their own.
- **Proxy dispatch is tested through a seam, not the real proxy.** `RadKitCommandProxy.Execute` can't be
  called — it dereferences the unconstructable `ExternalCommandData`. The test registers a proxy entry,
  then calls the extracted `RadKitCommandProxy.ResolveAndInitialize(entry, moduleInfo, app, …)` (the
  real cross-ALC resolution) and invokes the resolved command with `null` command-data (the fixture
  `PingCommand` ignores it and returns a sentinel `Result`).
- **Availability proxies are directly callable.** `CommandAvailabilityProxy.IsCommandAvailable(uiApp, …)`
  is invoked directly after registering a preset on a pre-compiled `RadKitAvail_*` slot. Doc-free
  presets (`Always`/`NoDocument`/`DocumentOpen`/`Selection`) are asserted with no document open.
- **Document-dependent presets need an opened model.** `NewProjectDocument` creates only a *background*
  document (never the `ActiveUIDocument`), and viewer mode blocks saving, so the test **opens the shared
  sample model** (`SampleModels.Basic`, committed under `src/RadKit.Revit.SDK.Testing/build/samples/` and shipped to
  module repositories in SDK.Testing: `sample.rvt` in the oldest supported year's format, and `sample-{year}.rvt`
  saves for the years that have one, which the build picks for its year). On open, a `DialogBoxShowing` handler
  auto-dismisses the *unresolved external references* prompt (`OverrideResult(CommandLink1)`); a
  link-free model avoids it entirely and opens much faster.
- **The activated document cannot be closed.** The test opens the model with `OpenAndActivateDocument`,
  and closing it throws *"the active document may not be closed from the API"*. The test therefore asserts
  no-document presets **first**, then opens the model and leaves it open for the rest of the session
  (harmless — no later test needs a doc-less state). This applies only to a document Revit made active: one
  opened with `Application.OpenDocumentFile` closes normally, so close it in `finally`, as the other tests do.

## Writing a test

```csharp
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using NUnit.Framework;

public class MyRevitTests
{
    private UIApplication _uiapp = null!;

    // The adapter injects the live UIApplication here — NOT into [Test] methods.
    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void RunsInTheRevitItWasBuiltFor()
    {
        // RevitAPI's assembly major is the two-digit year (26 → 2026), so this holds for every year's build.
        var builtFor = 2000 + typeof(Document).Assembly.GetName().Version!.Major;
        Assert.That(_uiapp.Application.VersionNumber, Is.EqualTo(builtFor.ToString()));
    }
}
```

Key rules:

- **NUnit, not xUnit** — the adapter is NUnit-based. The headless tier stays xUnit.
- The live `UIApplication` is injected into `[OneTimeSetUp]` / `[SetUp]`; `[Test]` methods are
  parameterless and read it from a field.
- Keep tests **read-only** (Viewer-mode constraint, above).
- The Revit version is selected from the `RevitAPI` reference — since TASK-080 that is the
  `Nice3point.Revit.Api.RevitAPI` package (same assembly identity/version as the real RevitAPI, so
  detection is unchanged); do not add an `AssemblyMetadata("NUnit.Version", …)` override unless you
  intend to target a different Revit.

## In-Revit tests in a module repository (TASK-184)

A module repository runs its commands inside Revit with **no reference to RAD·kit Core and no
`InternalsVisibleTo`**. It needs only the two SDK packages and the ricaun adapter; `RadKit.Revit.SDK.Testing`
supplies the rest. The evidence is in `docs/decisions/2026-12-09-in-revit-test-harness-spike.md`.

**The test project** (one per Revit year, like the module). Pin exact versions. The SDK packages must be
no newer than the RAD·kit your tests run against (see the binding note below), and NUnit must be exactly
3.13.3, the version ricaun.RevitTest accepts. The versions below are for a Revit 2026 build; a 2025 or 2027 build
uses that year's `Nice3point.Revit.Api.*` and RAD·kit SDK versions:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <IsTestProject>true</IsTestProject>
    <!-- Viewer-mode run settings, NUnit.Open/Close, the sample models, the package checks.
         Set it here or in Directory.Build.props, not Directory.Build.targets (too late for part of it). -->
    <RadKitInRevitTests>true</RadKitInRevitTests>
  </PropertyGroup>
  <ItemGroup>
    <!-- The adapter launches the Revit year this reference names. -->
    <PackageReference Include="Nice3point.Revit.Api.RevitAPI" Version="2026.0.4" ExcludeAssets="runtime" PrivateAssets="all" />
    <PackageReference Include="Nice3point.Revit.Api.RevitAPIUI" Version="2026.0.4" ExcludeAssets="runtime" PrivateAssets="all" />
    <PackageReference Include="RadKit.Revit.SDK" Version="2026.0.9.1" />
    <PackageReference Include="RadKit.Revit.SDK.Testing" Version="2026.0.9.1" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.12.0" />
    <PackageReference Include="NUnit" Version="3.13.3" />   <!-- exactly: RADKIT006 -->
    <PackageReference Include="ricaun.RevitTest.TestAdapter" Version="1.12.1" />   <!-- not 1.12.0: it finds no test under a non-en-US Windows -->
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\MyModule\MyModule.csproj" />
  </ItemGroup>
</Project>
```

Beside it, when the repository root selects Microsoft.Testing.Platform, a `global.json` that selects
VSTest (ricaun is a VSTest adapter): `{ "test": { "runner": "VSTest" } }`, plus the root's `sdk` block.

**A test:**

```csharp
public class CountWallsTests
{
    private UIApplication _uiapp = null!;

    [OneTimeSetUp]
    public void Setup(UIApplication uiapp) => _uiapp = uiapp;

    [Test]
    public void CountsTheWallsOfTheSampleModel()
    {
        // Open a copy, so no other test's use of the shared model gets in the way.
        var copy = Path.Combine(Path.GetTempPath(), $"sample-{Guid.NewGuid():N}.rvt");
        File.Copy(SampleModels.Basic, copy);
        Document? doc = null;
        try
        {
            doc = _uiapp.Application.OpenDocumentFile(copy);
            var run = RevitCommandRunner.Run(new CountWallsCommand(), _uiapp,
                new CommandRunOptions { Document = doc });

            Assert.That(run.Result, Is.EqualTo(Result.Succeeded), run.Message);
            Assert.That(run.Output.Lines, Has.Some.StartsWith("Walls:"));
        }
        finally
        {
            doc?.Close(false);
            File.Delete(copy);
        }
    }
}
```

**What the runner does, and how it differs from RAD·kit's proxy.** `RevitCommandRunner.Run` gives a
`RadKitCommandBase` command its `Output`, `Log`, `Services` and `Context`, as the proxy does, but with fakes
you can assert on, then calls `Execute`. `CommandRunOptions` takes the document, your own
`FakeRadKitServiceProvider` (registered services) and `FakeRevitCommandContext` (a selection). The
differences from a real run:

- An exception the command throws reaches your test; the proxy would catch it and report a failure.
- The command sees a document only when you pass one, even if Revit has one active, and it is active only
  through `Context`: `UIApplication.ActiveUIDocument` is unchanged, and the document has no active view.
- A save the command makes is refused unless `AllowSaves` is set (the save guard, above).
- It gets `null` `ExternalCommandData` unless `WithCommandData` is set; then `Application` is set and
  `View` is `null`.
- `Context.RunTransaction` records the name and returns `Committed` **without running the action** unless
  you ask for more. For a command that changes the model, pass
  `Context = new FakeRevitCommandContext { UseRevitTransactions = true }` with a `Document`. The action then
  runs in a real Revit transaction, as under RAD·kit: it commits and the status is returned, or it rolls back
  and the exception reaches your test. Open a copy of the model and close it without saving (TASK-239):

  ```csharp
  var doc = uiapp.Application.OpenDocumentFile(copyOfSampleModel);
  try
  {
      var run = RevitCommandRunner.Run(new AddLevelCommand(), uiapp, new CommandRunOptions
      {
          Document = doc,
          Context = new FakeRevitCommandContext { UseRevitTransactions = true },
      });
      Assert.That(new FilteredElementCollector(doc).OfClass(typeof(Level)).Any(l => l.Name == "New"), Is.True);
  }
  finally { doc.Close(false); }
  ```

**More to know:**

- `SampleModels.Basic` is a small model: in your Revit year's format where SDK.Testing has a save for it (2026 and
  2027 today), so it opens without an upgrade, otherwise in the oldest supported year's format, which every year
  opens. Close what you open; a model Revit made the active document can't be closed from the API.
- **Restore any session-wide setting a test changes**, in `finally`, and assert that the restore took.
  `Application.SharedParametersFilename`, for one, is written to the user's `Revit.ini` when Revit exits, so a
  missed restore outlives the test run.
- **Test against a RAD·kit at least as new as your SDK package.** With RAD·kit installed, your tests bind
  the *installed* SDK, not the package you compiled against (the spike's binding finding). A member added
  in a later 1.x SDK is missing at run time on an older RAD·kit.
- If the project sets its own `RunSettingsFilePath` (for example in `Directory.Build.props`), the build
  says so, and Revit starts in Viewer mode only if your settings set
  `RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer`.
- RADKIT007 needs the three test packages as direct `PackageReference`s. If they come another way, or
  your runner accepts another NUnit, set `RadKitSkipInRevitPackageCheck=true`.
- RADKIT012 stops a build whose `Nice3point.Revit.Api.RevitAPI` is another Revit year than its
  `RadKit.Revit.SDK.Testing` package: the runner starts the RevitAPI reference's year, so use one year for both.
- With `GenerateAssemblyInfo=false`, the `NUnit.Open` and `NUnit.Close` defaults aren't emitted: add the
  attributes yourself.
- **A module deployed for the year under test** (a plain build deploys it: `RadKitDeployModule`) is loaded by the
  installed RAD·kit at Revit start-up, into a collectible context. Without the template's `DeployedModuleBinding.cs`,
  every test then fails at once with a `FileLoadException`: "A non-collectible assembly may not reference a
  collectible assembly". An `AppDomain.AssemblyResolve` handler hands that copy to your test assembly: on Revit 2025
  and 2026, add-ins that ship with Revit (Macro Manager, P&ID Modeler, Fabrication Part Browser) answer before any
  other handler is asked, and ricaun.NUnit before 1.6.2 did the same (ricaun-io/ricaun.NUnit#40; measured in
  TASK-407). The file loads your test folder's own copy first. Keep it whatever ricaun version you use. A family made
  from an older template needs a copy of the file.
  The deployed copy's start-up code still runs beside your copy, so a test of something it does at start-up can see
  both: pyRevit Tools' Tab Colouring tests fail while its saved setting has colouring on. To test without the
  deployed copy, move `%APPDATA%\RadKit\Revit\{year}\Modules\{module}` aside, and run `dotnet test` with
  `-p:RadKitDeployModule=false`, because a plain build deploys it again.
- Run it with `dotnet test` from the test project's folder. Revit's unsigned-add-in prompt (above) applies
  to your own add-ins too.
