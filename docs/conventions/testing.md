# Testing — RAD·kit runbook

How to test RAD·kit and the modules built on it. This is the **entry point**; the in-Revit tier has a
deep-dive in [`integration-testing.md`](integration-testing.md), and the *why* behind the platform
limits lives in [`../../.claude/rules/testing.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/testing.md).

## Two tiers

RAD·kit has **two test suites**, kept as separate projects on purpose so the fast loop never pays for
Revit startup:

| Tier | Project | Runner | Speed | Needs Revit running? |
|------|---------|--------|-------|----------------------|
| **Unit (headless)** | `src/RadKit.Revit.SDK.Tests` (xUnit) | `pwsh tools/run-tests.ps1` | milliseconds | No |
| **Integration (in-Revit)** | `src/RadKit.Revit.SDK.IntegrationTests` (NUnit + ricaun.RevitTest) | `pwsh tools/run-integration-tests.ps1` | tens of seconds (Revit launch) | Yes — launches the local Revit of the build's year (2025, 2026 or 2027) |

## Which tier does my test belong in?

**Rule of thumb: if the code under test *names a Revit type* — `Document`, `Element`, `ElementId`,
`UIApplication`, `ExternalCommandData`, `RibbonPanel`, … — it must be an integration test. Otherwise it
is a unit test.** This isn't a style preference: the headless runner physically **cannot load the Revit
assemblies** (`RevitAPI`/`RevitAPIUI` drag a native closure that won't initialise outside a running
Revit), so a unit test that touches a Revit type fails to even load. See
[`../../.claude/rules/testing.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/testing.md).

| | Unit tier (headless, xUnit) | Integration tier (in-Revit, NUnit) |
|---|---|---|
| **Use for** | Revit-free logic | Revit-bound behaviour |
| **Examples** | HUML manifest/config parsing & validation, the ALC whitelist logic, a command's pure decision logic (its *functional core*) | Module load → ALC + shadow copy + hot-reload, ribbon build, cross-ALC command dispatch, availability gating |
| **Cost** | milliseconds | seconds (Revit launch) |

**Make Revit-bound code unit-testable by splitting it.** Put a command's decision logic in a Revit-free
`static` core that takes primitives + the headless-safe SDK abstractions (`IRadKitUiService`,
`IRadKitLogger`) — unit-test that — and keep the thin Revit shell (which touches `Document`/`Output`/the
context) for the integration tier or a manual check. The pattern and the `RadKit.Revit.SDK.Testing`
fakes are documented in [`command-authoring.md`](command-authoring.md) §"Testing with the fakes
library".

## Running the headless unit suite

```pwsh
pwsh tools/run-tests.ps1
# or directly (Microsoft.Testing.Platform syntax, from the repo root):
dotnet test --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj --hangdump --hangdump-timeout 2m
```

- **Runner: xunit.v3 on Microsoft.Testing.Platform (MTP)** since TASK-138. The root `global.json`
  sets `"test": { "runner": "Microsoft.Testing.Platform" }`, so `dotnet test` takes `--project` and
  MTP options directly (no `--`); VSTest's `--logger` is ignored. `--filter` (VSTest filter syntax)
  and xunit's `--filter-class`/`--filter-method` both work. The test project builds as an
  executable. `[StaFact]` comes from Xunit.StaFact 4.x (the xunit.v3 line).
- **`--hangdump --hangdump-timeout 2m`**: a test that wedges (an ALC that never collects, a deadlocked
  STA) writes a `.dmp` under the results directory and the run exits **7** (MTP exit codes: 2 = test
  failures, 7 = session aborted, 8 = zero tests ran). CI uploads `artifacts/TestResults` on failure.

- **Prerequisite: none beyond the .NET SDK pinned in `global.json` (10.0.404).** Since MV-01 (TASK-080) the Revit assemblies are
  NuGet reference packages (`Nice3point.Revit.Api.*`, pinned in `Directory.Packages.props`), so the
  suite compiles and runs on a machine with no Revit installed. A local Revit is only needed for
  the integration tier and the deploy targets.
- Runs in milliseconds. Covers HUML config/manifest parsing, manifest validation, the ALC whitelist,
  shadow copy, the event tracker, the WPF-UI split-scope mechanism, and the command functional-core
  examples.
- A couple of paths can only be verified in a live Revit and are exercised by the integration tier
  instead (loader ALC, ribbon, dispatch, hot-reload).

## Running the integration suite

```pwsh
pwsh tools/run-integration-tests.ps1
# or directly — from INSIDE the project folder (its nested global.json selects VSTest):
Push-Location src/RadKit.Revit.SDK.IntegrationTests; dotnet test RadKit.Revit.SDK.IntegrationTests.csproj; Pop-Location
```

- **Runner: VSTest**, unlike the headless suite: ricaun.RevitTest is a VSTest adapter and `/viewer`
  comes from run settings (`RadKit.InRevit.runsettings`), which MTP does not read. From the repo root `dotnet test`
  refuses the project, and `dotnet test RadKit.Revit.sln` too ("All projects must use that test
  runner"): always name the headless csproj with `--project`, or use the scripts.
- **Prerequisite:** a local install of the Revit year you build for (`-c "Debug R25"`, `"Debug R26"` or
  `"Debug R27"`; plain `Debug` is the dev default, 2026). `dotnet test` launches that Revit, runs the `[Test]`s
  **inside** it, and returns the results.
- RAD·kit ships **unsigned**, so on launch Revit shows a *"the publisher of this add-in could not be
  verified"* prompt — click **Load Once** on each run.
- First run is slow (Revit cold start). Full details — viewer-mode enforcement, fixtures, and how to
  write an in-Revit test — are in [`integration-testing.md`](integration-testing.md).

## Revit Viewer 2026 boundary

The integration suite runs against **Revit in Viewer mode** — the **free** download, no commercial
licence checkout — on 2025 and 2026. **Revit 2027 has no Viewer mode** (Autodesk removed it): there the run
takes a licence (TASK-258). There SDK.Testing's save guard refuses a save made inside `RevitCommandRunner.Run` or
a `RevitSaveGuard` (TASK-322), but a test's own save outside one writes the model, so tests stay read-only. Viewer
mode:

- **allows** in-memory model edits (opening a model, reading/inspecting it, changing it in memory,
  selecting elements), but
- **blocks save / sync** to disk or a central model.

So integration tests must stay **read-only**: assert on the model, never open a transaction that you
intend to persist, and never save or synchronise. **A full Revit licence is needed only to test a
save/sync path** — and those tests are the exception, not the rule. The mechanism that pins the harness
to Viewer mode is in [`integration-testing.md`](integration-testing.md) §"Viewer mode — how it is
enforced".

## Testing your own module

- **Your command's logic →** unit tier. Extract the decision logic into a Revit-free functional core and
  drive it in xUnit with the `RadKit.Revit.SDK.Testing` fakes (`FakeRadKitUiService`,
  `FakeRadKitLogger`, …). See [`command-authoring.md`](command-authoring.md).
- **Revit-bound behaviour →** integration tier. The framework's in-Revit suite already covers the
  loader, ribbon and dispatch paths your module relies on. For in-Revit tests of your own commands, set
  `RadKitInRevitTests=true` in a test project and run them with SDK.Testing's `RevitCommandRunner`
  against `SampleModels.Basic`: [`integration-testing.md`](integration-testing.md) › *In-Revit tests
  in a module repository*.

## See also

- [`integration-testing.md`](integration-testing.md) — the in-Revit tier in depth (viewer enforcement,
  fixtures, writing `[Test]`s).
- [`command-authoring.md`](command-authoring.md) — the functional-core/imperative-shell pattern and the
  fakes library.
- [`../../.claude/rules/testing.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/testing.md) — the hard platform limits behind
  all of the above (why the headless runner can't load Revit, the two-tier split, the gotchas).
