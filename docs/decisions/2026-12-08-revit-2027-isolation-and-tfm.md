# Decision record — Revit 2027: native add-in isolation, the .NET 10 runtime and the target framework

**Date:** 2026-12-08 · **Status:** Decided. The freeze gate confirms the target framework (decision-010)
**Spike:** TASK-109 (V1-42) · **Backlog decisions:** decision-022 (isolation), decision-023 (target framework)
**Follows:** [2026-07-04 Core dependency isolation](2026-07-04-core-dependency-isolation.md), which deferred
to this point

## Verdict

**Best case. decision-019's tripwire is not triggered.** Revit 2027 runs RAD·kit in its default mode
with no change to Core, the loader or the Bootstrap. 2027's native isolation is opt-in, and adopting
it later (TASK-218) needs only changes that a Core self-update can ship:

- module identity and every Wpf.Ui path were measured working while isolated (variant D below);
- the author-facing window pattern needed no change;
- the one piece 1.x can't update, the Bootstrap, becomes isolation-ready in 1.0 (TASK-165).

## What was measured

Measured on 2026-12-08 unless a line says *inferred*. The hosts were:

- Revit 2027.3 (27.3.0.28);
- Revit 2026.5 (26.5.0.55);
- Revit 2025.5 (25.5.10.17).

All three run add-ins on **.NET 10.0.15**. The probe was a throwaway `net10.0-windows` build against
Nice3point 2027.4.0 (Toolkit 2027.0.5, Extensions 2027.0.6). It compiled with no source changes. It
was deployed to `Addins\2027`, probed in-process through rvt-mcp, and the in-Revit NUnit suite ran on
2027. The ApplicationPlugins bundle install was **not** exercised on 2027.

### Default mode (the manifest has no `ManifestSettings`, so `UseRevitContext` defaults to true)

| Check on 2027 | Result |
|---|---|
| Start-up | `Core startup complete: 19 steps succeeded`; ribbon built; no `AdWindowsBridge` warnings in start-up or in-session reloads |
| Placement | Bootstrap, Core, SDK, Wpf.Ui, Huml.Net, Toolkit and Serilog are in the Default ALC, the same as 2025 and 2026 |
| SDK identity | Every module sits in its own collectible `ModuleLoadContext`, and its `IRadKitModule` is the same `System.Type` as Core's |
| Theming | `Application.Current` exists, and RAD·kit's dictionaries merge at app scope |
| Dispatch | `PostCommand` on a proxy slot ran the module's command (`PingCommand.Ran`) |
| In-Revit suite | **13/13 passed**, including `Reload_HappyModule_ReactivatesAndCollectsOldAlc`, `UpdateModule_SwapsInSession_AndCollectsTheOldAlc`, the start-up rollback, ribbon, dispatch and availability tests, and `sample.rvt` opening in 2027. ricaun launched 2027 from the RevitAPI reference alone |

Unload measured through rvt-mcp "timed out" on 2026 and 2027 alike. That is the pin recorded in
`.claude/rules/integration-testing.md`: rvt-mcp's script compiler holds every collectible context.
The NUnit tier above is the valid measure.

2027 holds 71 load contexts against 43 on 2026 and 10 on 2025: **Autodesk now isolates its own
add-ins**. For example, Issues Management carries its own Serilog 4.2 beside RAD·kit's 4.4. That
shrinks collision exposure with Autodesk's add-ins only. Third-party add-ins still share Default with
RAD·kit.

### Isolated mode (`<ManifestSettings><UseRevitContext>False</UseRevitContext><ContextName>RadKit</ContextName>`)

| Variant | Result |
|---|---|
| A. Today's Bootstrap | Revit loads **only the Bootstrap** into a non-collectible `AddInLoadContext` named `RADKIT`. `Assembly.LoadFrom` then puts Core and all its dependencies back in Default. Everything works, but nothing is isolated |
| B. The Bootstrap loads Core into its own context (`AssemblyLoadContext.GetLoadContext(typeof(Bootstrap).Assembly).LoadFromAssemblyPath`) | Core, the SDK, Huml.Net, the Toolkit and Serilog are in `RADKIT`. **Every module fails** (`Entry type … not found`): `ModuleLoadContext.Load` returning null means *Default*, where no SDK is loaded. **The WPF-UI theme merge fails** (`FileNotFoundException: Wpf.Ui` from `BaseUriHelper.GetLoadedAssembly`), because WPF loads pack-URI assemblies by name in Default |
| C. B, plus `ModuleLoadContext` sending the contract names (SDK, `Nice3point.Revit`, Wpf.Ui) to its host context when that context isn't Default, plus `ThemeManager` merging inside `EnterContextualReflection(Core)` | All modules are Active with one `IRadKitModule`, Wpf.Ui loads in `RADKIT`, the dictionaries merge, and dispatch works. But each WPF call site would need its own scope |
| **D.** B, plus C's module delegation, plus one `AssemblyLoadContext.Default.Resolving` handler in Core that serves **only** the contract names from the host context (no per-call scope) | Clean start-up (19 steps, no warnings); modules Active; dispatch works. **Every Wpf.Ui pack-URI path works unchanged:** the `wpf.md` author pattern (a code-only window merging `pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml`, called from outside RAD·kit's context, as module code is), `ThemeManager.ApplyWpfUiControls` (used by `ModuleManagementDialog`), `SwapWpfUiThemeDict` both ways, and a `Wpf.Ui.Controls.Button` created through a module's context. Material.Icons(.WPF), Serilog's sinks and Huml.Net resolve into `RADKIT` through Revit's own context |
| B in default mode | Ran on 2027: start-up in 19 steps, every module Active, one `IRadKitModule`, everything in Default. Dispatch wasn't exercised in this run. Not run on 2025 or 2026 |

**Not measured while isolated (TASK-218):**

- module unload;
- the in-Revit tier: its copy of Core binds by name to the production Core, so while isolated it
  would bind to an inert second copy, and that is a harness question before a product one;
- other add-ins or tools that bind to RAD·kit's types (rvt-mcp probing), which may need
  `PublicAssemblies`;
- whether the `Default.Resolving` handler serving Wpf.Ui affects another add-in that asks Default
  for Wpf.Ui and has no copy of its own.

### The .NET 10 target framework on 2025 and 2026

A `net10.0-windows` build against the 2025 and 2026 Nice3point packages (which are `net8.0`) built
with 0 warnings. It ran on 2025.5 and 2026.5 with these results:

- start-up succeeded in 19 steps;
- every module was Active;
- dispatch worked.

The in-Revit suite was not run on net10 for 2025 or 2026. The modules in those runs were
**`net8.0`-built**, and each loaded beside the `net10` Core with the same `IRadKitModule`. That works
because the target framework is not part of assembly identity: the runtime was .NET 10 either way, and
the SDK's AssemblyVersion is the same. That is a statement about built binaries: a `net8.0-windows`
module **project** cannot restore a `net10` SDK package (NU1202).

Nice3point's 2027 packages ship **only** `net10.0-windows` (`ref/net10.0-windows7.0`), so a `net8`
project referencing them fails restore with NU1202. The 2027.4.0 API packages reference RevitAPI
27.4.0.0, as does Toolkit 2027.0.5; Extensions 2027.0.6 references 27.3.0.0. Those 27.4 references
bound on the 27.3 host, but no recorded mechanism explains why. The SDK's own pin rationale says
Default refuses a higher reference, so it was *probably* Revit's resolver.

### The Default ALC's framework assemblies (for decision-014 and TASK-181)

| | 2025.5 | 2026.5 | 2027.3 |
|---|---|---|---|
| TPA entries (System.*/Microsoft.* from the runtime; from Revit's folder) | 366 (339; 0) | 366 (339; 0) | 366 (339; 0) |
| System.*/Microsoft.* loaded in Default at the start page | 120 | 116 | 124 |
| Loaded in Default but not on the TPA list | Data.Sqlite 8.0, Xaml.Behaviors, Runtime.Caching 4.0, ServiceModel.* 6.0 | Data.Sqlite 8.0, WebView2 ×2, Xaml.Behaviors, ServiceModel.* 8.0 | Data.Sqlite 8.0, Extensions.Http.Polly 8.0, WebView2 ×2, Xaml.Behaviors |
| Loaded **only inside Autodesk add-in contexts** | — | — | ServiceModel.* 8.0, Runtime.Caching 8.0, CodeAnalysis 4.13, Extensions.AI.Abstractions 10.8 |

## Decisions

### decision-022: 1.0 runs in Revit's default mode on every year; native isolation is post-1.0

- 1.0's generated `.addin` carries no `ManifestSettings` on any year. Core, the SDK and Wpf.Ui stay in
  Default, so the 2026-07-04 constraint holds unchanged on 2027.
- Core isolation through 2027's native model is **TASK-218**, after 1.0. Its shape is variant D. It
  applies to 2027 only, because 2025 and 2026 have no native model, so it adds a code path that only
  one year can test. It can ship through a Core self-update: the staged payload is the whole
  `Contents/{year}/` folder, `RadKit.addin` included (`CoreUpdateStager`), and the apply overwrites
  every file except the Bootstrap.
- **The Bootstrap becomes isolation-ready in 1.0 (TASK-165).** It loads Core into its own load
  context (variant B's line) instead of using `Assembly.LoadFrom`. Self-update never replaces the
  Bootstrap, so this is the one piece of variant D that 1.x couldn't add later.
  - **What the change gives up:** `LoadFrom`'s directory-probing resolver. So the hand-off resolves
    Core's sibling dependencies itself, scoped so that it never serves RAD·kit's copies to other
    add-ins.
  - **Why the resolver is needed:** without it, resolution would depend on Revit's undocumented
    probing. That probing was seen working on 2027 in both modes, and was not tested on 2025 or 2026.
- **TASK-181's rule (decision-014) holds on 2027, with two precisions:** (Update 2026-12-08: decision-024
  supersedes decision-014. The loader now delegates the contract, Revit's .NET platform (when the runtime's
  copy is at least as new as the module's) and names a module does not ship, and never reads what Default has loaded,
  so the precisions below are history.)
  - "Already loaded" means present in `AssemblyLoadContext.Default.Assemblies`, never in
    `AppDomain.CurrentDomain.GetAssemblies()`. On 2027 the latter also lists copies held only in
    Autodesk's add-in contexts, which Default cannot serve. *Inferred:* delegating one fails with
    `FileNotFoundException`, unless some other add-in's `Resolving` handler happens to serve it.
  - A Default copy is served only when its version is at least the module's reference, on the TPA
    list and in `Default.Assemblies` alike; otherwise the module's private copy is used. That makes
    the outcome safe, not deterministic: for a name off the TPA list, which copy a module gets still
    depends on what Revit loaded first (ServiceModel.* is in Default on 2025 and 2026, not on 2027).

### decision-023: `net10.0-windows` for every year, except the Bootstrap on 2025 and 2026

- These target `net10.0-windows` on 2025, 2026 and 2027:
  - the SDK, SDK.Testing and Core;
  - the headless and in-Revit test projects;
  - the fixtures and the sample modules;
  - the template (`RadKit.Revit.Templates`, decision-013) and every module project, including the
    pyrevit-tools family (TASK-129);
  - the Icon Helper (`net10.0`, build-time only).

  2027 forces it (the packages are net10-only). decision-010's floor (the .NET 10 runtime: 2025.5+,
  2026.5+, 2027) makes it safe on the other two. One target framework gives module authors one answer,
  one template and no `#if` around BCL APIs, and it moves off .NET 8, whose support has ended.
- **The Bootstrap stays `net8.0-windows` on 2025 and 2026** (2027's API package forces `net10` there).
  It references only the Revit API, and it is the one assembly 1.x can never replace.
  - On a build below the floor, a net8 Bootstrap still loads, and it can say so itself.
    TASK-165 adds the check: when `Environment.Version.Major < 10`, show "RAD·kit needs Revit 2025.5 /
    2026.5 or later" and return.
  - Without that check, Revit's own error for an unloadable add-in is all the user would get.
    *Inferred:* no host below .5 was available to see it.
- **Module authors:** a `net8.0-windows` module project, or its test project, must retarget to
  `net10.0-windows` to take a 1.0 SDK or SDK.Testing package (NU1202 otherwise). Modules already built
  for net8 still load (measured).
- **API pins follow `Directory.Packages.props`' policy** (each year's lowest stable line, never above
  the floor). For 2027:
  - RevitAPI, RevitAPIUI and AdWindows at **2027.0.x**, not the spike's 2027.4.0;
  - TASK-155 picks a Toolkit and Extensions whose RevitAPI reference is ≤ 27.0.0.0, **or** records
    why a higher reference is acceptable on 2027.0 to 2027.3, and records the real floor in the props
    comment.

  (Update 2026-12-08, TASK-155: no Toolkit or Extensions release references RevitAPI ≤ 27.0.0.0. The
  lowest, 2027.0.0 of each, references 27.0.10.0 and is pinned, with the API packages at 2027.0.0. The
  reason and the floor are in `Directory.Packages.props`.)

  decision-020's floor leg for 2027 is 2027.0.
- **The 2027 build matrix (TASK-155):**
  - `Debug R27` and `Release R27`, `RevitYear=2027`, `REVIT2027`, `packages.2027.lock.json`,
    `obj\2027`, and the `Addins\2027` deploy;
  - a `Directory.Packages.props` group for 2027, with today's `'$(RevitYear)'!='2025'` group narrowed
    to `=='2026'`;
  - a 2027 CI leg, the bundle's `R2027` component (`pack-bundle.ps1`'s `$RevitYears` and its
    hard-coded `net8.0-windows` output path), and the runner's `-Configuration "Debug R27"`.

## Frozen 1.x surfaces that 2027 touches (TASK-109 AC#4)

| Surface | What changes before 1.0.0 | By | Freeze-gate list |
|---|---|---|---|
| Target framework of the SDK, SDK.Testing and the template | `net10.0-windows` on every year (decision-023) | TASK-155, TASK-035 | **Yes** |
| Bootstrap target framework and floor check | `net8.0-windows` on 2025 and 2026 with a floor message; `net10` on 2027 | TASK-155, TASK-165 | **Yes** |
| SDK package and year versioning (`{year}.{version}`, AssemblyVersion `{major}.{minor}.0.0`) | Additive: a `2027.x` package. The scheme doesn't change | TASK-155 | Yes (additive) |
| `module.huml` year fields (`min-revit-version`, `max-revit-version`) | None: 2027 is a value | — | No |
| Asset names (module zips, bundle components) | Additive: `revit2027` zips and an `R2027` component, under TASK-169's rules | TASK-155, TASK-182 | Yes (additive) |
| MSBuild knobs (`RevitYear`, configurations, `RadKitSdkRevitYear`) | Additive: `2027`, `Debug R27` and `Release R27` | TASK-155 | Yes (additive) |
| Install layout (ApplicationPlugins bundle, `Addins\{year}`) | None intended; the bundle's load on 2027 is unmeasured | TASK-155 AC#3 | No (check) |
| `.addin` generation | None for 1.0 (no `ManifestSettings`). Isolation later ships through a Core self-update that rewrites `RadKit.addin`, provided TASK-117's owned-file apply keeps it updatable | — | Condition on the Bootstrap item |
| Bootstrap-to-Core contract | The Bootstrap loads Core into its own load context, with a scoped sibling resolver (decision-022) | TASK-165 | **Yes** |
| Module-window Wpf.Ui pattern (`wpf.md`: merge the Wpf.Ui pack URI in a code-only window) | None. Measured unchanged under isolation (variant D) | — | No |
| Module load-context delegation (internal; what modules see is one SDK identity) | TASK-181's two precisions. The target stays Default in 1.0 | TASK-181 | No (internal) |

TASK-154 itself changes no frozen surface:

- its AC#1 is met by decision-022 ("a decision not to is recorded");
- its AC#2 needs no 1.0 change beyond TASK-181;
- its AC#3's in-Revit tier already runs on 2027 once TASK-155 adds the configuration.

## Mechanics learnt (for TASK-155)

- **Switch the target framework per `.csproj`** (or in `Directory.Build.props`), never with a global
  `/p:TargetFramework`. Restore and project references ignore a global TFM and fail with NU1202.
- **Every year's unsigned prompt** is the window "Security - Unsigned Add-In". Its "Load Once" button
  can be clicked through `EnumChildWindows` plus `BM_CLICK`, which is how these runs were unattended
  (`revit-manual-test-checklist`).
