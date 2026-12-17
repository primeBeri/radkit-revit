---
paths:
  - "**/*Tests/**"
  - "**/*Tests.cs"
  - "**/*Testing/**"
  - "tools/run-*tests.ps1"
---

# Testing rules — RadKit

Runbooks: `docs/conventions/testing.md` (both tiers, tier-decision guide) and
`docs/conventions/integration-testing.md`. In-Revit (NUnit) harness rules:
[`integration-testing.md`](integration-testing.md). Rationale: `.claude/history/rules/testing.md`.

## Two tiers, two projects

- Keep the headless suite (`src/RadKit.Revit.SDK.Tests`, xUnit + StaFact) and the in-Revit suite
  (`src/RadKit.Revit.SDK.IntegrationTests`, NUnit + ricaun.RevitTest) as **separate projects**; never
  merge them or replace the split with a filter — `run-tests.ps1` names the unit csproj so Revit
  startup never enters the fast loop.
- Never "unify" the frameworks: the headless tier stays xUnit, the in-Revit tier stays NUnit (the
  ricaun adapter is NUnit-only, so xUnit tests there are never discovered).
- Never let a headless test run a real process scan: under `--hangdump` the test platform's controller runs
  the test host's executable, so a "same-executable twin" is always there. Inject the scan; test its decision.
- Clean up state shared outside the test process (`%TEMP%`, the un-scoped shadow root) by owning process, never by
  creation time: CI runs three test processes at once on one machine (`TestShadowCopySweep`, TASK-320).
- Never let a headless test write into the real profile: module data goes to the suite's own folder (`ProfileIsolation`),
  and a `ModuleLoader` given a `runningRevitYear` also takes `loadMarkers` (else the year's real markers, TASK-276).
- Never test a property with a total-time budget: CI's hosted runners are several times slower than a desk. Assert a
  debounce before any pump, a deadlock as progress that stalls; a timeout only bounds a hang (TASK-385, TASK-386).

## The headless process cannot load Revit assemblies — at all

- `RevitAPIUI.dll` fails to load headless (native deps, Win error 126).
- `RevitAPI.dll` fails too, **even copied into `bin`**: touching `new ElementId(123L)` or even the
  `TransactionStatus` enum drags a native closure (`MaterialDBAPI.dll`, `TextEngineAPI.dll`, …) that
  won't initialise outside Revit.
- So **no** Revit type (`Document`, `Element`, `ElementId`, `TransactionStatus`, `UIApplication`,
  `Selection`, …) is usable in a headless test. Never fake Revit objects; test logic through a
  Revit-free functional core (below).

## A type naming a Revit type in a member can't be constructed headless

- A type defined **outside the SDK assembly** that implements an interface member naming a Revit type
  (one it must implement, so not a default member) fails to construct headless with
  `FileNotFoundException: RevitAPI` — even if the Revit-typed member is never called.
- Types defined **in the SDK assembly itself** are the exception: an SDK type naming `ElementId` in a
  member constructs headless; a byte-identical copy in `RadKit.Revit.SDK.Testing` does not.
- A Revit-typed **default interface member** doesn't count: only the implementer's own signatures do.
  Since TASK-186, `IOutputChannel`'s implemented member is `WriteElementLink(long)`, so `FakeOutputChannel`
  records output headless.
- Never expect a test/Testing-library type that names a Revit type in any signature to construct in
  the headless runner.

SDK.Testing fakes therefore split into tiers:

| Fake | Tier |
|------|------|
| `FakeRadKitUiService`, `FakeRadKitLogger`, `FakeProgressScope` | Headless — no Revit type in any signature |
| `FakeRadKitServiceProvider`, `FakeOutputChannel` | Headless — no Revit type in any signature they implement (TASK-186) |
| `FakeRevitCommandContext` | In-Revit only — names `Document`/`UIApplication` |
| `RevitCommandRunner`, `CommandRun`, `CommandRunOptions` (TASK-184), `RevitSaveGuard` (TASK-322) | In-Revit only — name `UIApplication`/`Result`/`Document` |
| `SampleModels` | Headless — paths only |

## Extending a headless-faked SDK interface with a Revit-typed member → use a DIM

- When adding a method that names a Revit type (`View`, `ViewSheet`, `Level`, `ElementId`, …) to an
  SDK interface a headless fake implements (e.g. `IRadKitUiService`), make it a **default interface
  method, never an abstract member**: an abstract member forces the fake to declare the Revit-typed
  signature, and `new FakeRadKitUiService()` then throws `FileNotFoundException: RevitAPI`, breaking the
  whole xUnit suite. Core may override the DIM with Revit-aware behaviour.

## A fixture module loaded in a collectible ALC logs only text

Pass a fixture's own values (its enums, classes) to the logger as `.ToString()`: the headless `LogCapture` sink
keeps every event for the run, so a boxed module value pins the ALC and fails the unload tests only in full-suite runs.
An exception the fixture threw pins it the same way, through Core's own log line: never assert such an ALC collected.

## Revit API references: `ExcludeAssets="runtime" PrivateAssets="all"` on every one

- Every `Nice3point.Revit.Api.*` `PackageReference` carries **both** flags. Never drop either.
  - `ExcludeAssets="runtime"` keeps Revit DLLs out of every `bin`/deploy folder (Revit supplies them;
    the headless wall above was probed with none in `bin`).
  - `PrivateAssets="all"` keeps them **non-transitive**: a project naming `UIApplication`/`Document`/
    `ElementId` gets `CS0012` until it declares its **own** Revit package references. Never remove it
    "for convenience" — accidental transitive Revit compile surface in test/module projects is what it
    prevents.
- Any project implementing a Revit-typed interface (`IRevitCommandContext`) or calling
  `IOutputChannel.WriteElementLink(ElementId)` adds its own Revit package references —
  `RadKit.Revit.SDK.Testing` references them directly, never via Core, so it stays headless-loadable.

## Writing a headless-testable command

`RadKitCommandBase.Run(ExternalCommandData)` cannot be called headless, and a `RadKitCommandBase`
subclass cannot even be named in a test assembly without Revit references. The seam is not `Run`:

1. Put decision logic in a **Revit-free static core** taking `IRadKitUiService`, `IRadKitLogger`,
   `IOutputChannel` and **primitives** (`bool hasActiveDocument`, ids as `long`, doubles) — never
   `IRevitCommandContext`, `Document` or `ElementId`. Write links with `WriteElementLink(long)`; the
   core lives in the module assembly, since a test assembly without Revit references can't resolve
   that overload set (CS0012).
2. The `Run` shell (verified in Revit) extracts the primitives from `Context`/`Output`/`Services` and
   maps the core's outcome back to a `Result`.
3. Drive the core in xUnit with `FakeRadKitUiService` (scripted answers), `FakeRadKitLogger` and
   `FakeOutputChannel` (assert on its `Entries`); no
   `StaFact` needed.

Worked example: `src/RadKit.Revit.SDK.Tests/Examples/SampleGreetingLogic.cs` + its tests.
