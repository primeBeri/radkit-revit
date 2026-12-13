# Report 02 — Code Quality & Architecture

**Series:** Route to V1 · [Executive summary](00-executive-summary.md)
**Scope:** confirmed bugs, security, architecture/tech-debt, C# 12/.NET 8 practice, dependencies, tests, DX, docs. All findings below were verified against the code by the lead reviewer, not just reported by audit sweeps. Settled decisions recorded in `.claude/rules/` and the June advisor round were honoured and are not re-litigated.

---

## 1. Confirmed bugs (fix in RV1-A — two block the current uncommitted work)

### QC-01 · Lenient-enum integer branch always throws — defeats its own purpose ⚠ blocks TASK-060/061 merge

`Loader/LenientEnumConverter.cs:64-69` (and the nullable twin at `:134-139`):

```csharp
var numeric = Convert.ToInt64(intScalar.Value);
if (Enum.IsDefined(typeof(TEnum), numeric))   // ArgumentException: Int64 vs Int32-backed enum
```

`Enum.IsDefined(Type, object)` throws `ArgumentException` when the boxed value's type differs from the enum's underlying type. These enums are `int`-backed and `numeric` is `long`, so **any** integer scalar (`status: 2`, `highlight: 1`, `log-level: 3`) — valid ordinal or not — throws out of the converter and hard-fails the whole manifest parse: exactly the failure TASK-060/061 exist to prevent. The branch is untested (all soft-fail fixtures use string values).
**Fix (S):** convert via `Enum.GetUnderlyingType` or compare against `Enum.GetValues<TEnum>()`; on no match, `Warn` + fallback. Add integer-scalar cases to the new converter tests (QC-20).

### QC-02 · Multi-module rebuilds silently drop reload/icon-refresh prompts

`Commands/DevReloadHandler.cs:21` and `Icons/IconRefreshHandler.cs` each hold **one** pending target (`_pendingGuid` / `_pendingModuleIconDir`); `DeveloperModeWatcher` debounces per-module but funnels into that single slot, and `ExternalEvent.Raise()` coalesces. A solution rebuild touching several modules fires the timers together — last `SetPending` wins, the rest are silently skipped. Dev-mode-only, but it degrades the headline hot-reload loop precisely when a family mono-repo builds several modules at once.
**Fix (M):** locked `HashSet<>` of pending targets, drained in a loop inside `Execute`.

### QC-03 · Icon/highlight map builders leak proxy slots for buttons that never build ⚠ blocks TASK-058 merge

`RibbonBuilder.BuildProxyNameToHighlightMap` (`:492-505`) calls `ProxyTypePool.AssignCommandSlot`/`AssignLinkSlot` for **every** Push/ResourceLink leaf with no command/url presence gate; the icon map (`:420-455`) gates on `Icon` but not on `Command`/`Url`. Contrast `GetProxyNameForButton` (`:393-396`) and the build path, which both gate. `Assign*` permanently reserves a pooled slot — so a soft-failed button (push with missing `command`, warned and skipped by the builder) still consumes a slot from the finite pool (256/64), drawing it toward the TASK-036 exhaustion threshold. `ApplyModuleHighlight` also builds the map before its `None` fast-path and per-panel, re-walking the whole module ribbon O(panels) times.
**Fix (M):** apply the same presence gates as the build path; build maps once per module. Folds naturally into QC-07.

### QC-04 · `ThemeManager` leaks a stream per theme toggle

`Icons/ThemeManager.cs:278-283` — `GetManifestResourceStream` is never disposed (no `using`), unlike the disciplined pattern everywhere else (`IconResolver.LoadFromStream`, `App.LoadEmbeddedIcon`). Minor, unbounded-per-toggle.
**Fix (S):** `using var stream = …`.

## 2. Security (trusted-module model respected; both are containment-consistency fixes)

### QC-05 · Manifest `id` feeds the shadow-copy path unvalidated

`ShadowCopyHelper.Copy` builds `Path.Combine(root, $"{moduleId}-{timestamp}")` from `Manifest.Id`, but `Validate()` (`ModuleManifest.cs:149-150`) checks `Id` only for non-blank — no separator/rooted/traversal guard, unlike the `Assembly` field. The `assembly` containment check anchors on the (possibly escaped) shadow path, so it cannot catch an escape one level up. Within the trusted-module boundary, but the containment guarantee the `assembly` validation was built for doesn't actually hold, and a mistyped `id` is a realistic non-malicious trigger.
**Fix (S):** reject `Id != Path.GetFileName(Id) || Path.IsPathRooted(Id)` in `Validate()` (mirroring the `Assembly` rule) — or derive the directory segment from the GUID.

### QC-06 · Containment check exists on one ALC load site, not the other

`ReflectionModuleActivator` has the `GetFullPath` + prefix check; `RadKitCommandProxy.ResolveAndInitialize` (`:163-164`) loads `Path.Combine(ShadowCopyPath, AssemblyFile)` without it. Not independently exploitable today (the value was validated upstream), but the two sites enforce different invariants on the same operation.
**Fix (S):** one shared helper, called at both.

## 3. Architecture (verified; do QC-07/08/09 in V1, defer the rest deliberately)

The repo median file is 73 lines; `RibbonBuilder.cs` is **1,219** (next largest: `LogPane.cs` at 799) and is the most-churned file in the current worktree (+344 uncommitted lines). Three targeted moves shrink the risk without a big-bang refactor:

- **QC-07 · One manifest leaf-walk (M).** The `tab → panel → button → (Stack children / Pulldown+SplitButton items)` type-switch is hand-reimplemented 5+ times (`RegisterButton` :1116, `BuildProxyNameToIconMap` :411, `BuildProxyNameToHighlightMap` :483, `FlattenButtonKeys` :368, `GetProxyNameForButton` :379). The icon and highlight maps are an already-diverged copy-pair (different gates — which is QC-03). One `IEnumerable<(string Panel, ButtonConfig Leaf)>` enumerator; the passes become projections. Preserve slot-assignment idempotency/ordering. A new `ButtonType` currently means editing five walks in lockstep; hooks and the updater will only add more consumers.
- **QC-08 · `ButtonBuildContext` (M).** `BuildExhaustedPlaceholder` takes 10 params, `FinishButton` 9, `BuildStack` 9, `BuildPulldownItem` 9 — the same 5–6 values threaded everywhere (TASK-057 added three parameters solely to reach a leaf, per its own doc comment). A `readonly record struct` context ends the churn and makes any later decomposition mechanical.
- **QC-09 · Exhausted-name helper (S).** `$"{moduleGuid:N}_Exhausted_{panel}_{name}"` appears **9×** (producer `BuildExhaustedPlaceholder` :803 + 8 consumer reconstructions). A format change would silently break icon/highlight matching for exhausted buttons on hot-reload — no compile error, no test. One `static string ExhaustedProxyName(...)`.

**Deferred post-V1, with reasons (PV-04…PV-07):**
- Full `RibbonBuilder` decomposition (walker/factory/differ) — reassess after QC-07/08/09; they may be enough.
- Global-state consolidation — three idioms across ~7 stores (`CommandRegistry` AppDomain-backed, plain static dicts `ModuleRibbonRegistry`/`CoreServices`, singletons/statics elsewhere). Real coupling cost, MED risk to touch, zero user-visible payoff right now. At minimum, document "where shared state goes" in `.claude/rules/`.
- Loader ↔ Ribbon bidirectional coupling — a real cycle (`ModuleLoader` calls 4 Ribbon types; Ribbon depends on loader records). Invert via a small `IRibbonLifecycle` port when it next hurts.
- 576 pre-generated proxy slots — **keep as-is** (verdict, not a gap). Cheap hardening: a unit test asserting `ProxyTypePool`'s prefix/count constants against the generated file so drift fails fast instead of at Revit load.
- Brush duplication (`MakeFrozenBrush` + error palette in both `OutputPane` and `LogPane`) — fold into `DialogChrome` opportunistically.

## 4. C# 12 / .NET 8 & dependencies

**Verdict: the code is idiomatic and consistent; what's missing is enforcement.** Verified clean: file-scoped namespaces in all 136 Core/SDK files, records for immutable internals with Huml-required mutable POCOs correctly exempted, no `#nullable disable`, no async hazards (zero `async void`/`.Wait()`), disciplined disposal (QC-04 is the one exception found), no LINQ in the named hot paths. Primary constructors / collection expressions absent but converting would be churn, not payoff — do not bother.

- **QC-10 (S) · `.editorconfig` + `AnalysisLevel`** — codify the existing style; introduce with a curated ruleset (a raw `EnforceCodeStyleInBuild` under `TreatWarningsAsErrors` will produce an error burst).
- **QC-11 (S) · `GenerateDocumentationFile` on SDK.Testing** — the SDK gates public docs via CS1591; the Testing package (equally module-author-facing) doesn't.
- **QC-12 (S) · NuGet lockfiles** — direct pins are central, transitives float. With a pre-1.0 beta parser (Huml.Net 0.2.0-beta.2) on the critical load path and a documented history of breaking renames between beta drops, reproducible restores are the cheap insurance. Keep the exact pin; run the full deserialization suite before any bump; the converter seam (`GuidConverter`/`LenientEnumConverterFactory`) is the vendoring point if upstream stalls. (Minor: `GuidConverter.cs:9` still cites "0.2.0-alpha.1".)
- **PV-08 · xUnit v3** — defer; blocked on an STA story for the WPF tests, no EOL pressure.
- **PV-13 · exception hierarchy** — considered, not worth doing; author-facing error *messages* are already good, and nothing branches on exception type.

## 5. Tests

Coverage inside the documented platform walls is healthy (180 headless tests, 0 skips; 12 in-Revit). Gaps that matter:

- **QC-19 (S)** · `DisabledModulesStore` has zero direct tests (round-trip, missing/malformed file, unknown GUID) — a user's disable choices could silently drop.
- **QC-20 (S)** · `GuidConverter`/`LenientEnumConverter` tested only through whole-manifest parses — direct boundary tests **would have caught QC-01**. This is the soft-fail/hard-fail boundary being actively reworked (tasks 060/061); test it directly.
- **QC-21 (M)** · Panel-ordering comparator (`(Tab, Order, Name)`) is inlined in the Revit-bound builder — extract Revit-free and test; user-visible ordering can regress with no signal today.
- **QC-22 (S)** · `IconResolverTests` never resets the process-wide static cache — latent order-dependence; add teardown.
- **QC-05 test** · min-core/min-revit enforcement tests land with MV-05/06.
- **PV-09** · theme toggle, icon hot-reload, highlight badges, output window have neither tier of automated coverage — exactly the subsystems the current work touches. In-Revit tests are L and gated on the trust prompt (MV-07); keep on the manual checklist for V1, automate post-V1.

## 6. DX & docs

- **QC-13 (M) · CI.** None exists (`.github/` has no workflows) for a project whose README courts community contributions — and today no GitHub-hosted runner *could* build it, because every project (including the SDK and therefore the headless tests) resolves Revit DLLs from a local install. **MV-01 (NuGet API references, report 03) is what unlocks this** — after it, a standard `windows-latest` workflow can restore, build, run the 180 headless tests, and `dotnet format --verify-no-changes`. Add contributor scaffolding (CONTRIBUTING with the Revit prereq for the integration tier, PR/issue templates) alongside.
- **QC-14 (S) · Deploy lock.** `DeployAddin` `<Copy>` has no `ContinueOnError` — with Revit open, every build hard-fails on the locked Core DLL (MSB3027), defeating the hot-reload loop the framework sells. Warn-and-continue (message: "Revit running — restart to pick up Core changes"); keep failing for module deploys, which aren't locked.
- **QC-15 (S) · `tools/self-check.ps1`** checks a path that moved to `.archive/` and greps two hardcoded commit hashes — it can never pass. Delete or repoint; a checked-in tool that always fails trains people to ignore tooling.
- **QC-16 (S) · CLAUDE.md is wrong about the SDK**: "no Revit API dep" — the SDK references RevitAPI/RevitAPIUI and seven SDK files use `Autodesk.Revit.*`. This mis-claim also feeds the wrong CI mental model. Correct it to "references the Revit API for the command/output/UI contract types; only a subset is headless-safe (see testing.md)".
- **QC-17 (S) · CLAUDE.md testing section** claims two skipped tests that no longer exist and under-lists the suites. Point at `docs/conventions/testing.md` instead of duplicating it.
- **QC-18 (S) · Version claims**: spec says 2025+, README/CLAUDE say 2026+, build pins 2026. Reconcile once the MV plan (report 03) fixes the answer to "2025+2026".

## 7. Suggested backlog conversion (RV1-A/B unless noted)

| Register ID | Suggested task title | Effort | Note |
|---|---|---|---|
| QC-01 | Fix integer-scalar branch in Lenient(Nullable)EnumConverter + integer test cases | S | Before TASK-060/061 work merges |
| QC-03 | Gate slot assignment in icon/highlight maps on command/url presence; build maps once per module | M | Before TASK-058 merges; or fold into QC-07 |
| QC-02 | Queue pending targets in DevReloadHandler/IconRefreshHandler | M | |
| QC-04 | Dispose theme-dict resource stream | S | |
| QC-05 | Path-validate manifest `id` (+ validation tests) | S | |
| QC-06 | Shared shadow-path containment helper for both load sites | S | |
| QC-09 | ExhaustedProxyName helper (replace 9 literals) | S | RV1-B |
| QC-08 | ButtonBuildContext record | M | RV1-B |
| QC-07 | Unified manifest leaf enumerator; rewrite the five walks | M | RV1-B, after QC-08/09 |
| QC-10/11/12 | .editorconfig + AnalysisLevel; SDK.Testing doc gate; NuGet lockfiles | S each | |
| QC-14/15 | Deploy-lock warning; fix/remove self-check.ps1 | S each | |
| QC-16/17/18 | CLAUDE.md corrections; version-claim reconciliation | S each | |
| QC-19/20/21/22 | DisabledModulesStore, converter, panel-ordering, IconResolver-teardown tests | S–M | |
| QC-13 | GitHub Actions CI (build + headless tests + format) | M | RV1-E, after MV-01 |
| — | Proxy-slot drift-guard unit test (ARCH-08 hardening) | S | Optional, cheap |
