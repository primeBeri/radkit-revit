# Report 01 — PyRevit Intent: the "smoothed pain points" audit

**Series:** Route to V1 · [Executive summary](00-executive-summary.md)
**Yardstick:** RAD·kit should sit between vanilla Revit C# add-in development and pyRevit's scripted approach — the advantages of compiled C# with the pain points smoothed over. Feature parity is not the goal; the intent is.

---

## 1. Where the promise already holds (the baseline, with evidence)

Fresh-eyes verdict first: **the runtime half of the promise is delivered.** Measured against the standard vanilla-C# pain-point list:

| Vanilla pain point | RAD·kit today | Evidence |
|---|---|---|
| Per-command boilerplate (`IExternalCommand` + transaction ceremony) | Absorbed by `RadKitCommandBase`: `Output`, `Log`, `Services`, `Context` pre-wired and null-object-safe; `RunTransaction` helper | `src/RadKit.Revit.SDK/RadKitCommandBase.cs` |
| Hand-authored `.addin` per tool | Gone — one Core `RadKit.addin`; modules are folder-discovered DLLs | `src/RadKit.Revit.Core/RadKit.addin` |
| Ribbon setup code | HUML-declared: push/pulldown/split/stack/slideout, separators, availability, help-url, per-button highlight badges | `src/modules/AlphaModule/module.huml` |
| Icon management | Themed build-time pipeline + runtime cache + dev-mode PNG hot-refresh | `Icons/IconResolver.cs`, `IconRefreshHandler.cs` |
| Restart Revit per iteration | Collectible-ALC hot-reload + dev-mode watcher (DLL and icon pipelines) | `Loader/ModuleLoader.cs`, `DeveloperModeWatcher.cs` |
| No output/log surface | Output window v2 (master/detail history, clickable element links) + Log pane | `UI/OutputTabView.cs`, `Output/` |
| Hand-rolled input dialogs | `IRadKitUiService`: SelectFromList (+ typed Views/Sheets/Levels), Alert/Confirm, AskFor*, progress | `SDK/Ui/IRadKitUiService.cs` |
| Event-subscription leaks | `EventTracker` guarantees unsubscribe on unload | `SDK/EventTracker.cs` |
| Untestable command logic | Functional-core pattern + `SDK.Testing` fakes + two-tier suites | `docs/conventions/command-authoring.md` |

Two of these — true hot-*unload* and the themed icon pipeline — are genuinely **ahead of pyRevit**, not just parity.

**The June 2026 parity review is now materially stale** and should be re-baselined rather than trusted: it lists split buttons (A4), stacks (A5), slideout (A8/A14), availability (A16), help-url (A18), the output window (B5) and error surfacing (B8) as absent or spec'd — all have shipped since.

## 2. Where the promise leaks

The gap is concentrated **before** a developer reaches that runtime: the 0-to-1 experience, and one remaining runtime ceremony (events).

### PY-01 · Ship the module template (V1 — the single highest-leverage item)

There is no `dotnet new` template or scaffold anywhere in the repo. A first module today means hand-assembling four coupled artefacts from the samples: a csproj with ALC-sensitive subtleties (`Private=false` Revit refs, the `DeployModule` target), a `module.huml` whose `guid`/`assembly`/`entry-type` must agree with the DLL and FQN exactly, an `IRadKitModule` entry class, and an `icons/` folder. "Copy AlphaModule and rename five things consistently" is precisely the error-prone coupling the framework exists to remove — and it is the moment a prospective adopter decides whether RAD·kit beats copy-pasting their own `IExternalApplication`. Backlog m06/task-035 already spec this; it is unbuilt.

**Recommendation:** `dotnet new radkit-module` (fresh GUID, matched assembly/entry-type/namespace tokens, one sample `RadKitCommandBase` command with a functional-core test, icons folder, README). Effort M. Depends on PY-02 and ideally MV-10 (published SDK package) so the template works outside this repo.

### PY-02 · Shared module MSBuild props (V1)

`AlphaModule.csproj` and `BetaModule.csproj` carry a byte-identical ~25-line block (Revit HintPath refs with `Private=false`, `DeployModule` target, MSB3277 suppression). Every module author re-pastes framework plumbing that silently breaks deploy or ALC isolation if mis-copied.

**Recommendation:** extract to `RadKit.Module.props`/`.targets` (or a full MSBuild SDK later); a module csproj becomes a handful of lines. Do it before the template so the template emits the import. Effort S–M.

### PY-03 · Authoring & distribution docs (V1)

The docs list optimises the *testing* story (genuinely strong) but there is no "create your first module" and no "hand it to a colleague" guide — `command-authoring.md` starts mid-journey with a module assumed to exist. Docs are the cheapest way to make the smoothing visible before PY-01 lands.

**Recommendation:** `docs/conventions/module-authoring.md` (module anatomy, the manifest↔assembly coupling, icons, deploy) + a short distribution note (today: copy folder to `%APPDATA%\RadKit\Revit\{year}\Modules`; later: updater). Effort S.

### PY-04 · Typed settings helper (V1, small)

`IRadKitServiceProvider.GetDataDirectory()` returns a raw path and stops. Persisting last-used values — a routine need — means every author hand-rolls file I/O + a serializer, re-introducing the boilerplate the SDK removes. The HUML stack already in Core makes this disproportionately cheap.

**Recommendation:** `GetSettings<T>()` / `SaveSettings<T>(T)` round-tripping a POCO to `{dataDir}/settings.huml`. Effort S–M. (pyRevit ships a user-config API; this is the compiled analogue.)

### PY-05 · UI-service edges + fix the samples (V1, small)

Both samples bypass the service the SDK sells: `HelloCommand` and `BetaCommand` call raw `TaskDialog.Show` (`AlphaModule.cs:55`, `BetaModule.cs:64`) — newcomers copy exactly this. And `IRadKitUiService` stops short of the two dialogs Revit developers hand-roll most: a command-link chooser and file/folder pickers.

**Recommendation:** refit the samples to `Services?.GetService<IRadKitUiService>()`; add `Choose(...)` (command links), `PickFile`/`PickFolder`. A toast/notification API can wait for the updater (which needs one anyway — see report 04). Effort S.

### PY-06 · Declarative hooks (stretch V1 / early post-V1)

Event handling is the last place module code still reads like vanilla ceremony: dual `UIApplication`/`UIControlledApplication` type-switch (a footgun documented in the SDK's own XML docs), manual `+=`, manual `EventTracker` registration, manual `UnsubscribeAll` (`AlphaModule.cs:23-46`). pyRevit's hooks are its most-loved automation feature; backlog task-6/m08 already specs the analogue.

**Recommendation:** design spike first (handler exposure: interface vs attribute vs named convention; first event set: doc-opened/closed, view-activated; per-hook error isolation; hot-reload safety), then build. Effort M–L, MED risk (dispatcher must never crash Revit). Ship V1 without it if schedule demands — but it is the feature that makes the positioning statement *obviously true* in a demo.

## 3. Deliberately not proposed

- **Script running / Roslyn `.csx`** — out of scope per the maintainer; the compiled model is the point.
- **Folder-as-button authoring** — the template (PY-01) is the compiled world's answer.
- **Store UI / CLI now** — deferred by explicit decision; report 04 builds the layer beneath them.

## 4. Suggested backlog conversion

| Register ID | Suggested task title | Milestone | Effort |
|---|---|---|---|
| PY-02 | Extract shared RadKit.Module.props consumed by both sample modules | RV1-G | S–M |
| PY-01 | `dotnet new radkit-module` template (uses PY-02, published SDK) | RV1-G (= m06) | M |
| PY-03 | Module authoring + distribution guides; link from README | RV1-G | S |
| PY-04 | `GetSettings<T>`/`SaveSettings<T>` on `IRadKitServiceProvider` | RV1-G | S–M |
| PY-05 | UI-service `Choose`/`PickFile`/`PickFolder` + refit samples off raw TaskDialog | RV1-G | S |
| PY-06 | Declarative hooks design spike → implementation | RV1-H (= m08) | M–L |
