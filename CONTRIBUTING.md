# Contributing to RAD·kit

Thanks for your interest in contributing! This page covers the practical mechanics: how to build,
how the two test tiers work, and what CI checks before a merge.

## History before 1.0

This repository starts from a single commit. The work before it is kept in a private archive, so the
commit IDs cited in the docs, the backlog and the plans refer to that archive, not to this history.

## Prerequisites

- **.NET 10 SDK** (the version `global.json` pins) — that's all you need to build and run the headless test suite. **No Revit
  install is required to build**: the Revit API comes from
  [Nice3point.Revit.Api](https://github.com/Nice3point/RevitApi) NuGet reference assemblies.
- **Autodesk Revit 2025.5+, 2026.5+ or 2027** (a local install) is needed only to *run* the add-in and the
  in-Revit integration suite. Revit **Viewer mode** (free, no licence) is sufficient for the
  integration tests.

## Build

```pwsh
dotnet build RadKit.Revit.sln                      # dev default (currently Revit 2026)
dotnet build RadKit.Revit.sln -c "Release R25"     # Revit 2025 surface
dotnet build RadKit.Revit.sln -c "Release R26"     # Revit 2026 surface
dotnet build RadKit.Revit.sln -c "Release R27"     # Revit 2027 surface
```

The build configuration selects the Revit year: package pins, `REVIT2025`/`REVIT2026`/`REVIT2027` constants,
a **per-year lockfile and obj directory**, and the deploy folder. If you change any
`PackageReference` or a central pin, regenerate **every** year's lockfiles, for the solution **and** the sample
modules outside it, before pushing:

```pwsh
foreach ($y in 2025, 2026, 2027) {
    dotnet restore RadKit.Revit.sln /p:RevitYear=$y
    dotnet restore src/modules/AlphaModule/AlphaModule.csproj /p:RevitYear=$y
    dotnet restore src/modules/AlphaModule.Tests/AlphaModule.Tests.csproj /p:RevitYear=$y
    dotnet restore src/modules/BetaModule/BetaModule.csproj /p:RevitYear=$y
}
```

CI restores all of them in `--locked-mode`, so a stale lockfile fails the build. The samples' lockfiles record
the central Revit API pins, so a pin change touches them too.

The sample modules (`src/modules/AlphaModule`, `BetaModule`) are deliberately **outside** the
solution; CI builds them separately, so if you touch the SDK surface, check they still compile.

## Testing — two tiers

| Tier | What | How | Needs Revit? |
|---|---|---|---|
| **Headless unit** (xUnit) | Everything Revit-free — the default for new logic | `pwsh tools/run-tests.ps1` (optionally `-Configuration "Debug R25"`) | No |
| **In-Revit integration** (NUnit + ricaun.RevitTest) | Revit-bound paths (loader, ribbon, dispatch) | `pwsh tools/run-integration-tests.ps1` | Yes — launches a local Revit in Viewer mode |

- The full tier-decision guide and suite inventory live in the
  [testing runbook](docs/conventions/testing.md); the in-Revit tier in depth in
  [integration testing](docs/conventions/integration-testing.md).
- **CI runs only the headless tier** (on every Revit-year package surface). The integration tier
  is **local**, because the hosted runners have no Revit: run it before submitting changes that touch
  Revit-bound paths. Builds are unsigned by default, so Revit stops at a *"publisher could not be
  verified"* dialog once per run. Click **Load Once**, never **Always Load**: that is a lasting trust
  change for an unsigned build. To avoid the prompt, sign your local builds
  ([integration testing](docs/conventions/integration-testing.md#known-limitation--unsigned-add-in-prompt-on-launch)).
- PRs that only touch Revit-free code need no local Revit at all — the headless suite plus CI
  is enough.

## Style

Style is codified in `.editorconfig` and gated by CI:

```pwsh
dotnet format RadKit.Revit.sln --verify-no-changes
```

Run `dotnet format RadKit.Revit.sln` before pushing to auto-fix. Note that
`TreatWarningsAsErrors` is on solution-wide.

## Documentation site

`docs/` is published to GitHub Pages by `.github/workflows/docs.yml`; `mkdocs.yml` lists the pages and leaves out the
internal ones (the audit, plans, decisions, the release checklist, the roadmap). Every PR builds it strictly: a link to
a page or an anchor that does not exist fails the check. Link to a file outside the published pages with its GitHub
URL (`https://github.com/primeBeri/radkit-revit/blob/master/...`), not a relative path. Preview it with
`pwsh tools/docs/Build-Docs.ps1 -Serve` (Python 3.10 or later), or build it once as CI does without `-Serve`.

## Pull requests

1. Fork/branch from `master`.
2. Keep changes focused; reference the backlog task ID (`TASK-xxx`) if one exists.
3. Make sure the headless suite passes for **every** supported year if you touched shared code:
   `pwsh tools/run-tests.ps1` (the default year, 2026), then again with `-Configuration "Debug R25"` and
   `-Configuration "Debug R27"`.
4. Run `dotnet format RadKit.Revit.sln`.
5. Fill in the PR template.

### Secrets and personal data

CI's `secrets` job scans every PR's commits with [betterleaks](https://github.com/betterleaks/betterleaks).
It uses betterleaks' default secret rules, plus `.betterleaks.toml`'s personal-data rules: a real account
name in a `C:\Users\<name>\` path, and an email address. Use placeholders such as `%USERPROFILE%`,
`%APPDATA%` or `C:\Users\<user>\`, and `example.com` addresses. The job also fails when a commit adds a
`*.pfx`, `*.p12`, `*.snk` or `radkit.signing.local.props` file.

A PR check runs only after the commit has reached GitHub, so it can report a leak but not prevent it. To
catch one before it is committed, add an optional pre-commit hook. Install betterleaks (the version that
`ci.yml` pins), then save this as `.git/hooks/pre-commit`:

```sh
#!/bin/sh
exec betterleaks git . --staged --config .betterleaks.toml --redact --no-banner
```

The custom rules' fixtures and their check live in `.github/secrets-fixtures/`. A new rule needs a
`{rule}.flag.txt` and a `{rule}.pass.txt` there.

## Architecture ground rules (the short list)

- Modules are isolated in collectible `AssemblyLoadContext`s; module windows must be
  **code-only WPF** (no XAML) — pack URIs break in collectible ALCs.
- Keep `Autodesk.Revit.*` types out of anything the headless suite loads (WPF is fine there, in a test
  marked `[StaFact]`) — see the [testing runbook](docs/conventions/testing.md) for the "Revit assembly load
  wall" and how to structure testable command logic (functional core, imperative shell).
- HUML over JSON for config; `DateTimeOffset` over `DateTime`; Serilog-style structured logging.
