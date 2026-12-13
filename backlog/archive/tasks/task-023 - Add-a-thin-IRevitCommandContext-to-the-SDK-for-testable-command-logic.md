---
id: TASK-023
title: Add a thin IRevitCommandContext to the SDK for testable command logic
status: Done
assignee: []
created_date: '2026-06-21 21:05'
updated_date: '2026-06-22 10:54'
labels: []
milestone: m-10
dependencies: []
modified_files:
  - src/RadKit.Revit.SDK/IRevitCommandContext.cs
  - src/RadKit.Revit.SDK/NullRevitCommandContext.cs
  - src/RadKit.Revit.SDK/IRadKitCommandInitializer.cs
  - src/RadKit.Revit.SDK/RadKitCommandBase.cs
  - src/RadKit.Revit.Core/Commands/RevitCommandContext.cs
  - src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs
  - src/RadKit.Revit.SDK.Tests/Examples/SelectionMath.cs
  - src/RadKit.Revit.SDK.Tests/Examples/SelectionMathTests.cs
  - docs/conventions/command-authoring.md
  - .claude/rules/commands.md
priority: high
ordinal: 25000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Module business logic touches `Autodesk.Revit.*` directly, so it cannot be unit-tested headless. A thin command-context behind an SDK interface gives authors a fakeable entry point and lets them keep a pure functional core.

**Outcome:** Define `IRevitCommandContext` in the SDK exposing only the orchestration surface every command needs — active document/UIDocument handle, current selection, and a transaction runner — alongside the already-abstracted UI service / output / logger. Inject it through the existing `IRadKitCommandInitializer.Initialize` path and expose it on `RadKitCommandBase`.

**Handoff context:** Hard line — do NOT wrap the Revit object model. `Document`/`Element` stay concrete and are surfaced as-is; only orchestration is abstracted. This keeps the framework's maintenance bounded. Keep `System.Windows.*` out of all SDK signatures (existing rule). Document the functional-core / imperative-shell pattern authors should follow.

**Estimate:** ~1.5 ideal-dev-days.

Ref: `.Analysis/Review_20260621.md` §3.3, §7.1; brainstorm decision on thin-context scope.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IRevitCommandContext is defined in the SDK with no System.Windows.* in any signature
- [x] #2 It exposes active document/UIDocument access, current selection, and a transaction runner (run a named transaction over a caller action)
- [x] #3 RadKitCommandBase exposes the context, injected by the proxy through IRadKitCommandInitializer.Initialize
- [x] #4 The Revit object model itself is not wrapped (no IDocument/IElement abstraction is introduced)
- [x] #5 Documentation explains the functional-core / imperative-shell pattern authors should follow
- [x] #6 Solution builds with no new warnings and existing tests stay green
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added a thin, orchestration-only `IRevitCommandContext` to the SDK and injected it through the existing `IRadKitCommandInitializer.Initialize` path.

SDK:
- `IRevitCommandContext.cs` (new) — `HasActiveDocument`, `UiApplication`, `ActiveUiDocument`, `ActiveDocument`, `SelectedIds` (immutable snapshot), `Selection` (live escape hatch), and `RunTransaction(string name, Action<Document>)` returning `TransactionStatus` (commit on success; rollback + re-throw on exception so the proxy routes the traceback). No `System.Windows.*`; Revit/BCL types only. Object model is NOT wrapped — `Document`/`Element`/`ElementId` stay concrete (AC #1, #2, #4).
- `NullRevitCommandContext.cs` (new) — null-object default (analogue of `NullOutputChannel`); `HasActiveDocument==false`, null/empty members, and `UiApplication`/`RunTransaction` throw by design.
- `IRadKitCommandInitializer.Initialize` widened with a 4th param `IRevitCommandContext context`; `RadKitCommandBase` now exposes `protected IRevitCommandContext Context` (defaulted to the null-object, set in the explicit Initialize impl) (AC #3).

Core:
- `RevitCommandContext.cs` (new, internal sealed) — stores only the `UIApplication` and resolves `ActiveUIDocument` lazily per accessor (never caches a stale `UIDocument`).
- `RadKitCommandProxy.Execute` constructs `new RevitCommandContext(commandData.Application)` and passes it to `Initialize`. The widened signature touched exactly two sites (base + proxy) — the two-touch-point invariant; build confirmed nothing else implements/calls it.

Tests/docs:
- `Examples/SelectionMath.cs` + `SelectionMathTests.cs` (new) — a Revit-free pure-core example (POCO in/out) with 3 headless xUnit facts (no StaFact), proving the functional-core pattern that the context enables (AC #5 backing).
- `docs/conventions/command-authoring.md` (new) — author guide for the imperative-shell / functional-core pattern (AC #5).
- `.claude/rules/commands.md` (new, DoD #1) — maintainer design note: orchestration-only/no-wrapping hard line, testability-lives-in-the-core, lazy-UIDocument rule, null-object-throws-by-design, selection snapshot+escape-hatch rationale, the two-touch-point invariant, and the SDK doc-comment cref fully-qualification gotcha (Autodesk.Revit.Exceptions.InvalidOperationException clash).

Verification: solution builds Debug + Release with 0 warnings / 0 errors; full headless suite 70 passed, 0 skipped (67 prior + 3 new). DoD #2: deferred richer orchestration (TransactionGroup, IFailuresPreprocessor hook, generic RunTransaction<T>, fakeable selection seam) logged as TASK-044 (M-Docs). DoD #3: no HUML schema/Huml.Net change — N/A.

OUTSTANDING (manual-in-Revit, not blocking): confirm the widened injection path in Revit 2026 — run an existing RadKitCommandBase command (AlphaModule ThrowTestCommand / BetaModule BetaWindowCommand) to verify Output/Log still inject and the traceback still routes on throw; a focused Context/RunTransaction smoke check (named undo entry; rollback-on-throw) is deferred until a real command exercises it (no new sample command shipped, per the chosen scope).

MANUAL-IN-REVIT VERIFIED (2026-06-22): loaded Revit 2026; AlphaModule and BetaModule commands still inject Output and Log correctly through the widened IRadKitCommandInitializer.Initialize (4-param) path — no regression from adding the IRevitCommandContext parameter. The Context/RunTransaction smoke check remains deferred until a real command exercises it (no new sample command shipped).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
