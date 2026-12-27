---
name: Radberi-TDD
description: Use when implementing any feature or bugfix, or writing, changing or fixing tests, before writing implementation code - test-first discipline plus this repo's two test tiers (headless xUnit, in-Revit NUnit), the RevitAPI load wall and the fakes-not-mocks strategy
---

# Test-Driven Development and Testing

Covers only what differs from common defaults here. Commands are in `AGENTS.md` › *Build & Test Commands*;
the tier guide and suite runbook are in `docs/conventions/testing.md`. The load-wall rules auto-load from
`.claude/rules/testing.md` when you touch test files.

## The discipline

- **Watch it fail.** Run the new test alone and confirm it *fails* (not errors) for the expected reason
  before writing the code. If you didn't see it fail, you don't know it tests the right thing.
  Single test: `dotnet test --project src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj --filter "FullyQualifiedName~<Name>"`.
- Minimal code to green, then refactor with the suite green. Bug fixes start with a test reproducing the bug.
- Exceptions (throwaway spikes, generated code, config, pure WPF layout): note the exception and proceed.

## Pick the tier before writing the test

| The code under test… | Tier |
|---|---|
| is Revit-free and WPF-free (POCOs, parsers, version maths, staging decisions) | **Headless xUnit** (`[Fact]`/`[Theory]`) — the default |
| constructs WPF objects but no Revit types | Headless, `[StaFact]` (Xunit.StaFact) |
| needs `RevitAPI.dll` / `RevitAPIUI.dll` at runtime | **In-Revit NUnit** (`src/RadKit.Revit.SDK.IntegrationTests/`), read-only, Viewer mode |
| is ribbon, dialogs or hot-reload behaviour no test can reach | Revit smoke, run by you (launch Revit, rvt-mcp, logs); only what needs human eyes goes to the user |

**Prefer moving the decision out of the Revit-bound type** so the headless tier can reach it: a static,
Revit-free helper or POCO that the Revit-touching shell calls. Most of the suite exists because of this split.

**The load wall:** a headless test fails with `FileNotFoundException: RevitAPI` the moment the runtime loads
a type that names an `Autodesk.Revit.*` type in a **field**, signature or base type — including types the
class under test merely drags in. Check `.claude/rules/testing.md` before giving a tested type a new
dependency.

## Stack (these fight training priors)

- **xunit.v3** on Microsoft.Testing.Platform: pass `TestContext.Current.CancellationToken` to cancellable calls
  (xUnit1051 asks for it), and run a single test with `--filter`, as `AGENTS.md` shows.
- **Plain `Assert.*`** throughout (`Assert.Equal`, `Assert.Single`, `Assert.Throws`). No FluentAssertions,
  AwesomeAssertions or Shouldly — don't introduce one.
- **No mocking library.** Hand-written fakes and test doubles in the test project; real temp directories
  for file-system code (create under `Path.GetTempPath()`, delete in `Dispose`).
- **In-Revit tier is NUnit pinned to exactly 3.13.3** (ricaun.RevitTest rejects any other version at load).
  Tests stay read-only: Viewer mode cannot save (2025, 2026), SDK.Testing's runner refuses saves on every year,
  and the suite must not mutate the user's documents.
- Every supported year: `-c "Debug R25"`, `"Debug R26"` or `"Debug R27"` picks the API surface. Year-specific
  code (`#if REVIT2025`) needs a test that runs under the year it guards.

## What a good test here asserts

- If a test would still pass with the production logic deleted, it is testing the fake.
- No test-only methods on production classes; `InternalsVisibleTo` the test project is the existing route.
- Failure modes are behaviour: a malformed manifest, an unreachable update source or a locked file must
  produce the logged, non-fatal outcome the code promises — assert that, not just the happy path.
- Nothing that can fail Revit startup: startup paths are fail-silent by design, so test that they swallow
  and log rather than throw.

## Waiting

Never `Thread.Sleep`/`Task.Delay` or a fixed timeout to wait for state. Wait on the condition, bounded, with a
message naming it; for the WPF dispatcher, pump it deterministically rather than sleeping.
