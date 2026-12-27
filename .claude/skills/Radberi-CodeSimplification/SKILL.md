---
name: Radberi-CodeSimplification
description: >-
  Use when simplifying, de-duplicating or modernising C# in RAD·kit — when applying the end-of-plan
  review's suggestions, when the user asks to clean up or modernise code, or before refactoring code already
  under test. Holds the guardrails: what changes behaviour when applied mechanically here (the RevitAPI load
  wall, collectible module ALCs, code-only WPF, the Revit API context), which language features are usable on
  .NET 10, and the project rules every change respects.
---

# Code Simplification and Modernisation (C#)

You know the idioms. This skill is the guardrails: what changes behaviour when applied mechanically, which
recent features are worth reaching for here, and the project rules every change must respect.

## Priority order

1. **Standards violations**: analyser warnings (warnings are errors), `dotnet format` drift, naming,
   British spelling in UI text and domain terms, `DateTimeOffset` not `DateTime`, structured log templates.
2. **Clarity**: guard clauses, early returns, switch expressions instead of nested conditionals, names.
3. **Duplication**, after the rule of three (below).
4. **Modernisation**: lowest priority, never on untested code, and only where it removes real boilerplate.
   Swapping one readable form for a newer equivalent is churn.

## Never break these while simplifying

- **The load wall.** Moving a Revit type into a field, property, base type or signature of a
  headless-tested class makes the headless suite fail to load it. "Tidy" refactors that hoist a local into
  a field, or merge a Revit-free helper back into its Revit-touching caller, are the usual way this breaks.
- **ALC unloadability.** Anything that lets the Default ALC hold a reference into a module ALC (a static
  cache, an event subscription without a matching unsubscribe, a captured closure in a long-lived handler)
  stops hot-reload from unloading the module. Don't "simplify" away an explicit unsubscribe or a
  `Register(() => …)` cleanup.
- **Code-only WPF in modules.** Never convert a module window to XAML: pack URIs don't resolve from a
  collectible ALC (`wpf.md`). Never turn a window factory into a `Window` subclass "for clarity", nor bind
  to a module type other than an `INotifyPropertyChanged` view model through .NET-typed properties: WPF keeps a shown
  class, and .NET's `TypeDescriptor` any other bound module type, for the session, so the module can't unload
  (TASK-312, TASK-327).
- **Revit API context and the UI thread.** Revit API calls must run in a valid API context; don't move them
  into `Task.Run`, async continuations or timers to "unblock" code.
- **The SDK is a public contract.** Modules compile against `RadKit.Revit.SDK`. Renaming, removing or
  changing the signature of a public SDK member is a breaking change, not a simplification: ask first.
- **Fail-silent startup.** Catch-and-log blocks on startup and update paths are deliberate; never remove
  one to "let it surface".

## C#: what is usable here

`LangVersion` is `latest` and the runtime is **.NET 10** on every supported year (2025.5+, 2026.5+, 2027;
decision-023). New **syntax** compiles; **BCL APIs** newer than .NET 10 do not exist at runtime. When a
suggestion names an API, check it exists in `net10.0`. **Exception: the Bootstrap compiles for `net8.0` on
2025/2026**, so only .NET 8 APIs there (`System.Threading.Lock`, `Task.WhenEach` and similar are out).

Worth reaching for: collection expressions for fixed lists; switch expressions over enum/state ladders;
`ArgumentNullException.ThrowIfNull`; raw string literals for embedded HUML in tests. Changes to POCOs that
HUML populates go through the `huml-dotnet` skill first.

## When not to de-duplicate (rule of three)

Two occurrences: leave them. Code that merely looks alike but may evolve separately stays separate. If
extraction needs awkward generics or a bag of flags, the duplication is cheaper. Repetition in tests aids
readability. **Per-year `#if REVIT2025` branches are not duplication** to collapse: they track different
API surfaces.

## Project rules every change respects

- **Scope to the diff** (`git diff --name-only origin/master...HEAD`); don't modernise untouched code.
- British English for domain terms and UI text; American only in framework identifiers.
- Zero analyser warnings and `dotnet format --verify-no-changes` clean.
- Afterwards run the fast loop and the tiers covering the changed code; CI's matrix gates the PR (`AGENTS.md`). Never call a
  simplification safe on code with no coverage.

## Output

Group proposed changes by the priority tiers above. For each: file, before/after, and any caution from this
skill that applies. Flag anything touching the SDK's public surface, a module ALC boundary, a Revit API
call site or a headless-tested type explicitly.
