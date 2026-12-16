<h1>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/radkit-lockup-horizontal-dark.svg">
    <img alt="RAD·kit" src="docs/assets/radkit-lockup-horizontal.svg" width="320">
  </picture>
</h1>

[![CI](https://github.com/primeBeri/radkit-revit/actions/workflows/ci.yml/badge.svg)](https://github.com/primeBeri/radkit-revit/actions/workflows/ci.yml)
[![Revit 2025 | 2026 | 2027](https://img.shields.io/badge/Revit-2025%20%7C%202026%20%7C%202027-F9A800?labelColor=16191D)](docs/installation.md#requirements)
[![.NET 10](https://img.shields.io/badge/.NET-10-F9A800?labelColor=16191D)](global.json)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-F9A800?labelColor=16191D)](LICENSE)

**RAD·kit** is a modular, open-source Revit plugin framework targeting **.NET 10**. V1 will support
**Revit 2025, 2026 + 2027**; the build currently pins **Revit 2026** — the authoritative target is
`RevitYear` in [`Directory.Build.props`](Directory.Build.props).

**Supported Revit versions:** 2025.5 and later, 2026.5 and later, and 2027 with its first update (RevitAPI
27.0.10) or later. Builds of 2025 and 2026 before .5 run add-ins on .NET 8 and are **not supported**: RAD·kit shows a notice there and stays out of the way.
The minimum version follows the .NET LTS that Autodesk moves Revit onto, and each change is a release
decision announced in the release notes
([decision record](docs/decisions/2026-12-09-minimum-point-release-per-year.md)).

The core is a single Revit add-in (`IExternalApplication`) that discovers, loads and hot-reloads
**modules** from configuration. Each module is isolated in a collectible `AssemblyLoadContext`, declares
its ribbon and commands through a HUML manifest (`module.huml`), and talks to the core only through the
SDK contract — so modules ship and update independently of the framework.

- **Brand:** RAD·kit (interpunct) · **Code identifiers:** `RadKit` (PascalCase) · **CLI tools:** `radkit`
- Full design spec:
  [`docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`](docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md)

## Solution structure

```
RadKit.Revit.sln
src/
  RadKit.Revit.Core/          # The framework — an IExternalApplication on Nice3point.Revit.Toolkit
  RadKit.Revit.SDK/           # Shared contract: IRadKitModule, IRadKitLogger, IRadKitServiceProvider …
  RadKit.Revit.SDK.Testing/   # Headless + integration test fakes for the SDK abstractions
  RadKit.Revit.SDK.Tests/     # Headless unit suite (xUnit)
  RadKit.Revit.SDK.IntegrationTests/  # In-Revit suite (NUnit + ricaun.RevitTest)
  modules/                    # Local sample modules (AlphaModule, BetaModule)
tools/
  RadKit.Revit.IconHelper/    # CLI: Material Symbols → PNG generation
docs/                         # Conventions and design docs
```

Production module families live in their own repositories (`radkit-module-{family}`); see
[`docs/conventions/module-naming.md`](docs/conventions/module-naming.md).

## Build & deploy

- Target framework: `net10.0-windows` (the Bootstrap stays `net8.0-windows` on 2025/2026). **No Revit install is needed to build** — the Revit API
  comes from [Nice3point.Revit.Api](https://github.com/Nice3point/RevitApi) NuGet reference
  assemblies. A local **Autodesk Revit** is needed only to run the add-in and the
  integration tests.
- Build the solution: `dotnet build RadKit.Revit.sln` (defaults to Revit 2026).
- **Per-year configurations** (Revit 2025, 2026 + 2027 from one clone):
  `dotnet build RadKit.Revit.sln -c "Release R25"` / `-c "Release R26"` / `-c "Release R27"` (Debug
  variants exist too). The configuration selects the year's package pins, `REVIT20xx` constants,
  per-year lockfile/obj, and the deploy folder. Plain `Debug`/`Release` are the dev default
  (currently = R26).
- Post-build generates the `.addin` manifest and deploys the core add-in to
  `%APPDATA%\Autodesk\Revit\Addins\{year}\` (skipped when that folder doesn't exist).
- Package pins per year live in `Directory.Packages.props`; year plumbing in
  `Directory.Build.props`.

## Testing

RAD·kit has two test tiers — a **headless unit** suite (xUnit, milliseconds) and an **in-Revit
integration** suite (NUnit + [ricaun.RevitTest](https://github.com/ricaun-io/ricaun.RevitTest), which
launches a local Revit 2026 in free **Viewer mode**):

```pwsh
pwsh tools/run-tests.ps1              # headless unit suite
pwsh tools/run-integration-tests.ps1  # in-Revit integration suite
```

Full instructions, the unit-vs-integration decision guide, and the Viewer-mode boundary are in the
**[testing runbook](docs/conventions/testing.md)**.

## Documentation

**The documentation site: <https://primeberi.github.io/radkit-revit/>**, with
[Help](https://primeberi.github.io/radkit-revit/help/) for Revit users and BIM managers and
[Developer](https://primeberi.github.io/radkit-revit/developer/) for module authors. It is built from `docs/` on each
push to master; the documents below are the same pages.

- [Installing RAD·kit](docs/installation.md): requirements, the per-user bundle and Revit's unsigned add-in prompt,
  upgrades, removal and recovery, modules, troubleshooting, and enterprise deployment.
- [Distributing RAD·kit in an office](docs/distribution.md): for BIM managers — an office share for RAD·kit and
  modules, update sources, publishing safely, and turning updates off.
- [Configuration](docs/conventions/core-config.md): every key of the user's and the machine's `config.huml`.
- [Changelog](CHANGELOG.md): what changes in each release.
- [Security policy](SECURITY.md): how to report a security problem, and what is by design.
- [Trust model](docs/trust-model.md): **read before installing modules or configuring update sources.** Everything
  runs at full trust, sources are trusted by configuration, releases are unsigned, and logs record your user name.
- [Testing runbook](docs/conventions/testing.md) — how to run the suites, tiering, Viewer-mode boundary.
- [Integration testing](docs/conventions/integration-testing.md) — the in-Revit tier in depth.
- [Design spec](docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md) — the full system design.

Writing modules:

- [Module authoring](docs/conventions/module-authoring.md) — **start here:** from the template to a button in Revit,
  the lifecycle, reloading and testing.
- [Module manifest](docs/conventions/module-manifest.md) — every `module.huml` field and what happens when it is wrong.
- [Command authoring](docs/conventions/command-authoring.md) — writing testable module commands.
- [Module project files](docs/conventions/module-csproj.md) — the csproj, dependencies and build plumbing.
- [Packaging and publishing](docs/conventions/module-publishing.md) — the per-year zips, sources, and the first install.
- [Module settings](docs/conventions/module-settings.md) — saving a module's settings.
- [Module naming](docs/conventions/module-naming.md) — module identity and repository layout.
- [Versioning](docs/conventions/versioning.md) and [compatibility](docs/conventions/compatibility.md) — version rules
  and what RAD·kit 1.x keeps stable for modules.

## Contributing

Contributions are welcome — see **[CONTRIBUTING.md](CONTRIBUTING.md)** for the build/test
workflow (no Revit install needed for the headless tier), style gates, and PR checklist.

## License

RAD·kit is released under the **MIT License** — see [`LICENSE`](LICENSE) for the full text.
