---
description: Comprehensive architecture review with design patterns analysis and improvement recommendations
model: sonnet
---

# Architecture Review

Perform a comprehensive architecture review of RAD·kit: **$ARGUMENTS**

## Scope

Use `$ARGUMENTS` to focus the review. With no arguments, review the whole system.

- **Area**: e.g. "Loader", "Updater", "Ribbon", "Output window", "SDK contract"
- **Pattern**: e.g. "functional core / imperative shell", "proxy slots", "HUML config"
- **Domain**: e.g. "security", "performance", "Revit-host safety", "testability"

## Ground Rules

- **Verify, don't assume.** Treat `AGENTS.md`, `CLAUDE.md`, `.claude/rules/`, `docs/conventions/` and the design spec
  (`docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`) as a starting point, then
  confirm against the code. Report what the code does, not what the docs claim; flag doc drift.
- **Cite specifics.** Every finding names a real `path:line`. No finding is just "✅ Good" without evidence.
- **Use CodeGraph first** (`codegraph_explore`) for call paths and blast radius; grep/Read only for
  configs, docs and what it doesn't index.
- **Check dependency versions live.** Pins live in `Directory.Packages.props` (per-year Revit groups);
  verify against latest stable via Context7 or `dotnet list package --outdated`. For Nice3point
  Toolkit/Extensions, check the RevitAPI version compiled into the DLL, not the nuspec.
- **Revit API facts come from `tools/inspect-revit-api.ps1`**, not memory.
- **Research current guidance** for the actual stack (Revit API, Nice3point Toolkit, WPF / WPF-UI,
  `AssemblyLoadContext`, Huml.Net, Serilog, xunit.v3 on MTP) and cite links in the report.

## Project Anchors

The invariants RAD·kit is built on. Check the code against them and flag any drift.

**Core / SDK / module split.** `RadKit.Revit.Core` is the `IExternalApplication`; `RadKit.Revit.SDK` is the
contract modules compile against (`IRadKitModule`, `IRadKitServiceProvider`, `RadKitCommandBase`,
`IOutputChannel`, `IRadKitUiService`). SDK changes are breaking for every module: flag any public SDK
change without a version consideration. No `System.Windows.*` in SDK signatures.

**Module isolation (`.claude/rules/loader.md`).** Each module loads into a collectible
`AssemblyLoadContext` for hot-reload. Flag anything that pins an ALC (static caches of module types,
events not unsubscribed, Core naming a module's `T`), shared-assembly prefixes beyond the whitelist,
path handling outside `PathContainment`, and compatibility gates that run after an assembly loads.
Assembly-version collisions with Revit's Default ALC (Serilog, Sinks.File, etc.) are a live risk.

**Revit-host safety.** API calls only in a valid API context: modeless UI routes through an
`ExternalEvent` (`RevitElementSelection`); no transaction from a dialog handler; `ExternalEvent.Create`
only at startup. Exceptions must not escape into Revit. Proxy-slot pools are a global ceiling
(`commands.md`): exhaustion degrades, never throws.

**Config is HUML** (`module.huml`, `huml.md`, `huml-schema.md`): lenient converters, errors naming the
module and key, GUID identity plus readable `id`. Flag JSON config or exceptions for bad user input.

**WPF (`wpf.md`, `wpf-templates.md`).** Code-only windows in modules; the WPF-UI split scope
(ThemesDictionary at app scope, ControlsDictionary never at app scope); Pattern A vs B; themed templates
that keep the required `PART_*` parts; no `ControlAppearance.Primary`.

**Testability and the load wall (`testing.md`).** `RevitAPI.dll` cannot load headless: decision logic
lives in Revit-free functional cores taking primitives; `Run` shells stay thin. Two tiers — headless
xUnit (`RadKit.Revit.SDK.Tests`) and in-Revit NUnit (`RadKit.Revit.SDK.IntegrationTests`) — never merged.
Assess TDD adherence and which logic is untestable because it sits in a shell.

**Build and versioning (`build.md`).** Revit 2025, 2026 + 2027 via per-year configurations, lockfiles and obj;
`net10.0-windows` (the Bootstrap `net8.0-windows` on 2025/2026) on a pinned SDK; zero warnings; generated `RadKit.addin`; the updater/bootstrap
(`updater.md`) and signing as trust boundaries. Flag year-specific code without `REVIT20xx`
guards and anything that breaks one year's build.

**Conventions.** `RadKit.Revit.*` namespaces, `{Author}.Modules.{Family}.{SubModule}` for modules,
Serilog-style templates, `DateTimeOffset` timestamps, British English in user-facing text.

## Review Dimensions

Assess each, scoring where useful and leading with the highest-impact findings. Depth follows `$ARGUMENTS`.

1. **System structure**: Core/SDK/module boundaries, folder and namespace organisation, dependency direction.
2. **Design patterns**: functional core / imperative shell, command proxy and slot pools, service
   provider, consistency and anti-patterns (god classes such as large panes or builders, leaky abstractions).
3. **Dependency architecture**: coupling, cycles, what crosses the ALC boundary, package hygiene.
4. **Data and control flow**: startup → module discovery → manifest → ALC → ribbon → command dispatch;
   hot-reload and unload; Output/Log pipeline.
5. **Performance and resource management**: Revit startup cost, ribbon build, UI-thread work, log volume,
   unload leaks, `CancellationToken`/`IDisposable` hygiene.
6. **Security and robustness**: updater sources and staging, signature checks, path traversal, untrusted
   manifest input, failure isolation (one bad module must not break Core or others).

Cover cross-cutting concerns where relevant: test coverage and tier balance, configuration, error
handling consistency, observability (Serilog, Output window), and a technical-debt inventory with
rough effort estimates. Cross-check open Backlog tasks (`backlog task list --exclude-status Done --max-count 500`) so findings that are
already tracked are labelled with their task id rather than reported as new.

## Output

Write the report to `.Analysis/Review_YYYYMMDD.md` (one run per day; `.Analysis/` is gitignored: create
it and the `.gitignore` entry if missing). Print a short summary to the console: overall assessment,
top 3–5 findings, per-dimension standing, and immediate next steps.

Structure the report as you see fit; a strong review generally includes:

- **Executive summary**: overall health, per-dimension standing, and the 3–5 findings that matter most
  (strengths and critical issues), each tagged 🔴/🟡/🟢.
- **Per-dimension sections**: findings with `path:line` evidence and, where it clarifies, short
  bad-vs-good snippets.
- **Diagrams where they earn their place**: Mermaid is welcome (Core/SDK/module/ALC boundaries, the
  load-and-dispatch sequence, trust boundaries for the updater). Include them because they reveal
  something, not to fill a template.
- **Improvement roadmap**: prioritised, actionable items with file paths and rough effort, phrased so
  each can become a Backlog task.
- **Risk assessment**: top risks with likelihood, impact, and mitigation priority.

For a large full review that risks exceeding output limits, split into an overview document that links
out to per-dimension files (e.g. `.Analysis/Review_YYYYMMDD_Security.md`).
