# pyRevit Feature Review — Parity Planning for RAD·kit

**Date:** 2026-06-13
**Status:** Planning input (not a commitment)
**Purpose:** Extract pyRevit's feature set into a matrix, summarise each feature, and
record where RAD·kit should pursue parity, a similar-but-different equivalent, or
deliberately diverge. Feeds short- and medium-term roadmap planning.

---

## 1. How to read this document

pyRevit is the canonical "rapid application development" framework for Revit. RAD·kit
takes direct inspiration from it but makes one foundational architectural choice that
changes the parity conversation throughout:

> **pyRevit is an interpreted-script platform. RAD·kit is a compiled-module platform.**

pyRevit's central magic is that a *folder* is a button and a *`script.py`* is a command —
no compilation, no Visual Studio, edit-and-rerun. RAD·kit instead loads compiled .NET
assemblies (`IRadKitModule`) isolated in collectible `AssemblyLoadContext`s, driven by a
`module.huml` manifest. This gives RAD·kit advantages pyRevit lacks (true type safety,
real hot-*unload*, full .NET tooling) but means several pyRevit features are either
**not applicable**, or require a **conscious, separate sub-project** to replicate
(notably a scripting runtime).

Because of this, the matrix uses **parity intent**, not just "do/don't have it":

| Intent | Meaning |
|--------|---------|
| **Parity** | Replicate the capability; users expect it from any pyRevit-class tool. |
| **Analogue** | Achieve the *outcome* via RAD·kit's compiled model, not a literal copy. |
| **Diverge** | Deliberately do it differently / better than pyRevit. |
| **Skip** | Out of scope given RAD·kit's paradigm or non-goals. |

**Current status legend:**
✅ Present · 🟡 Partial · 📋 Spec'd (designed, not built) · ❌ Absent

**Horizon:** **S** = short-term (0–3 mo) · **M** = medium-term (3–9 mo) · **L** = long/backlog · **—** = n/a

---

## 2. Feature Matrix

### A. Authoring & command model

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| A1 | Folder-as-button authoring (zero compile) | ❌ (compiled modules + HUML) | Diverge | — | Core paradigm choice; see §1. |
| A2 | Push button | ✅ `ButtonType.Push` | Parity | done | |
| A3 | Pulldown button | ✅ `ButtonType.Pulldown` | Parity | done | |
| A4 | Split button / split-push button | ❌ | Parity | M | Pure ribbon-config + builder work. |
| A5 | Stack (stack2/stack3 of small buttons) | ❌ | Parity | M | `RibbonPanel.AddStackedItems`. |
| A6 | Smart button (runtime self-init/icon) | ❌ | Analogue | M | Module already runs code at load; expose a hook. |
| A7 | No-button command (search-only) | ❌ | Parity | L | Depends on a Search tool (F2). |
| A8 | Panel-config (slideout) button | ❌ | Parity | M | Bottom-corner panel dialog launcher. |
| A9 | Link/invoke button (call command in other assembly) | ❌ | Analogue | L | Modules already share the SDK; lower need. |
| A10 | URL button | ✅ `ResourceLink` | Parity | done | RAD·kit ships this as no-code already. |
| A11 | Content button (load `.rfa`/content) | ❌ | Parity | L | Useful for content libraries. |
| A12 | Tab / panel hierarchy | ✅ ribbon config | Parity | done | HUML-declared vs folder-derived. |
| A13 | Separators | ✅ `Separator` | Parity | done | |
| A14 | Slideout panels | ❌ | Parity | M | Pairs with A8. |
| A15 | Rich bundle metadata (authors, min/max ver, etc.) | 🟡 `ModuleManifest` | Parity | S | Have core fields; add help/url/highlight. |
| A16 | Per-command **context/availability** (selection, view type, zero-doc) | ❌ | Parity | S | `IExternalCommandAvailability` is high-value, low-cost. |
| A17 | Tooltips (text) | ✅ | Parity | done | |
| A18 | Extended tooltip media (image/video, wiki/help link) | 🟡 text only | Analogue | M | Add `help-url`, tooltip image fields. |

### B. Scripting & runtime

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| B1 | Multi-language scripts (IronPython, CPython, C#, VB, Dynamo, Grasshopper) | ❌ | Skip / opt-in | L | Biggest divergence. A C#-scripting (Roslyn) runtime is the realistic analogue if pursued. |
| B2 | Per-command engine selection | ❌ | Skip | — | Only relevant if B1 happens. |
| B3 | CPython for numpy/scipy etc. | ❌ | Skip | — | Compiled .NET modules use NuGet instead. |
| B4 | Edit-and-rerun live iteration | 🟡 via hot-reload | Analogue | S | Dev-mode watcher already reloads compiled modules. |
| B5 | **Output window** (HTML/WPF console, progress, charts, clickable element IDs, markdown) | ❌ | Parity | M | High user value; pairs with log viewer. |
| B6 | Hot reload without Revit restart | ✅ ALC + reload button + dev watcher | Diverge (better) | done | RAD·kit does true unload/reload; pyRevit reloads the whole engine. |
| B7 | Startup/bundle caching for fast load | 🟡 shadow-copy only | Parity | M | Add manifest cache to cut cold-start cost. |
| B8 | Command error handling + traceback surface | 🟡 wrapper → TaskDialog + log | Parity | S | Route errors into Output window once B5 lands. |
| B9 | Per-run telemetry/usage capture | ❌ | Analogue | L | See E3. |

### C. Extensions & distribution

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| C1 | Extension system (modular packaging) | 🟡 module system | Analogue | done | Modules ≈ extensions. |
| C2 | Enable/disable per user | ✅ `DisabledModulesStore` + mgmt dialog | Parity | done | |
| C3 | Third-party install/update **UI** (marketplace) | 📋 Module Store (spec'd) | Parity | M | Designed in spec §"Module Store"; not built. |
| C4 | Extension catalog / lookup sources | 📋 `IModuleSource` | Parity | M | Abstraction designed; needs impl. |
| C5 | Git-based extension pull/update | ❌ (HUML+ZIP model) | Diverge | — | RAD·kit chose ZIP sidecars over git. |
| C6 | Auto-update of framework + extensions | 📋 updater (spec'd) | Parity | M | Part of Store work. |
| C7 | Library (`.lib`) shared-code extensions | 🟡 shared assemblies | Analogue | L | Formalise a shared-lib convention. |

### D. CLI & deployment

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| D1 | Management CLI (`pyrevit …`) | 🟡 IconHelper CLI only | Parity | M | A `radkit` CLI for install/deploy/diagnostics. |
| D2 | Clones / side-by-side versions | ❌ | Skip | — | pyRevit-git-specific; less relevant to ZIP model. |
| D3 | Attach/detach to Revit versions & engines | ❌ (per-version `.addin`) | Diverge | — | Handled by multi-target builds + manifests. |
| D4 | Headless `run` (script via CLI/CI) | ❌ | Analogue | L | Possible automation hook; low near-term need. |
| D5 | Config seeding / managed deployment | ❌ | Parity | M | Enterprise rollout: seed `config.huml`, pin store URL. |
| D6 | `env`/diagnostics dump | 🟡 logs + About | Parity | S | A "copy diagnostics" action aids support. |

### E. Events, integration & services

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| E1 | **Hooks** (declarative event handlers: doc-opened, doc-synced, view-activated, etc.) | 🟡 manual per-module + `EventTracker` | Parity | S | High value. Declarative hook registration in HUML + dispatcher. |
| E2 | Routes / HTTP REST API inside Revit (Flask-like) | ❌ | Analogue | L | Powerful but niche; revisit after core matures. |
| E3 | Telemetry server (usage DB) | ❌ | Analogue | L | Could ride on the logging pipeline. |
| E4 | Public developer API/SDK libraries | ✅ `RadKit.Revit.SDK` | Diverge (better) | done | Typed .NET contract vs pyRevit's Python libs. |

### F. UI / UX & framework polish

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| F1 | Settings/config dialog (rich UI) | 🟡 `config.huml` + module mgmt dialog | Parity | M | A unified settings window. |
| F2 | Search / command palette (fuzzy) | ❌ | Parity | M | Enables A7; strong UX win. |
| F3 | Per-command keyboard shortcuts | ❌ | Parity | L | Revit-API constrained; investigate. |
| F4 | Tab/panel coloring & styling | ❌ | Diverge | L | Low priority. |
| F5 | Dark/light theme (icons + WPF) | ✅ `ThemeManager`, themed icons, `RadKitTheme` | Diverge (better) | done | Already a RAD·kit strength. |
| F6 | Unique command IDs + "show source"/debug | 🟡 GUID identity | Parity | L | Add a dev "reveal module/command" affordance. |
| F7 | Update/notification toasts | ❌ | Parity | M | Tie to Store + error summary. |
| F8 | Dockable log/output viewer | 📋 (spec'd) | Parity | M | Designed; pairs with B5/B8. |

### G. Shipped tooling (content, not framework)

| # | pyRevit feature | RAD·kit status | Intent | Horizon | Notes |
|---|-----------------|----------------|--------|---------|-------|
| G1 | Large built-in tool library (match-graphics, keynote mgr, sheet tools, etc.) | ❌ (Alpha/Beta samples only) | Analogue | ongoing | Grow as first-party modules over time. |
| G2 | Icon generation pipeline | ✅ IconHelper (Material Symbols → PNG) | Diverge (better) | done | pyRevit hand-draws; RAD·kit generates themed sets. |

---

## 3. Feature summaries

Short prose on each capability, why pyRevit has it, and the RAD·kit angle.

### A. Authoring & command model

- **A1 — Folder-as-button authoring.** In pyRevit a directory named `Foo.pushbutton`
  containing `script.py` *becomes* a ribbon button. No build step. This is the platform's
  signature low-friction property. RAD·kit deliberately diverges: a module is a compiled
  assembly described by `module.huml`. We trade authoring friction for type-safety, debugging,
  and real isolation. The "rapid" promise is met instead through hot-reload (B6) and (future)
  templates/scaffolding.
- **A2/A3 — Push & pulldown buttons.** Core ribbon primitives. RAD·kit has both via
  `ButtonType.Push`/`Pulldown`. Parity achieved.
- **A4 — Split / split-push buttons.** A primary action plus a dropdown of related actions.
  Pure ribbon-builder work in RAD·kit (`SplitButtonData`); no runtime model change. Medium.
- **A5 — Stack.** 2–3 small buttons stacked vertically to save panel width
  (`RibbonPanel.AddStackedItems`). Common in dense toolbars. Medium.
- **A6 — Smart button.** A button that runs init code at load to decide its icon/visibility/
  behaviour. RAD·kit modules already execute on load, so the analogue is exposing a
  per-button "configure" callback in the module contract. Medium.
- **A7 — No-button command.** A command with no ribbon presence, runnable only from the Search
  tool. Depends on F2 (search). Low until search exists.
- **A8 / A14 — Panel-config button & slideout.** The little corner arrow that opens panel
  settings, and the expandable slideout area of a panel. Both are AdWindows/ribbon features
  RAD·kit can add to the builder. Medium.
- **A9 — Link/invoke button.** Run an `IExternalCommand` that lives in another assembly. In
  pyRevit this bridges to compiled add-ins; RAD·kit modules already share the SDK and can
  reference each other more directly, lowering the need. Low.
- **A10 — URL button.** Open a web link with no code. RAD·kit ships this today as
  `ResourceLink` (Core handles the click via `Process.Start`) — already a no-code feature,
  matching pyRevit's intent.
- **A11 — Content button.** One-click load of a bundled Revit family/content file. Handy for
  office content libraries delivered as modules. Low.
- **A12/A13 — Tab/panel hierarchy & separators.** pyRevit derives these from folder nesting;
  RAD·kit declares them in HUML. Both present.
- **A15 — Rich bundle metadata.** pyRevit bundles carry authors, min/max Revit, help links,
  highlight/new badges, etc. RAD·kit's `ModuleManifest` already has identity, version,
  author, discipline and min/max-revit; the short-term gap is per-button help/URL and
  "new/highlight" affordances. Short.
- **A16 — Command context / availability.** pyRevit lets a command declare when it's enabled
  (a selection exists, active view is a sheet, no document open / "zero-doc"). This maps
  cleanly to Revit's `IExternalCommandAvailability`. Low effort, high polish — recommended
  short-term.
- **A17/A18 — Tooltips & tooltip media.** Text tooltips are done. pyRevit also supports tooltip
  images/short videos and a wiki/help URL per command. Adding `help-url` + a tooltip image
  field is a medium, incremental polish item.

### B. Scripting & runtime

- **B1 — Multi-language scripting.** pyRevit runs IronPython, CPython, C#, VB.NET, plus Dynamo
  and Grasshopper bridges, each command picking an engine. This is the single largest
  divergence from RAD·kit. Replicating literal Python scripting is **out of scope** for the
  compiled-module model. If "write a command without a full project" becomes a real user
  demand, the realistic analogue is a **Roslyn-based C# scripting runtime** (compile a
  `.csx`/snippet into a transient module) — a deliberate, self-contained sub-project, not a
  near-term goal.
- **B2/B3 — Engine selection & CPython libraries.** Only meaningful if B1 is pursued. RAD·kit's
  equivalent of "use numpy" is "reference a NuGet package in the module project."
- **B4 — Live iteration.** pyRevit's edit-save-rerun loop. RAD·kit's analogue exists today:
  the dev-mode file watcher reloads a recompiled module without restarting Revit. Worth
  documenting/streamlining (e.g. a one-key "rebuild+reload") — short.
- **B5 — Output window.** pyRevit's HTML output console is a major feature: print/log stream,
  progress bars, charts/tables, **clickable element IDs** that select/zoom in Revit, and
  markdown. RAD·kit has logging but no interactive output surface. High user value; medium,
  and naturally pairs with the dockable viewer (F8) and error surfacing (B8).
- **B6 — Hot reload.** RAD·kit is *stronger* here: collectible ALCs give true module
  unload/reload (shadow-copy, dispose, GC, rebuild ribbon), where pyRevit effectively reloads
  the whole engine. Keep as a headline differentiator.
- **B7 — Startup caching.** pyRevit caches parsed bundles for fast Revit startup. RAD·kit only
  shadow-copies today; a parsed-manifest cache would cut cold-start as module count grows.
  Medium.
- **B8 — Error/traceback surfacing.** Today commands are wrapped and errors go to a TaskDialog
  + log. Once B5 lands, route tracebacks into the Output window with context. Short/medium.
- **B9 — Per-run telemetry.** Capturing which command ran, by whom, success/failure. See E3.

### C. Extensions & distribution

- **C1 — Extension system.** pyRevit packages tools as `.extension` folders. RAD·kit's modules
  are the analogue and already provide stronger isolation. Done in spirit.
- **C2 — Enable/disable.** Both let users toggle tools. RAD·kit has `DisabledModulesStore` and
  the Module Management dialog. Done.
- **C3/C4/C6 — Marketplace, catalog sources, auto-update.** pyRevit installs/updates
  third-party extensions through its UI and CLI. RAD·kit has these **designed** (the Module
  Store, `IModuleSource`, the download→unload→replace→reload updater) but **not built**. This
  is the biggest spec'd-but-missing area and a strong medium-term theme.
- **C5 — Git-based distribution.** pyRevit leans on git for clone/pull. RAD·kit chose
  HUML+ZIP sidecars hosted on any file server/SharePoint — a conscious divergence; not a gap.
- **C7 — Shared library extensions.** pyRevit's `.lib` extensions share Python code across
  bundles. RAD·kit can share via referenced assemblies; formalising a "shared lib module"
  convention is a low-priority nicety.

### D. CLI & deployment

- **D1 — Management CLI.** `pyrevit.exe` manages installs, attachments, config, caches and
  diagnostics. RAD·kit only has the IconHelper CLI today. A `radkit` CLI (scaffold a module,
  package a ZIP, validate a manifest, deploy, dump diagnostics) would aid both authors and IT.
  Medium.
- **D2/D3 — Clones & attach/detach.** pyRevit supports multiple side-by-side clones each
  attached to chosen Revit versions/engines. RAD·kit instead multi-targets and deploys
  per-version `.addin` manifests — a different, simpler model. Skip as literal features.
- **D4 — Headless run.** Running a script from CLI/CI without opening the UI. Niche for RAD·kit
  now; revisit if automation demand appears.
- **D5 — Managed deployment / config seeding.** Enterprises need to pin the store URL, default
  modules and settings at rollout. RAD·kit should support seeding `config.huml`. Medium.
- **D6 — Diagnostics dump.** A "copy environment/diagnostics" affordance (versions, loaded
  modules, paths, last errors) speeds support. Short — cheap and useful.

### E. Events, integration & services

- **E1 — Hooks.** pyRevit's most-loved automation feature: drop a file named for an event
  (`doc-opened`, `doc-synced`/saved, `view-activated`, `app-startup`, etc.) and it runs on that
  Revit event — no manual subscription plumbing. RAD·kit modules subscribe manually today
  (with `EventTracker` to ensure clean unsubscribe on unload). A **declarative hook system** —
  modules register handlers for named events via the SDK/HUML and a Core dispatcher fans Revit
  events out to them — would be high value and fits the architecture. Recommended short-term.
- **E2 — Routes / HTTP API.** pyRevit can run a Flask-like REST server *inside* Revit so
  external tools drive Revit over HTTP. Powerful for integrations but niche; defer until the
  core platform is mature. Long.
- **E3 — Telemetry server.** Central usage logging (which tools, how often, errors) for teams.
  RAD·kit could layer this on the existing structured-logging pipeline. Long.
- **E4 — Developer API.** pyRevit exposes Python libraries; RAD·kit's `RadKit.Revit.SDK` is a
  typed .NET contract — arguably a cleaner, stronger story. Done/diverge.

### F. UI / UX & framework polish

- **F1 — Settings dialog.** pyRevit's settings UI centralises engine, update, telemetry and
  extension options. RAD·kit edits `config.huml` and has the module-management dialog; a
  unified settings window is a medium-term consolidation.
- **F2 — Search / command palette.** Fuzzy "find any command and run it" — also the delivery
  vehicle for no-button commands (A7). Strong UX win; medium.
- **F3 — Keyboard shortcuts.** Per-command hotkeys. Constrained by the Revit API; investigate
  feasibility. Long.
- **F4 — Tab/panel coloring.** Cosmetic theming of ribbon areas. Low priority.
- **F5 — Dark/light theme.** Already a RAD·kit strength: `ThemeManager` swaps themed icon sets
  on `UIThemeManager.ThemeChanged` and `RadKitTheme` styles WPF dialogs. Diverge/better.
- **F6 — Unique IDs & "show source".** pyRevit can reveal a command's source/extension for
  debugging. RAD·kit has GUID identity; a dev affordance to reveal the owning module/command
  path would help authors. Long.
- **F7 — Update/notification toasts.** Non-blocking prompts for available updates or post-startup
  "N modules loaded, M failed." Ties into the Store and error summary. Medium.
- **F8 — Dockable log/output viewer.** pyRevit's output console doubles as a results surface.
  RAD·kit's spec already designs a dockable WPF log viewer (filter by module/command/severity,
  export); building it — alongside B5 — is a medium-term centerpiece.

### G. Shipped tooling

- **G1 — Built-in tool library.** pyRevit ships hundreds of ready tools; that breadth *is* much
  of its adoption. RAD·kit currently has only Alpha/Beta sample modules. First-party modules
  (per discipline) should grow steadily — an ongoing content track distinct from framework work.
- **G2 — Icon pipeline.** RAD·kit's build-time Material-Symbols→themed-PNG generator is more
  systematic than pyRevit's hand-authored icons. Keep as a differentiator.

---

## 4. Roadmap rollup (recommendation)

A suggested grouping derived from the matrix. Sequenced so each tranche delivers visible value
and unblocks the next.

### Short-term (0–3 months) — cheap wins & high-value gaps
- **A16** Command context/availability (selection / view-type / zero-doc) — biggest polish-per-effort.
- **E1** Declarative hooks system — pyRevit's signature automation feature; architecturally a good fit.
- **A15** Round out manifest metadata (per-button help/url, new/highlight badges).
- **B4** Streamline the rebuild+reload dev loop (document + one-key reload).
- **D6** Diagnostics-dump action for support.

### Medium-term (3–9 months) — the "ecosystem" tranche
- **C3/C4/C6** Build the Module Store + `IModuleSource` + auto-updater (already spec'd).
- **B5 + F8 + B8** Output window / dockable viewer / error surfacing as one workstream.
- **A4/A5/A8/A14** Ribbon richness: split, stack, panel-config, slideout.
- **F2** Search / command palette (then **A7** no-button commands).
- **F1/F7** Unified settings dialog + update/notification toasts.
- **D1/D5** `radkit` management CLI + managed deployment / config seeding.
- **B7** Manifest/startup caching.

### Long-term / backlog
- **B1** (Roslyn C# scripting runtime — only if "no-project commands" becomes a real demand), **E2** routes/HTTP API, **E3** telemetry server, **F3** keyboard shortcuts, **A9/A11** link & content buttons, **C7** shared-lib convention, **G1** ongoing first-party tool library.

### Conscious divergences (not gaps)
- Compiled modules vs interpreted scripts (A1/B1) · HUML+ZIP vs git distribution (C5) ·
  multi-target builds vs clones/attach (D2/D3) · typed .NET SDK vs Python libs (E4) ·
  generated themed icons (G2). RAD·kit already **leads** pyRevit on true hot-unload (B6) and
  theming (F5).

---

## 5. Sources

- pyRevit repository — <https://github.com/pyrevitlabs/pyRevit>
- pyRevit documentation — <https://docs.pyrevitlabs.io/>
- Extensions & bundle types — <https://pyrevit.readthedocs.io/en/latest/creatingexts.html>
- DeepWiki: Extension System / User Guide — <https://deepwiki.com/pyrevitlabs/pyRevit>
- Hooks reference — <https://docs.pyrevitlabs.io/reference/pyrevit/loader/hooks/>
- Routes (HTTP API) reference — <https://docs.pyrevitlabs.io/reference/pyrevit/routes/>
- Telemetry module — <https://github.com/pyrevitlabs/pyRevit/blob/master/pyrevitlib/pyrevit/telemetry/__init__.py>
- pyRevit Routes overview — <https://compaec.github.io/news/2020/04/30/pyRevitRoutes.html>
- RAD·kit design spec — `docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`
</content>
</invoke>
