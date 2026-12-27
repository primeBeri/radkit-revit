# AGENTS.md — RAD·kit

Tool-neutral instructions for coding agents in this repository. `CLAUDE.md` imports this file and adds only
Claude Code specifics; if the two disagree, fix the disagreement rather than choosing one.

## Project Overview

**RAD·kit** is a modular, open-source Revit plugin framework targeting .NET 10 (decision-023).

**Supported Revit versions: 2025, 2026 + 2027.** The dev-default build target is `RevitYear` in
`Directory.Build.props` (currently **2026**); the per-year build matrix is in `.claude/rules/build.md`.
Design spec: `docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`.

- **Brand:** RAD·kit (interpunct) · **Code identifiers:** RadKit (PascalCase) · **CLI tools:** radkit (lowercase)

## Who Decides (decision-035)

**Plans need no approval:** write the plan on the task and start. **Stop and ask only for:** a change to what RAD·kit
does for its users; work that contradicts a recorded decision; breaking or removing a public SDK member; a release
threat; discarding work or anything else that cannot be undone; three failed fixes in a row. Everything else, draft
triage and tiers included, is yours: decide, record the reason on the task, report it. Unattended: record the
question, pause the task, take the next ready one.
**Merge** a PR yourself once CI is green on its final commit and the review is closed. The owner merges anything that
changes what users see, breaks the SDK or is a release, and approves every change to `AGENTS.md`, `CLAUDE.md`, the
skills and the settings (a learning added to a rule file is yours).

## Solution Structure

`src/modules/` holds only the sample modules, `AlphaModule` and `BetaModule`. Production module families live in their
own repositories (`radkit-module-{family}`): `docs/conventions/module-naming.md`.

## Build & Test Commands

- **Building** needs no Revit install (Revit API comes from Nice3point.Revit.Api NuGet reference
  assemblies); a local Revit is required only to **run** (deploy target, integration tests, manual smoke).
- **SDK vs TFM:** `global.json` pins SDK 10.0.404 (CI reads it too); every project targets `net10.0-windows`,
  except the IconHelper CLI (`net10.0`) and the Bootstrap on 2025/2026 (`net8.0-windows`).
- **Per-year build configurations:** `-c "Release R25"` / `"Release R26"` / `"Release R27"` (+ Debug) select the
  year: package pins, `REVIT2025`/`REVIT2026`/`REVIT2027` constants, per-year lockfile + obj, `Addins\{year}` deploy.
  Plain `Debug`/`Release` = the dev default (2026). Full gotcha list: `.claude/rules/build.md`.
- Post-build generates `RadKit.addin` (not hand-maintained) and deploys to
  `%APPDATA%\Autodesk\Revit\Addins\$(RevitYear)\`. `RevitDir` remains only for targets that touch a live install.

**Standard verification** (the skills' term) is CI's matrix (`.github/workflows/ci.yml`) on the PR's final commit,
green and read. Run it locally, as below, only when CI is unavailable or for build, packaging or per-year changes:
```powershell
foreach ($y in 25, 26, 27) {   # every supported year; read each year's output, a failure does not stop the loop
  dotnet restore RadKit.Revit.sln /p:RevitYear=20$y --locked-mode
  dotnet build   RadKit.Revit.sln -c "Release R$y" --no-restore      # zero warnings: warnings are errors
  dotnet test    --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj -c "Release R$y" --no-build --hangdump --hangdump-timeout 2m
  foreach ($m in 'AlphaModule', 'BetaModule') { dotnet restore src/modules/$m /p:RevitYear=20$y --locked-mode; dotnet build src/modules/$m -c "Release R$y" --no-restore }  # not in the .sln
}
dotnet format  RadKit.Revit.sln --verify-no-changes --no-restore
```

**Extra tiers**, when the change calls for them (say in the report which ran):

- **In-Revit integration** (Revit-bound paths): `pwsh tools\run-integration-tests.ps1 [-Configuration "Debug R2x"]`.
- **Bundle** (build, packaging, signing, deploy changes): `pwsh tools/pack-bundle.ps1`.
- **Revit smoke** (startup, ribbon, updater, hot-reload): **run it yourself** on every installed year, the legs the
  change touches (all of them at RCs and smoke windows): launch Revit, read the log, query via rvt-mcp
  (`revit-manual-test-checklist`). Encoded legs: `pwsh tools/smoke/Invoke-RadKitSmoke.ps1 -LegFile … -Leg …`.
  **The owner is the bottleneck:** give them only checks needing human eyes or hands, their own merges and product
  decisions (*Who Decides*), step by step in the gitignored `MANUAL-CHECKS.md` (main checkout root).

**Before push** (and after review fixes, scoped to what they can affect; docs need nothing): the fast inner loop,
`pwsh tools/run-tests.ps1` (headless, dev-default year), plus a build of any year whose code changed. Single test:
`dotnet test --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj --filter "FullyQualifiedName~<Name>"`.
The headless suite is xunit.v3 on Microsoft.Testing.Platform (root `global.json`); the in-Revit suite stays
on VSTest via a nested `global.json`, so run it with `tools/run-integration-tests.ps1`, not `dotnet test` from the root.

## Architecture

- **Core** (`RadKit.Revit.Core`) is an `IExternalApplication` built on Nice3point.Revit.Toolkit
- **SDK** (`RadKit.Revit.SDK`) defines `IRadKitModule`, `IRadKitLogger`, `IRadKitServiceProvider` — the contract between core and modules. It **references the Revit API** (Nice3point.Revit.Api NuGet reference assemblies) for the command/output/UI contract types (`IRevitCommandContext`, `IOutputChannel.WriteElementLink(ElementId)`, `RadKitCommandBase`); only a subset of the SDK is headless-safe — see `docs/conventions/testing.md`.
- **Modules** are isolated via `AssemblyLoadContext` (collectible) for hot-reload support
- **Module identity** uses GUID as primary key + human-readable `id` field; naming convention in `docs/conventions/module-naming.md`
- **Icons** are committed PNGs, made by hand with the Icon Helper CLI (Material.Icons + SkiaSharp)
- **Theming** uses `_D`/`_L` suffix convention for dark/light icons; WPF dialogs use `RadKitTheme` resource dictionary

## Coding Conventions

- **Namespaces:** `RadKit.Revit.*` for core/SDK. Modules follow `{Author}.Modules.{Family}.{SubModule}` (family) or `{Author}.Modules.{Module}` (standalone). Local sample modules (`AlphaModule`, `BetaModule`) are exempt. See `docs/conventions/module-naming.md`.
- HUML over JSON for all config files; a module's ribbon, icons and links are declared in `module.huml`
- WPF for all UI (no WinForms); a module window is a plain code-built `Window`: no WPF subclass, bindings to module types only via an `INotifyPropertyChanged` view model
- Serilog-style structured logging templates: `_log.Info("Processing {RoomId}", id)`
- `DateTimeOffset` not `DateTime` for timestamps

## Testing

TDD (red/green/refactor) for all features and fixes (Claude Code: `Radberi-TDD`). Two tiers: the headless
xUnit suite (`src/RadKit.Revit.SDK.Tests/`, no skipped tests, no Revit process) and the in-Revit NUnit suite
(`src/RadKit.Revit.SDK.IntegrationTests/`, ricaun.RevitTest). The tier-decision guide and the load wall:
`docs/conventions/testing.md`, `docs/conventions/integration-testing.md`, `.claude/rules/testing.md`.

**Debugging:** find the root cause before fixing, and reproduce it with a failing test first. Three failed fixes in
a row usually mean the design is wrong: stop and ask.

Before claiming any work complete: read the standard verification's result and each extra tier run — evidence first.

## Task Management

Backlog.md, CLI mode (block below). Track multi-step features, investigations and refactors; don't track
quick fixes or questions. Project workflow: the `Radberi-BacklogMd` skill; the Definition of Done
items are project defaults in `backlog/config.yml`. **Every task belongs to a milestone**: a thread
milestone for the current work, or one of the rolling milestones **`Bug Fixes`**, **`Mop-up`**,
**`Ideas`**, which are drained, never archived.
**Plan and order:** `docs/roadmap.md` (phases, ordinal bands, tier labels). Work found mid-task becomes a draft, not
a fix (`Radberi-PlanExecute` › *Work Found Mid-Task*); `pwsh tools/roadmap-status.ps1` shows where things stand.

## Rules index (`.claude/rules/`)

Each governs its `paths:` frontmatter. **Read the matching one before editing** (Claude Code loads it):

| File | Governs | Loads when you touch |
|---|---|---|
| `build.md` | per-year build matrix, lockfiles, CI | `*.csproj`, `*.props`, `*.targets`, `.github/**`, `tools/*.ps1` |
| `build-release.md` | SDK packaging, module build plumbing, bundle, signing | `tools/pack-*.ps1`, `tools/sign-radkit.ps1`, `release.yml`, SDK `build/**`, Core/SDK csproj |
| `commands.md` | command dispatch, proxy slots, `IRevitCommandContext` | `**/Commands/**`, `RadKitCommand*.cs`, `ProxySlot*.cs` |
| `huml.md` | HUML syntax, `module.huml` authoring gotchas | `**/*.huml` |
| `huml-schema.md` | schema failure modes, lenient converters, error messages | manifest/config POCOs, `Loader/` HUML converters |
| `icons.md` | icon cache, PNG hot-refresh, dropdown icons | `**/Icons/**`, `RibbonBuilder.cs`, dev-reload files |
| `integration-testing.md` | in-Revit NUnit tier | `src/RadKit.Revit.SDK.IntegrationTests/**` |
| `loader.md` | module ALC, unload pinning, year-scoped state, test seams | `**/Loader/**`, `**/Versioning/**` |
| `loader-gate.md` | compatibility gate, SemVer, path containment | `**/Versioning/**`, the gate and containment call sites |
| `output-window.md` | Output/Log model + panes, subscription lifecycle | `**/Output/**`, `Output*.cs`, `LogPane.cs` |
| `ribbon.md` | ribbon build, Revit ribbon limits, hot-reload diff | `**/Ribbon/**` |
| `ribbon-highlight.md` | per-button highlight badges | `RibbonBuilder.cs`, `AdWindowsBridge.cs`, button config |
| `templates.md` | the `dotnet new` module templates | `src/RadKit.Revit.Templates/**`, `Test-ModuleTemplate.ps1` |
| `testing.md` | the Revit-assembly load wall, headless tier | `**/*Tests/**`, `**/*Testing/**` |
| `ui-service.md` | `IRadKitUiService` dialogs | SDK `**/Ui/**`, the dialog files in `UI/` |
| `updater.md`, `updater-sources.md` | staging, apply and rollback, in-session update; sources and the update check | `**/Updates/**`; the source and check files |
| `updater-core.md` | core self-update, bootstrap | `**/*Bootstrap*`, `**/Updates/Core*.cs` |
| `wpf.md` | WPF-UI split scope, code-only windows, panes | `**/UI/**`, `*Window.cs`, `*Pane.cs`, `*Dialog.cs` |
| `wpf-templates.md` | DataGrid / ComboBox / TextBox templates | `**/UI/**`, `*Window.cs`, `*Pane.cs` |

**Cross-cutting, so it applies even when `testing.md` is not loaded:** `RevitAPI.dll` /
`RevitAPIUI.dll` cannot load in the headless test process. A type that names an `Autodesk.Revit.*` type in a
**field**, or that a headless-tested type forces to load, falls behind that wall; WPF loads headless under
`[StaFact]`. Check `testing.md` before adding a Revit type anywhere.

<!-- BACKLOG.MD GUIDELINES START -->
<!-- backlog.md-instructions-version: 1.57.4 -->
<CRITICAL_INSTRUCTION>

## Backlog.md Workflow

This project uses Backlog.md for task and project management.

**At the beginning of each conversation in this project, run `backlog instructions overview` before answering or taking action. Re-read it only if you have not read it yet in the current conversation.**

Use the overview to decide whether to search, read, create, or update Backlog tasks.

Before task lifecycle actions, read the matching detailed guide:
- `backlog instructions task-creation` before creating or splitting tasks
- `backlog instructions task-execution` before planning, changing status or assignee, adding a plan or implementation notes, or implementing task work
- `backlog instructions task-finalization` before checking acceptance criteria, writing final summaries, or moving tasks to terminal statuses

Use `backlog <command> --help` before running unfamiliar commands. Help shows options, fields, and examples.

Do not edit Backlog task, draft, document, decision, or milestone markdown files directly. Use the `backlog` CLI so metadata, relationships, and history stay consistent.

</CRITICAL_INSTRUCTION>
<!-- BACKLOG.MD GUIDELINES END -->
