# History: .claude/rules/testing.md

Also covers `.claude/rules/integration-testing.md`, split out of `testing.md` on 2026-11-08 (the
in-Revit NUnit harness rules, scoped to `src/RadKit.Revit.SDK.IntegrationTests/**` and
`tools/run-integration-tests.ps1`). Before the split, the in-Revit sections were titled "Two test tiers
— headless (xUnit) and in-Revit (NUnit)", "Loader integration tests — in-Revit, real ALC", "Ribbon /
dispatch / availability tests — in-Revit", "Unattended runs hit the unsigned-add-in prompt" and "Viewer
mode is two cooperating knobs — neither alone is enough".

## Integration-testing: the in-Revit counters can count copies
- **Date / task:** 2026-12-15 · TASK-354
- **Rule now:** none. The runner enforces it: `tools/run-integration-tests.ps1` runs `tools/ci/Test-InRevitTrx.ps1`
  and exits 1 if the TRX lists a test twice, leaves an expected test out, or holds no result at all.
  RC-02 expects its line first.
- **What happened:** with ricaun.RevitTest 1.11.1 on Revit 2025 (25.5.10.17), 4 of 6 runs on 2026-12-15 reported 65
  results but only 51–52 distinct tests: exact copies (same testId, same duration) in place of 13–14 tests that had no
  result. The TRX counters and the console summary counted the copies, so "65 passed" hid a test that was failing.
  That is how TASK-351 recorded "65/65 on 2025" over TASK-352's failure. It was never seen on 2026 or 2027.
- **Tried:** 1.12.0. Under an en-GB Windows its console died of a stack overflow before discovery (upstream
  ricaun-io/ricaun.RevitTest#90), so the TRX held no result and vstest could still exit 0. The check then called a
  report without results OK when it had no expected list; it now fails it and quotes the TRX's warning.
  1.12.1-alpha.1 (InvariantCulture) passed 6 of 6 runs, including four on 2025, so 1.12.1 fixes both. A prerelease is
  not pinned on master, so TASK-355 waited for the stable 1.12.1 (2026-12-16): 6 of 6 runs reported every test once
  (2026, 2027, then four on 2025 in a row). 1.12.1 also reports a failing placeholder test when its console dies,
  which the check fails as missing expected tests.
- **Rejected:** counting `[Test]` attributes in the source (one sits in a doc comment, giving 66). The expected list is
  read from the built assembly's metadata, without loading it.

## Integration-testing: a typed `Matches<T>` throws instead of failing
- **Date / task:** 2026-12-15 · TASK-352
- **Rule now:** `integration-testing.md` › Harness configuration, "Project a collection to plain values before asserting".
- **What happened:** TASK-192 (2026-12-11) asserted `ModuleRibbonState.TrackedButtons`, a list of
  `(RibbonButton, string, string)`, with `Has.Some.Matches<(PushButton Button, string, string)>`. NUnit 3.13's
  `PredicateConstraint` calls `RequireActual<T>` on each item and throws `ArgumentException: Expected: ValueTuple`3
  But was: ValueTuple`3`. So the test errored on every year from the day it was written, and a second assertion of
  the same shape further down never ran. Two green records missed it: TASK-192's "51/51" and TASK-351's "65/65 on
  2025". Rerun on 2025 and 2026 at TASK-352, both failed with that message.
- **Fix:** project the tracked buttons to names, then `Does.Contain`. A type mismatch can't recur, and a failure
  lists the names.
- **Rejected:** `Matches<(RibbonButton, string, string)>`. It is correct today, but the next change to the tuple
  repeats the trap.

## Integration-testing: uninitialised Revit exceptions hang Revit
- **Date / task:** 2026-12-11 · TASK-216
- **Rule now:** `integration-testing.md` › Harness configuration, "Never throw an uninitialised Revit exception".
- **What happened:** `CorePanelPlacement`'s tests needed Revit's `ArgumentException` and `InvalidOperationException`,
  which have only internal and protected constructors. Tests built them with `RuntimeHelpers.GetUninitializedObject`
  and threw them through the code under test. The first such test passed. Revit then stopped responding: the log
  ends at that test's Warning, the journal goes silent, and every later test timed out after 10 minutes until
  ricaun killed Revit. It looks like the "unsigned add-in prompt" timeout, but the watcher had nothing to click.
- **Fix:** provoke real ones. Creating a tab Core already made gives the genuine "already exists"
  `ArgumentException`. Committing a transaction never started, on a scratch copy of the sample model, gives the
  `InvalidOperationException`. The suite then passed 55/55.
- **Rejected:** invoking the internal constructor by reflection. Its arguments are native handles, so a fake would
  carry the same risk.

## Rules condensation · narrative moved here, in-Revit rules split into integration-testing.md
- **Date / task:** 2026-11-08 · rules-plus-history harness adoption
- **Rule now:** `testing.md` (headless wall, fakes tiers, PrivateAssets, DIM rule, headless command
  recipe) + `integration-testing.md` (NUnit/ricaun harness).
- **Why:** the original 245-line / 18 KB file loaded on every test edit, mostly as narrative.
- **Evidence:** —
- **Rejected:** keeping one file (over budget); dropping the fakes tier table (it is the concrete
  consequence of the wall and an agent would otherwise design a recording fake).
- **Superseded entries:** —

## Two tiers · separate projects, not a filter
- **Date / task:** TASK-025 (AC #4)
- **Rule now:** `testing.md` § Two tiers, two projects.
- **Why:** separate projects, not a test filter, is the AC #4 mechanism that keeps the slow
  Revit-launching suite out of the millisecond TDD loop: `run-tests.ps1` names the unit csproj
  explicitly. `ricaun.RevitTest.TestAdapter` is an NUnit adapter, so xUnit tests in the integration
  project would not be discovered; the headless tier stays xUnit.
- **Evidence:** project layout `src/RadKit.Revit.SDK.Tests` (xUnit + StaFact, `pwsh tools/run-tests.ps1`)
  vs `src/RadKit.Revit.SDK.IntegrationTests` (NUnit + ricaun.RevitTest,
  `pwsh tools/run-integration-tests.ps1`).
- **Rejected:** a single project with a category filter; "unifying" on one framework.
- **Superseded entries:** —

## NUnit pin · exactly 3.13.3
- **Date / task:** TASK-025
- **Rule now:** `integration-testing.md` § Harness configuration.
- **Why:** the in-Revit runner rejects any other version at load time:
  `FileLoadException: 'nunit.framework' version 3.14.0 is not allowed. Use the version 3.13.3`. Tests
  *fail* (not error) when the version drifts, which looks like real failures.
- **Evidence:** pin and comment in `Directory.Packages.props`.
- **Rejected:** —
- **Superseded entries:** —

## Revit version detection · from the RevitAPI reference
- **Date / task:** TASK-025; updated by TASK-080 (MV-01) and TASK-089 (MV-02)
- **Rule now:** `integration-testing.md` § Harness configuration.
- **Why:** the adapter picks Revit from the assembly's `RevitAPI` reference, not from
  `AssemblyMetadata("NUnit.Version", …)`. Since TASK-080 that reference is the
  `Nice3point.Revit.Api.RevitAPI` package — identical assembly identity/version to the real RevitAPI,
  so detection was unchanged. Since TASK-089 the reference follows the configuration's per-year pin,
  so the smoke test derives its expected year as `2000 + RevitAPI assembly major` (25 → 2025,
  26 → 2026, verified for both package lines) instead of a `"2026"` literal.
- **Evidence:** `RevitSmokeTests`.
- **Rejected:** `NUnit.Version` as the source of truth (two sources would drift).
- **Superseded entries:** —

## Injection point · setup methods, not [Test]
- **Date / task:** TASK-025
- **Rule now:** `integration-testing.md` § Harness configuration.
- **Why:** the live `UIApplication` arrives as a `[OneTimeSetUp]`/`[SetUp]` parameter stored in a
  field. This differs from older ricaun samples that inject straight into `[Test]`.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Viewer mode · two cooperating knobs
- **Date / task:** TASK-025
- **Rule now:** `integration-testing.md` § Viewer mode needs BOTH knobs.
- **Why:** ricaun.RevitTest has no `/viewer` option and no Revit-argument passthrough in its CLI
  (verified in source: `Options.cs`, and the Console's `RevitTestUtils.CreateRevitServer`).
  1. `RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer` is the only hook for extra Revit launch
     args: the Console reads it (`EnvironmentVariable.ProcessArguments`) and appends it to the Revit
     start command. The console is a grandchild (`dotnet test` → test host → console); a
     shell-exported var did not reliably propagate through VSTest's test-host isolation —
     empirically it was dropped and Revit launched in standard mode. VSTest applies
     `<EnvironmentVariables>` from `.runsettings` to the test host directly, and the console inherits
     it. `<RunSettingsFilePath>` in the csproj makes CLI, runner script and IDE all pick it up.
  2. `NUnit.Open=true` forces a fresh Revit process. Without it the Console attaches to an
     already-running Revit (`revitInstallation.TryGetProcess(...)`) and `/viewer` is ignored, so on a
     dev box with licensed Revit open the suite silently ran licensed. `NUnit.Close=true` kills the
     spawned Revit.
  `NUnit.Language=ENG` is a separate switch: the adapter always adds `/language <x>` (default ENU),
  so it must not go in the env var too. Knobs are `<AssemblyMetadata Include="NUnit.X" .../>` MSBuild
  items emitting `[assembly: AssemblyMetadata]`, read by `TestExecutor` via `AdapterSettings`.
  Viewer mode (free, no licence checkout) allows in-memory edits but blocks save/sync, hence
  read-only tests.
- **Evidence:** manual runs during TASK-025.
- **Rejected:** shell `$env:` export; relying on `/viewer` alone.
- **Superseded entries:** —

## Unattended runs · unsigned-add-in prompt
- **Date / task:** TASK-026, TASK-046; verified 2026-07-04; doc-005 / TASK-114 (public cert)
- **Rule now:** `integration-testing.md` § Unattended runs; signing mechanics in `build.md`
  § Authenticode signing.
- **Why:** unsigned builds make Revit 2025+ block startup on a modal *"publisher could not be
  verified"* dialog; an unattended run hangs to the 10-minute ricaun timeout with **all** tests
  reporting "Timeout" — the tell-tale of a session-wide block rather than an assertion failure.
- **Evidence:** writing per-add-in trust to `HKCU\…\Autodesk Revit 2026\CodeSigning\<ClientId>=1` did
  not suppress it (tried and removed). Signing plumbing since TASK-046 (`SignRadKitAssembly`,
  `tools/sign-radkit.ps1`). Verified 2026-07-04: the dev machine has a self-signed code-signing cert
  trusted in CurrentUser Root + TrustedPublisher and the suite ran 11/11 with zero clicks. Local
  trust only — public releases still need a real cert (doc-005/TASK-114).
- **Rejected:** registry trust; user-level environment variables as the signing config carrier (see
  `build.md` history, "Signing config carrier").
- **Update 2026-12-08 (TASK-109):** the prompt is drivable. Its window title is "Security - Unsigned
  Add-In" on 2025.5, 2026.5 and 2027.3. A user32 poll loop (`EnumWindows` by title and PID, then
  `EnumChildWindows` for "Load Once", then `BM_CLICK`) let every spike launch and a 13/13 in-Revit run
  on 2027 go unattended. So the smoke skill no longer hands the prompt to the user. *Load Once* is
  chosen over *Always Load* so that no lasting trust change is made.
- **Superseded entries:** —

## Loader integration tests · real ALC in-Revit
- **Date / task:** TASK-026 (AC #3)
- **Rule now:** `integration-testing.md` § Loader tests.
- **Why / evidence:**
  - Two `Core.dll` copies resolve to one: the integration project `ProjectReference`s Core (DLL in
    test bin) and the production add-in has already loaded Core in the test Revit. Same identity ⇒
    the runtime binds to the already-loaded add-in Core; the feared type-identity / cross-talk problem
    does not occur. `CommandRegistry` is AppDomain-backed and shared, hence unique GUIDs + `finally`.
  - ALC collection: a strong local in the test frame pins the old ALC through the loader's own
    `WaitForUnload` GC pass, hence the WeakReference + NoInlining helper. The loader's bounded
    10-iteration pass may not finish collection, so the test drives its own GC loop — safe on the
    Revit UI thread because the loader itself calls it from `WaitForUnload` during the same reload.
    `record.State == Active` is not proof: `LoadModule` overwrites the `Error` that `UnloadModule`
    would have set.
  - Fixture projects live under the test project directory; without `<Compile Remove="Fixtures\**" />`
    the parent swept their sources / generated `obj` attributes → CS0579.
  - `DisabledModulesStore` was real `%APPDATA%` global state with "no seam until TASK-043". As of
    2026-11-08 Core has `IDisabledModulesStore`/`FileDisabledModulesStore` (year-scoped since
    TASK-081), but `LoaderIntegrationTests.ScrubDisabledStore` still edits the real store via
    `DisabledModulesStore.DefaultPathFor(null)`.
- **Rejected:** —
- **Superseded entries:** —

## Ribbon / dispatch / availability tests · in-Revit
- **Date / task:** TASK-027
- **Rule now:** `integration-testing.md` § Ribbon / dispatch / availability tests.
- **Why / evidence:** `RibbonIntegrationTests` reuses `IntegrationTestSupport` (staging/cleanup
  extracted from `LoaderIntegrationTests`) and a `RibbonFixtureModule` (ribbon manifest +
  `PingCommand`).
  - `BuildAll` needs the startup-only `UIControlledApplication`; `BuildModuleRibbon` adds panels only to
    an existing tab (the production add-in's "RAD·kit" tab). Revit's button-name registry is
    append-only, so AC #1 (build) and AC #4 (proxy-slot stability across reload) are one test.
  - `RadKitCommandProxy.Execute` dereferences the unconstructable `ExternalCommandData`; the
    resolve→load-type→instantiate→initialize block was extracted (pure refactor) to
    `internal RadKitCommandProxy.ResolveAndInitialize(entry, moduleInfo, UIApplication, out …)`. The
    fixture command ignores its null command data and returns a sentinel `Result`.
  - `NewProjectDocument` yields only a background doc and Viewer mode blocks saving, so a committed
    `Fixtures/sample.rvt` is opened read-only; Ignored when absent. Without a `DialogBoxShowing`
    handler the unresolved-references prompt hangs the run to the 10-min timeout. A link-free model
    opens far faster and raises no prompt. Closing fails with *"active document may not be closed from
    the API"*.
  - (TASK-089) `sample.rvt` is 2026-format; R25 runs Ignore document-dependent tests.
  - (TASK-110 AC#5, 2026-12-07) Replaced by a 2025-format model the owner built from a blank project:
    1.8 MB, where the old one was 19 MB. The old file appears to derive from Autodesk's basic sample
    project: it carries an Autodesk staff member's Desktop and Temp paths, so it raises a licence
    question for the review before going public. Measured: Revit writes the saving user's `%TEMP%`
    working folder and the save path into the `.rvt`. The first save of the new model carried the
    owner's username twice. Re-saving from a Revit started with `TEMP=C:\temp\revit-tmp`, into `C:\temp`,
    removed both (`integration-testing.md`).
  - (TASK-110 AC#7, 2026-12-07) The first full 2025 run failed `UpdateModule_SwapsInSession_AndCollectsTheOldAlc`:
    "Module requires Revit 2026 or newer". All three fixture modules declared `min-revit-version: 2026`.
    The load tests never noticed, because they build `ModuleLoader` without a year. The update path passes
    the running year to `UpdateStaging`, so it is gated. The fixtures now declare 2025, the oldest year.
- **Rejected:** driving `Execute` directly. Per-year sample models (TASK-110 AC#5 allowed them): one
  file in the oldest year's format opens everywhere.
- **Superseded entries:** the TASK-089 line above.

## The headless load wall · RevitAPI.dll cannot load either
- **Date / task:** TASK-024
- **Rule now:** `testing.md` § The headless process cannot load Revit assemblies.
- **Why:** `RevitAPIUI.dll` failing (Win error 126) was long known (see `loader.md`). Probed under
  TASK-024: with `RevitAPI.dll` `Private=true` in `bin`, `new ElementId(123L)` and even referencing the
  `TransactionStatus` enum threw — a native closure (`MaterialDBAPI.dll`, `TextEngineAPI.dll`, …) won't
  initialise outside Revit. Hence every headless test is Revit-free and command logic is tested via a
  pure functional core rather than faked Revit objects.
- **Evidence:** TASK-024 probes.
- **Rejected:** copying RevitAPI into `bin`; faking Revit objects.
- **Superseded entries:** —

## SDK-vs-library construction asymmetry · fakes tiers
- **Date / task:** TASK-024
- **Rule now:** `testing.md` § A type naming a Revit type in a member can't be constructed headless.
- **Why:** empirically, SDK `NullOutputChannel` constructs headless while a byte-identical channel in
  `RadKit.Revit.SDK.Testing` fails with `FileNotFoundException: RevitAPI`; fakes with no Revit type in
  any signature construct fine. Believed to be an assembly-level RevitAPI-resolution quirk (the SDK
  assembly resolves the `ElementId` metadata token lazily; a separate library assembly forces it at
  type load). The exact loader mechanism was not pinned down, but the behaviour is firm and
  reproducible. `FakeOutputChannel`/`FakeRevitCommandContext` remain useful under a real Revit process
  (M04 ricaun.RevitTest) for capturing output / scripting the context.
- **Evidence:** TASK-024 probes.
- **Rejected:** a recording `IOutputChannel` in any test/library assembly (hits the wall);
  `FakeRadKitServiceProvider` defaulting to `new FakeOutputChannel()`.
- **Superseded entries:** —

## Revit-typed members on whitelisted SDK interfaces · DIM, not abstract
- **Date / task:** TASK-15
- **Rule now:** `testing.md` § Extending a headless-faked SDK interface.
- **Why:** an abstract member forces `FakeRadKitUiService` to declare a Revit-typed signature, moving
  it into the "names a Revit type" category; `new FakeRadKitUiService()` then throws and silently
  breaks the whole xUnit suite. A DIM lives in the SDK assembly (constructable headless). TASK-15's
  `SelectViews`/`SelectSheets`/`SelectLevels`/`SelectViewTemplates` wrappers are shaped this way.
- **Evidence:** headless suite.
- **Rejected:** abstract interface members.
- **Superseded entries:** —

## Non-transitive Revit references · PrivateAssets="all"
- **Date / task:** TASK-080 (MV-01)
- **Rule now:** `testing.md` § Revit API references; also referenced from `build.md`.
- **Why:** since TASK-080 the Revit API comes from `Nice3point.Revit.Api.RevitAPI`/`.RevitAPIUI`/
  `.AdWindows` NuGet reference packages. `ExcludeAssets="runtime"` keeps them out of outputs (the
  headless behaviour was probed with no Revit DLLs in `bin`) and made the Core deploy "never-copy"
  instead of delete-after-copy. `PrivateAssets="all"` deliberately preserves the old raw-`<Reference>`
  behaviour: compile assets do not flow through `ProjectReference`s. `RadKit.Revit.SDK.Testing`
  references the packages directly — the AC #1 "no Revit UI assemblies" wording was impossible given
  the interface signatures; the spirit (no Core, stays headless-loadable) is preserved.
- **Evidence:** —
- **Rejected:** transitive Revit compile surface for convenience.
- **Superseded entries:** —

## Headless-testable command recipe · functional core
- **Date / task:** TASK-024
- **Rule now:** `testing.md` § Writing a headless-testable command; author doc
  `docs/conventions/command-authoring.md`.
- **Why:** `Run(ExternalCommandData)` takes a Revit type, and a `RadKitCommandBase` subclass can't be
  named in a test assembly lacking Revit references (`Result`/`ExternalCommandData`).
- **Evidence:** `src/RadKit.Revit.SDK.Tests/Examples/SampleGreetingLogic.cs`.
- **Rejected:** testing via `Run`.
- **Superseded entries:** —

## Misc · MSB3277 suppression
- **Date / task:** TASK-025
- **Rule now:** `integration-testing.md` § Harness configuration.
- **Why:** same suppression as the SDK csproj — benign Revit transitive assembly-version conflicts.
- **Evidence:** `<MSBuildWarningsAsMessages>MSB3277</MSBuildWarningsAsMessages>` in the integration csproj.
- **Rejected:** —
- **Superseded entries:** —

## Integration · rvt-mcp pins every module, not only those it loaded
- **Date / task:** 2026-12-08, TASK-154 (2027 smoke-window legs)
- **Rule now:** `integration-testing.md` § Loader tests (never measure unload in a session where rvt-mcp
  ran a script); `revit-manual-test-checklist` step 4a (drive commands through UI Automation instead).
- **Why:** on 2027.3, two fixtures loaded at start-up, one read-only rvt-mcp script (ribbon only), then
  `ReloadAll` from a second script: both unloads timed out ("did not unload within timeout"). In a session
  with no rvt-mcp call, a developer-mode reload (DLL rewrite) and two batched reloads were clean, and Update
  Modules clicked on the ribbon through UI Automation ended Updated (1.0.3 → 1.0.6, unloaded in session).
- **Rejected:** "load and reload within one call" (the old rule): the start-up-loaded modules were pinned
  as well; `PostCommand` from a script (TASK-156: it never ran, and it would pin anyway).
- **Superseded entries:** the integration-testing.md line "a module loaded while rvt-mcp compiles a
  `send_code` script stays pinned … Load and reload within one call".

## 2026-12-09: one build per fixture identity, not per fixture (TASK-219)

- The rule said a second build of the same fixture ribbon "throws". It is logged, not thrown: BuildPanel catches
  per button. So Ribbon_BuildsPanelAndButton and Ribbon_CompositeButtons both built RibbonFixtureModule's identity
  in every session, the second build failed on every button ("The name already exists"), and the composite test
  passed on the first test's buttons. Fixed by RetargetedRibbonFixture (its own GUID and panel per building test).

## 2026-12-09: no real process scan in a headless test (TASK-172)

- **What happened:** the Bootstrap defers a staged Core while another process with its executable runs. Ten
  Bootstrap tests called the public `Apply`, which ran the real scan. They passed in the Debug inner loop and
  failed (every apply deferred) under the standard verification's `--hangdump`: Microsoft.Testing.Platform's
  hang-dump extension starts a controller process from the same executable as the test host.
- **Fix:** every test passes its own stand-in (`otherSameYearRevit: NoOtherRevit`); the scan's decision is a
  pure `OtherWithExecutable` over fake candidates, so coverage stayed above the Bootstrap's ratchet floor.
- **Rejected:** excluding the parent process by id (the controller is not guaranteed to be the parent on
  every runner, and it would test a different rule than production runs).

## 2026-12-10: FakeOutputChannel is headless; a Revit-typed default member doesn't count (TASK-186)

- **What changed:** `IOutputChannel.WriteElementLink(long)` became the abstract member; the `ElementId` overload is
  a default member forwarding to it. An implementer outside the SDK no longer names `ElementId`, so
  `FakeOutputChannel` constructs headless, and a functional core may take `IOutputChannel`.
- **Evidence:** `FakeOutputChannelTests` (the fake headless) and
  `ACoreInARevitCompiledAssembly_CallingTheLongOverloadThroughTheInterface_RunsHeadless`: HappyFixtureModule's
  `OutputProbe`, compiled with Revit references, JIT-compiled headless in a collectible ALC that shares the SDK.
- **Superseded entries:** "`FakeOutputChannel` … in-Revit only" (testing.md table and templates.md: "a generated
  functional core never takes `IOutputChannel`"); the load-wall bullet now says an implemented member, not any
  interface member.

## 2026-12-10: a fixture's log arguments pinned its ALC through LogCapture (TASK-086)

- **Symptom:** `UnloadModule_AfterTheModuleSavedAndReadItsSettings_CollectsTheAlc` passed alone and failed in every
  full-suite run, on every year.
- **Cause:** HappyFixtureModule logged `saved.Units` (a `FixtureUnits` enum) as a structured-log argument. Another
  test class installs `LogCapture`, a process-wide Serilog sink that keeps every `LogEvent`; the boxed enum in the
  event's properties held the module's type, so its collectible ALC never collected.
- **Fix:** the fixture logs `saved.Units.ToString()`. Production sinks (Output window, file) render events to text
  at once, so modules need no such rule; only the headless harness retains events.
- **Rejected:** clearing `LogCapture` before the unload tests (order-dependent, and a parallel class can log in
  between); making `LogCapture` render to text (other tests assert on structured properties).

## Shared test state is swept by owning process (TASK-320)

Two CI flakes on the self-hosted runner had one cause. TASK-320: a sibling module in `LoadAll_DisabledGuidOnScan_…`
ended in Error. DRAFT-002: a shadow copy a test kept on purpose was found deleted. `TestShadowCopySweep`, the assembly
fixture that runs when a test process ends, walked every process folder under the shared null-year shadow root and
deleted each test copy created after its own run started, guessing that this run had made it. CI runs its three
year-jobs at once on one machine. So a run that ended swept the fresh copies of a run that started after it, whose
next load from one then failed. The new test, with a live, an ended and the current process's folder, failed on the
old sweep. The sweep now decides by process, as production's `CleanStale` does (TASK-172). Validation: the three
years' suites run at the same time. In the first 10 rounds, one 2027 run lost 115 tests at once; its output was not
captured, and a probe ruled out NTFS creation-time tunnelling on a reused process id. Since a misjudged liveness check
would now cost a live run all its copies, the sweep also requires another process's folder to have had no write for an
hour. Rejected: a creation-time window alone (the old sweep), which is what failed.

## TASK-276 (2026-12-13): the headless suite wrote into the real profile

- **Measured:** both RadKit profile folders were moved aside and the suite (1866 tests) run into empty roots. It created
  26 module data folders under `%APPDATA%\RadKit\Revit\Data` (every loader that runs OnLoad builds a service provider,
  which creates the module's data directory under `RadKitServiceProvider.DefaultDataRoot`), and the real
  `%LOCALAPPDATA%\RadKit\Revit\2026\Loading`, from eight `ModuleLoaderTests` loaders given `runningRevitYear` and no
  markers. Over months the owner's profile had gathered about 60 such folders.
- **Rejected:** setting `ModuleDataRoot` at each of 45 loader constructions in 9 files: a future test would forget it.
  `%APPDATA%` in the environment: `GetFolderPath` ignores it.
- **Chosen:** an internal ambient seam, `RadKitServiceProvider.DataRootOverride`, set by a module initializer to a
  per-process temp folder, deleted by an assembly fixture; `NoModuleLoadMarkers` at the eight year-loaders. The same
  run then created nothing under either root.

## TASK-385, TASK-386 (2026-12-17): two timing flakes on CI's 2025 runner

- **Measured:** `SelectFromListWindowTests.TheFilter_WaitsForTheTypingToPause_ThenApplies` asserted "nothing filtered
  yet" after one dispatcher pump; laying out 2,000 rows in that pump outlasted the 150 ms filter delay (325 rows already
  filtered). `OutputStateDispatchTests.ManyWorkersWritingPastTheCap_OnARealDispatcher_LoseNoCount` gave 20,000 worker
  writes a 2 s budget as its deadlock check and failed at 2.0 s with nothing blocked. Both pass at a desk.
- **Reproduced:** slowing the workers past 2 s failed the old check at 2.07 s.
- **Chosen:** assert the debounce straight after the text is set (TextChanged only starts the timer); fail the worker
  loop when no write lands for 10 s. Each still fails on the real fault: an undebounced filter (2000 expected, 325
  found), a blocking post (stalled at 15000 of 20000).
- **Rejected:** longer budgets. They move the flake rather than remove it, and a debounce test with a long wait passes
  an undebounced filter.

## TASK-388 (2026-12-18): "cannot be closed" applies only to an activated document

- **Correction:** the integration-testing rule said the opened document cannot be closed from the API, so leave it
  open. That was measured on the availability test, which opens its model with `OpenAndActivateDocument`. A document
  opened with `Application.OpenDocumentFile` is never active and closes with `Close(false)`: the pyRevit module's
  Wipe tests (TASK-350.01) open and close one per test on 2025, 2026 and 2027. Read as written, the rule steered
  module authors into leaving modified documents open across tests; it now names the activated case only.
- **Added** to `docs/conventions/integration-testing.md`: restore a session-wide setting a test changes, and assert
  the restore. `Application.SharedParametersFilename` reaches the user's `Revit.ini` on exit (TASK-350.01's
  project-parameter test).
