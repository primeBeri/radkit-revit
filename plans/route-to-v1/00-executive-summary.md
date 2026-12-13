# RAD·kit — Route to V1 · Executive Summary

**Date:** 2026-07-02 · **Audited at commit:** `cd7a0a3` (plus the uncommitted TASK-036/037/057/058 work in the worktree — audited as-is, since it reflects the real current state)
**Method:** deep audit (eight parallel read-only sweeps: correctness, security, architecture, C#/.NET + dependencies, tests/DX/docs, multi-version/deployment, PyRevit intent, update mechanism). Every finding cited below was re-verified against the code before inclusion.
**Report series:**

| Report | Covers |
|---|---|
| [01 — PyRevit intent](01-pyrevit-intent.md) | Positioning gaps: author onramp, hooks, UI-service edges |
| [02 — Code quality & architecture](02-code-quality-and-architecture.md) | Confirmed bugs, security, architecture debt, C# 12/.NET 8, tests, DX, docs |
| [03 — Multi-version & deployment](03-multi-version-and-deployment.md) | Revit 2025+ support, install model, packaging, signing |
| [04 — Update mechanism](04-update-mechanism.md) | Core + module updates from GitHub / URLs / file servers |

---

## Overall verdict

RAD·kit is in **substantially better shape than a typical pre-1.0 codebase**. The C# is idiomatic and consistent (file-scoped namespaces throughout, records where appropriate, honest nullability, zero async hazards), the headless test suite is real (180 tests, zero skips), and the internal decision log (`.claude/rules/`) is unusually disciplined. The PyRevit-intent promise — "compiled C# with the pain points smoothed over" — is **already mostly delivered inside the running framework**: ribbon-from-config, themed icons, hot-reload, output window with clickable element links, dialogs, availability, per-button badges.

The distance to V1 is **not** primarily code quality. It is four structural gaps:

1. **Multi-version support doesn't exist and single-version assumptions actively clash.** Two Revit versions side-by-side would fight over one shadow-copy root, one config file, one disabled-modules list, one data directory. Compatibility fields (`min-revit-version`, `min-core-version`) are parsed and never enforced. The core has no version number at all (`1.0.0.0`).
2. **There is no distribution story.** The only install path is a developer post-build copy; the add-in is unsigned (modal trust prompt on every fresh install); there is no CI; even the headless test project cannot compile without a local Revit install.
3. **The updater is 0% built** — but the hard half (replace-files-under-a-loaded-module) is already solved by the shadow-copy + collectible-ALC machinery. The module updater is integration work, not invention. Core self-update is architecturally different and must be staged-apply-on-restart for V1.
4. **The author onramp is missing.** Everything a module author gets at runtime is good; getting to a first module means hand-copying a csproj with subtle ALC-sensitive settings, a manifest with three fields that must agree, and no template, no authoring guide, no published SDK package.

Two confirmed bugs in the current uncommitted work should be fixed before it merges (the lenient-enum integer branch always throws; the highlight map leaks proxy slots for command-less buttons) — details in report 02.

## Platform facts the plan is built on (verified 2026-07)

- **Revit 2025 and 2026 both run .NET 8.** The design spec's assumption that 2026 would need .NET 9 never happened. Supporting 2025+2026 therefore needs **one TFM and two API-reference sets**, not TFM multi-targeting.
- **Revit 2027 moves to .NET 10** and introduces an explicit add-in isolation model (`PublicAssemblies`, `ClientIdDependency`, `ContextNameDependency` in `.addin` manifests). The all-user Addins folder moves from `ProgramData` to `Program Files` (admin-only). Autodesk is also preview-testing a .NET 10 retrofit for Revit 2025/2026 because .NET 8 support ends **November 2026**.
- **Nice3point publishes per-year Revit API reference packages on NuGet** (`Nice3point.Revit.Api.RevitAPI` / `.RevitAPIUI` / `.AdWindows`, 2025/2026/2027 lines). Adopting them removes the local-Revit-install requirement for building and unlocks hosted CI.

## Proposed V1 definition

> A Revit user or BIM manager can **install RAD·kit for Revit 2025 or 2026 from a GitHub release** (signed, per-user, no admin rights), a developer can **create a working module from a template in under ten minutes**, and **both the core and installed modules can check for and apply updates** from GitHub releases or a file-server location.

Explicitly **out of V1** (deferred): the Module Store browsing UI, the `radkit` CLI, command palette/search, telemetry, declarative hooks (stretch — see below), script running of any kind.

## Route to V1 — proposed milestones

Ordered so each unblocks the next. IDs reference the recommendation register below; existing backlog items are cross-referenced rather than duplicated.

| # | Milestone | Contents (register IDs) | Gate it opens |
|---|---|---|---|
| **RV1-A** | **Hygiene & correctness sweep** | QC-01…QC-04 (confirmed bugs), QC-05/06 (security), QC-14 (deploy lock), QC-15 (self-check), QC-16…18 (docs), QC-10 (.editorconfig), QC-12 (lockfile), QC-19…22 (tests) | Clean base before structural work; fixes land while the touched files are fresh |
| **RV1-B** | **Ribbon-layer consolidation** | QC-07 (leaf-walk unification, includes the QC-03 slot-leak fix), QC-08 (build context), QC-09 (exhausted-name helper) | Stops the copy-drift before hooks/updater add more walks; shrinks the highest-churn file |
| **RV1-C** | **Versioning & compatibility gates** | MV-04 (Core version + SemVer helper), MV-05 (enforce min/max-revit), MV-06 (enforce min-core, = task-062) | Prerequisite for both multi-version and the updater |
| **RV1-D** | **Multi-Revit build & runtime** | MV-01 (NuGet API refs), MV-02 (R25/R26 build configurations + per-year deploy/addin), MV-03 (year-scope all runtime state), MV-08 (AdWindows guard, = task-038) | RAD·kit runs correctly on 2025 and 2026 side-by-side |
| **RV1-E** | **Release engineering** | MV-07 (code signing, = task-046), QC-13 (hosted CI — unlocked by MV-01), MV-09 (ApplicationPlugins bundle + PackageContents.xml), MV-10 (publish SDK + SDK.Testing to NuGet), QC-11 (SDK.Testing doc gate) | An installable, signed, CI-verified release artefact exists |
| **RV1-F** | **Updater v1** | UP-01 (source model decision), UP-02 (`IModuleSource` + GitHub/file-server sources), UP-03 (staged updates + apply-on-restart), UP-04 (notify-only slice first, = task-7), UP-05 (module in-session update), UP-06 (core staged self-update) | The V1 update goal, end to end |
| **RV1-G** | **Author onramp** | PY-01 (`dotnet new` template, = task-035/m06), PY-02 (shared module .props/SDK), PY-03 (authoring + packaging docs), PY-04 (settings helper), PY-05 (UI-service edges + sample refit) | The ten-minute first module; converts the runtime strengths into adoption |
| **RV1-H** | *(stretch)* **Declarative hooks** | PY-06 (= task-6/m08) | The last big "still feels like vanilla C#" leak; ship V1 without it if schedule demands |

Rationale for the order: A/B are cheap and de-risk everything after; C is a small pure-code milestone both D and F depend on; D before E because the bundle/installer layout depends on the per-year build output; F before G only in the sense that G's template should reference the released, published SDK — in practice **F and G can run in parallel**.

## Recommendation register

Full detail (evidence, fix sketches, acceptance-criteria material) lives in the numbered reports. Effort: S = hours, M = a day-ish, L = multi-day.

### V1 — fix/build before release

| ID | Recommendation | Report | Effort | Existing backlog ref |
|---|---|---|---|---|
| QC-01 | Fix lenient-enum integer branch (`Enum.IsDefined` on `long` always throws) | 02 | S | TASK-060/061 follow-up |
| QC-02 | Queue pending targets in DevReload/IconRefresh handlers (multi-module rebuild drops all but last) | 02 | M | — |
| QC-03 | Stop icon/highlight map builders reserving proxy slots for buttons that never build | 02 | M | TASK-058 follow-up |
| QC-04 | Dispose the embedded-resource stream in `ThemeManager.LoadThemeDictFromResource` | 02 | S | — |
| QC-05 | Path-validate manifest `id` (feeds shadow-copy directory; traversal guard missing) | 02 | S | — |
| QC-06 | Share one containment-check helper across both ALC load sites | 02 | S | — |
| QC-07 | Unify the 5+ manifest leaf-walks into one enumerator (subsumes QC-03) | 02 | M | — |
| QC-08 | Introduce `ButtonBuildContext` to end 6–10-param threading in RibbonBuilder | 02 | M | — |
| QC-09 | Single helper for the `_Exhausted_` composite name (duplicated 9×) | 02 | S | — |
| QC-10 | Add `.editorconfig` + analysis level (codify the already-consistent style) | 02 | S | — |
| QC-11 | XML-doc build gate on SDK.Testing (parity with SDK) | 02 | S | — |
| QC-12 | NuGet lockfiles (`RestorePackagesWithLockFile`) — beta parser on the critical path | 02 | S | — |
| QC-13 | Hosted CI (build + headless tests + format check) — unlocked by MV-01 | 02 | M | — |
| QC-14 | Deploy target: warn-and-continue when Revit locks the addin folder | 02 | S | — |
| QC-15 | Delete or repoint stale `tools/self-check.ps1` (can never pass) | 02 | S | — |
| QC-16 | Correct CLAUDE.md "SDK has no Revit API dep" claim | 02 | S | — |
| QC-17 | Refresh CLAUDE.md testing section (claims skips that no longer exist) | 02 | S | — |
| QC-18 | Reconcile 2025+/2026+ version claims (spec vs README) with the MV plan | 02 | S | — |
| QC-19 | Characterisation tests: `DisabledModulesStore` | 02 | S | TASK-043 adjacent |
| QC-20 | Direct converter tests: `GuidConverter`, `LenientEnumConverter` (would have caught QC-01) | 02 | S | — |
| QC-21 | Extract + test the panel-ordering comparator | 02 | M | — |
| QC-22 | IconResolver test teardown (static cache order-dependence) | 02 | S | — |
| MV-01 | Replace Revit HintPath refs with Nice3point.Revit.Api NuGet packages | 03 | M | — |
| MV-02 | Per-year build configurations (R25/R26) + per-year `.addin`/deploy | 03 | L | — |
| MV-03 | Year-scope shadow-copy root, config modules-dir, disabled store, data dirs | 03 | M | — |
| MV-04 | Real Core version (central `<Version>`) + SemVer compare helper | 03/04 | S | TASK-062 prereq |
| MV-05 | Enforce `min/max-revit-version` at load | 03 | S | — |
| MV-06 | Enforce `min-core-version` at load | 03 | S | task-062 |
| MV-07 | Authenticode-sign Core (kills the trust prompt; prerequisite for updater trust story) | 03 | M | task-046 |
| MV-08 | Version-guard the AdWindows reflection with graceful degrade | 03 | M | task-038 |
| MV-09 | ApplicationPlugins bundle (`PackageContents.xml`, per-user) as the release artefact | 03 | L | — |
| MV-10 | Publish `RadKit.Revit.SDK` (+ Testing) to NuGet, per-year versioned | 03 | M | — |
| UP-01 | Decide the source model: GitHub-releases-first, sidecars only for dumb file servers | 04 | S | — |
| UP-02 | `IModuleSource` + `GitHubReleasesSource` + `FileSystemSource` (UNC/local) | 04 | L | draft-1, m09 |
| UP-03 | Staging directory + startup reconciliation (failed unload → apply next session) | 04 | M | spec drift |
| UP-04 | Notify-only update check as the first shipped slice | 04 | M | task-7 |
| UP-05 | Module in-session update (download → stage → atomic swap → existing `ReloadModule`) | 04 | M | m09 |
| UP-06 | Core self-update: staged download, apply on next Revit start | 04 | M–L | — |
| PY-01 | `dotnet new radkit-module` template | 01 | M | task-035, m06 |
| PY-02 | Shared `RadKit.Module.props`/MSBuild SDK (kills the 25-line per-module paste) | 01 | S–M | — |
| PY-03 | Module authoring + packaging/distribution guide | 01 | S | — |
| PY-04 | Typed `GetSettings<T>`/`SaveSettings<T>` over the module data dir (HUML) | 01 | S–M | — |
| PY-05 | UI-service edges: command-link choose, file/folder pickers; refit samples off raw `TaskDialog` | 01 | S | — |
| PY-06 | *(stretch)* Declarative hooks (HUML-declared event handlers + Core dispatcher) | 01 | M–L | task-6, m08 |

### Post-V1 — deliberately deferred

| ID | Recommendation | Report | Why deferred |
|---|---|---|---|
| PV-01 | Module Store browsing UI + `radkit` CLI | 04 | User decision; updater (RV1-F) builds the layer it needs |
| PV-02 | Command palette / search; unified settings dialog | 01 | m10/m11 territory; UX polish after distribution works |
| PV-03 | SHA-256 sidecar integrity for file-server sources | 04 | Spec already defers; GitHub-first makes it less urgent |
| PV-04 | `RibbonBuilder` full decomposition (walker/factory/differ) | 02 | Do QC-07/08/09 in V1; reassess whether more is needed after |
| PV-05 | Global-state registry consolidation (3 idioms, ~7 stores) | 02 | Real but MED-risk; not user-visible |
| PV-06 | Loader ↔ Ribbon dependency-cycle inversion | 02 | Same |
| PV-07 | Source-generator for the 576 proxy-slot classes | 02 | Committed file works; add a drift-guard test instead (cheap) |
| PV-08 | xUnit v3 migration | 02 | No pressure; blocked on StaFact story |
| PV-09 | In-Revit coverage for theme toggle / icon hot-reload / highlights / output window | 02 | Valuable but L; manual checklist covers V1 |
| PV-10 | Integration-harness multi-year matrix (parameterise the pinned 2026) | 03 | Needs MV-02 first; single-year assertion fix is trivial and folded into MV-02 |
| PV-11 | Enterprise all-user deployment polish (ProgramData bundle guidance, config seeding) | 03 | Document the path in V1; productise post-V1 |
| PV-12 | .NET 10 / Revit 2027 target (new TFM + new isolation model assessment) | 03 | Track Autodesk's retrofit preview; decision point ~Q4 2026 |
| PV-13 | Custom exception hierarchy | 02 | "Considered, not worth doing" until a caller needs to branch on failure class |

## Not audited / known limits

- The in-Revit behaviour of ribbon, theming, and output UI was audited **by reading**, not by running Revit — the manual smoke checklist remains the verification for those paths.
- `tools/RadKit.Revit.IconHelper` received only a light pass (non-shipping dev tool).
- The `.codegraph/`, `backlog/archive`, and prior `plans/001–007` content were treated as context, not audit targets.
- Huml.Net was assessed from the repo's perspective only (pin, converters, documented churn) — no upstream repo review.
- Findings rejected in the June 2026 advisor round (`plans/README.md` § "Findings considered and rejected") were honoured and not re-audited.
