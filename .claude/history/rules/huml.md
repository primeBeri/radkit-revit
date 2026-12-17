# History: .claude/rules/huml.md

Covers `.claude/rules/huml.md` (HUML syntax + `.huml` authoring) and the file split out of it,
`.claude/rules/huml-schema.md` (C# schema failure modes and converters). Before 2026-11 both lived in
one 471-line `huml.md`; the narrative below was moved out of it near-verbatim.

## Split · `huml.md` split into authoring rule + C# schema rule
- **Date / task:** 2026-11 · rules-plus-history harness adoption
- **Rule now:** `huml.md` (`**/*.huml`) = syntax, pitfall checklist, `module.huml`/`config.huml`
  authoring gotchas. `huml-schema.md` (POCOs, `Loader/*Huml*`/converters, config/sidecar parsers) =
  failure-mode decision rule, lenient converter rules, actionable error messages.
- **Why:** the C# failure-mode rule only matters when editing schema/loader code, and the syntax only
  when editing `.huml`; one file loaded ~29 KB in both cases.
- **Evidence:** —
- **Rejected:** keeping the field-by-field schema tables (derivable from `ModuleManifest.cs` and
  `Config/*.cs` doc comments, which record each field's failure mode since TASK-060/061); keeping the
  Huml.Net version history in a rule (it is history; the current pin is in `Directory.Packages.props`
  and the `huml-dotnet` skill covers the API). Dropped from the rule: the `PulldownItem`/`ButtonConfig`
  field listings and the long ribbon example (derivable from the POCOs and `src/modules/*/module.huml`).
- **Superseded entries:** —

## Original top-level scalar table (removed as derivable)
- **Date / task:** pre-2026-11
- **Rule now:** property doc comments in `src/RadKit.Revit.SDK/ModuleManifest.cs`; gotchas in `huml.md`.
- **Why:** kept here for reference. The table read:
  - `guid` → `Guid`, quoted string, required, never changes.
  - `id` → `Id`, kebab-case dot-separated label. Family `"{author}.{family}.{submodule}"` e.g.
    `"pyrevit.tools.project"`; standalone `"{author}.{module}"` e.g. `"acme.roomsync"`. Must be a
    plain name — it names the shadow-copy directory; hard-fail via `Validate()` (TASK-067).
  - `name`, `description`, `author` strings; `version` SemVer string; `discipline` optional string.
  - `status` enum `development`/`beta`/`production`; advisory; unrecognised → warning + `development`
    (TASK-061).
  - `min-core-version` string e.g. `"0.9.0"` (short forms like `"1.0"` and prerelease tags accepted).
    Enforced at load since TASK-062: unsatisfied → `Error` naming both versions; malformed → `Error`
    naming the value ("a compatibility gate that can't be read must not be silently ignored").
  - `min-revit-version` int year, enforced since TASK-079; omit (0) for no bound.
    `max-revit-version` int?, enforced since TASK-079.
  - `assembly` DLL filename matching root namespace (`PyRevit.Modules.Tools.Project.dll`,
    `Acme.Modules.RoomSync.dll`); `entry-type` FQ entry class
    (`PyRevit.Modules.Tools.Project.ProjectModuleEntry`, `Acme.Modules.RoomSync.RoomSyncModuleEntry`).
  - `highlight` enum? module-level badge default `none`/`new`/`updated` (renamed from
    `update-available` in RV1-B, TASK-099; old value soft-fails per TASK-060). Overridable per button
    (TASK-058).
  - `log-level` enum? `verbose`/`debug`/`information`/`warning`/`error`/`fatal`; omitted = inherit the
    global level derived from `CoreConfig.DeveloperMode`; unrecognised → absent (TASK-061).
- **Evidence:** `ModuleManifestDeserializationTests`, `ModuleManifestValidationTests`.
- **Rejected:** —
- **Superseded entries:** —

## Ribbon button types · `split-button`, `stack`, `slideout`
- **Date / task:** TASK-5
- **Rule now:** `huml.md` › Ribbon.
- **Why:** `split-button` = primary push + dropdown, children share the `PulldownItem` shape, face syncs
  to the last-clicked item. `stack` = column of 2 or 3 small (16px) buttons; children are full
  `ButtonConfig` (push/resource-link/pulldown/split); any other count → stack skipped with a warning.
  `slideout` = marker, not a button; everything after it lands in the panel's slideout (behind the
  bottom-corner arrow); at most one per panel. Extra fields at the time: `tooltip-long` (extended
  balloon tooltip), `help-url`, `availability`, `highlight`, `items`, `stacked`.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Ribbon names · unique within a panel, fatally
- **Date / task:** TASK-103
- **Rule now:** `huml.md` › Ribbon (unique `name:` per panel).
- **Why:** all names in one panel share a single keyspace — top-level buttons, `stacked` children
  (including a stacked pulldown's `items`) and dropdown `items` all map to proxy slots keyed
  `(module, panel-name, name)`; the tab is not part of the key. A duplicate was silently deduped onto
  one slot (cross-wiring two buttons to whichever command registered last) and crashed stack builds
  with Revit's "The name already exists". Since TASK-103 `ModuleManifest.Validate()` rejects
  duplicates and the module lands in `Error` with a message naming the duplicate and the panel.
  Markers (`separator`/`slideout`) and blank names are exempt.
- **Evidence:** `ModuleManifest.AddDuplicateRibbonNameErrors`; `ModuleManifestValidationTests`.
- **Rejected:** soft dedupe (the pre-TASK-103 behaviour).
- **Superseded entries:** —

## Hot-reload of composites
- **Date / task:** TASK-098, TASK-102, TASK-104
- **Rule now:** `huml.md` › Hot-reload limits; detail in `.claude/rules/ribbon.md`.
- **Why:** composites are diffable — adding/removing a whole `stack`/`pulldown`/`split-button`
  hides/restores its live items, and content changes inside a surviving composite are reconciled
  (stale items hidden; removed-then-re-added names restored; new dropdown items built into the live
  face, appended at the end). Genuinely new buttons added in-session render (forced AW re-layout,
  TASK-104) but append at the panel end — on a panel with a `slideout`, the end is the slideout, so the
  new button lands there (logged explicitly); declared position applies after restart. Restart-only:
  new children inside an existing `stack` (Revit's ribbon item registry is append-only — warned in the
  log with the restart remedy), dropdown reordering, removed dropdown separators, declared-position
  placement of in-session adds, slideout membership changes.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** earlier "composites are restart-only" guidance.

## `availability` presets
- **Date / task:** pre-TASK-060 (established soft-fail precedent)
- **Rule now:** `huml.md` › Ribbon; `huml-schema.md` cites it as the string+parser pattern.
- **Why:** `availability` is a plain `string?` on `ButtonConfig`/`PulldownItem`, parsed by
  `AvailabilityPresetParser.TryParse` in Core; unrecognised → `Log.Warning` + `document-open`. Values:
  `document-open` (default, ≥1 document open), `always` (app-level tools or URL links), `active-view`
  (active graphical view), `selection` (≥1 element selected), `no-document` (rare). Applies to
  `push` and `resource-link`, top-level and inside pulldowns.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## `help-url`
- **Date / task:** —
- **Rule now:** `huml.md` › Ribbon.
- **Why:** wires Revit's built-in tooltip help link (the "?" affordance) on `ButtonConfig` and
  `PulldownItem`. Absolute `http`/`https` only; `file:` rejected (unlike `resource-link`'s `url`);
  invalid → ignored with a warning.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Per-button `highlight` overrides
- **Date / task:** TASK-058 (also TASK-060, TASK-099)
- **Rule now:** `huml.md` › Ribbon; `huml-schema.md` › string-vs-converter trade-off.
- **Why:** per-button/per-item `highlight` overrides the module-level default: omitted → inherit;
  `none` → suppress even if the module sets one; `new`/`updated` → flag just this item. Applies to
  `push`/`resource-link` buttons — top-level, inside a `stack`, or as a dropdown item. The composite
  face is not individually overridable. An unrecognised value warns and defaults to `none`
  (TASK-060); for a per-button value this is indistinguishable from an explicit `none`, so it
  suppresses the badge rather than inheriting — narrower than `availability`'s fallback, which can
  distinguish omitted from invalid.
- **Evidence:** `HumlConverterDirectTests`.
- **Rejected:** see "Converter vs string+parser" below.
- **Superseded entries:** —

## Update-source HUML surfaces
- **Date / task:** RV1-F · TASK-091 (also TASK-040, TASK-092)
- **Rule now:** `huml.md` › config.huml and update sidecars; `huml-schema.md` › Config and update sources.
- **Why:** `sources::` in `config.huml` is a list of flat `UpdateSourceConfig` POCOs
  (`Config/UpdateSourceConfig.cs`) discriminated by a plain `type:` string (`github-repo` / `path`) —
  deliberately no polymorphic deserialisation. Validation in `UpdateSourceConfig.Validate()`;
  `CoreConfig.Normalize` soft-skips invalid entries (config never hard-fails, TASK-040).
  `check-for-updates: true` is the sibling bool. `store-url` deprecated: parses, warns, cleared.
  Update sidecar `{asset-basename}.huml` (file-server sources only) — `UpdateSidecar` POCO in
  `Updates/FileSystemSource.cs`, same field types as `ModuleManifest` (Guid needs `GuidConverter`;
  `min-revit-version` int, `max-revit-version` int?; plus `release-notes`). Optional; a broken sidecar
  only downgrades the entry to asset-name-derived — never drops the asset (a bad sidecar must not
  hide an update). Every module.huml parse goes through `ManifestHuml.Options` since TASK-092.
- **Evidence:** schema doc `docs/conventions/core-config.md`; design
  `docs/decisions/2026-07-05-update-sources-model.md`.
- **Rejected:** polymorphic source deserialisation.
- **Superseded entries:** —

## Huml.Net version history
- **Date / task:** TASK-060 (issue filed), 0.2.0-beta.2 bump
- **Rule now:** current pin in `Directory.Packages.props` (0.2.0-beta.2 as of 2026-11); API usage in
  the `huml-dotnet` skill.
- **Why:** 0.2.0-beta.2 is additive over 0.2.0-beta.1. It added `HumlConverterFactory` (abstract base
  producing a different concrete `HumlConverter` per requested type, mirroring STJ's
  `JsonConverterFactory`; only needed when one converter implementation must serve many unrelated
  types — for a single fixed type keep `HumlConverter<T>`). And a converter registered for `T` now
  applies to `T?`: `ConverterCache` unwraps `Nullable<T>`. Fixes
  [primeBeri/huml-dotnet#30](https://github.com/primeBeri/huml-dotnet/issues/30), filed from this repo
  while building `HighlightModeConverter` for TASK-060. Do not add a `CanConvert` override for nullable
  resolution on beta.2+. Carried over from beta.1: no native Guid support — `GuidConverter` still
  required (Guid does not implement `IConvertible`).
- **Evidence:** On 0.2.0-beta.1, `HumlConverter<T>.CanConvert` defaulted to an exact
  `typeToConvert == typeof(T)` match and silently missed `T?` unless overridden. The override
  workaround was investigated in depth (safe via `ConverterCache.TryGet`'s polymorphic dispatch,
  cross-checked against System.Text.Json's identical `JsonConverter<TEnum>`-vs-`TEnum?` limitation)
  and reported upstream rather than kept; `HighlightModeConverter`'s `CanConvert` override was removed
  after the bump.
- **Rejected:** keeping a permanent local `CanConvert` workaround.
- **Superseded entries:** —

## Huml.Net 0.2.0-rc.2 · the RAD·kit issues fixed upstream
- **Date / task:** 2026-12-10 · TASK-153
- **Rule now:** the `huml-dotnet` skill (measured on rc.2; file a Huml.Net bug upstream before or alongside any
  workaround, and name the issue in the workaround's comment).
- **Why:** re-measuring rc.1 found seven limitations, filed as huml-dotnet #53-#59; rc.2 fixed #53-#58 with no API
  change (#59 needs new API, so it waits for 0.2.1). Earlier notes had gone stale unnoticed (`init` setters, records
  and `TimeSpan` already bound on rc.1), and the workarounds had piled up with nobody upstream aware.
- **Evidence:** the upgrade broke nothing in the suite (1234 green before any change). Two new rc.2 shapes needed
  code: an integer above `long.MaxValue` now arrives as a `ulong`, so `LenientEnumConverter` (`Convert.ToInt64`
  overflowed) and `SettingsTree` (rejected the node kind) were fixed test-first.
- **Rejected:** removing `GuidConverter` (the built-in error omits the value; #63 asks for it); writing `nan` and
  huge `ulong`s natively in settings (text keeps files loadable by an rc.1 Core, and both forms read); removing
  `SettingsTree` (#58 removed its first reason, but it carries the settings contract).
- **Superseded entries:** "Huml.Net version history" above, for the pin.

## Deferred package updates note (moved out; not HUML)
- **Date / task:** as of 2026-06-15
- **Rule now:** not a HUML rule; belongs with build/package policy (`.claude/rules/build.md`) if kept.
- **Why:** Nice3point.Revit.Toolkit / Extensions — latest was `2027.0.x` (Revit 2027 line). Staying on
  `2026.1.0`; no `2026.x` patch existed. Bump when targeting Revit 2027.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Decide the failure mode · implicit hard-fail of native enums
- **Date / task:** TASK-058 (bug introduced), TASK-060, TASK-061
- **Rule now:** `huml-schema.md` › Decide the failure mode.
- **Why:** a native enum with no custom converter throws `HumlDeserializeException` on an unrecognised
  member during Step 1 of `ModuleLoader.LoadModule` (deserialising the entire manifest), before
  `Validate()`, `ValidateRibbon()` or the ribbon builder's per-button error isolation run. So a typo in
  `ModuleHighlightMode Highlight` on `ButtonConfig` (added in TASK-058) took down the whole module,
  exactly like a typo in `guid`. "If a field is declared as a plain C# enum with no converter, you have
  chosen hard-fail-the-module, whether or not you meant to."
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## `LenientEnumConverterFactory`
- **Date / task:** TASK-061 (superseding TASK-060's bespoke `HighlightModeConverter`); integer fix
  TASK-063 (QC-01)
- **Rule now:** `huml-schema.md` › add a factory branch; never `Enum.IsDefined` with a boxed `long`.
- **Why:** one `HumlConverterFactory` (Huml.Net 0.2.0-beta.2+) serves every soft-fail enum.
  `LenientEnumConverter<TEnum>` returns a fixed fallback (`ModuleStatus` → `Development`,
  `ModuleHighlightMode` → `None`); `LenientNullableEnumConverter<TEnum>` returns `null`
  (`RadKitLogLevel?` → inherit-global). Both build the accepted-name map from
  `HumlNamingPolicy.KebabCase.ConvertName(member.ToString())` over `Enum.GetValues<TEnum>()`, kept in
  lockstep with Huml.Net's `EnumNameCache` (same `PropertyNamingPolicy`). Integer scalars are accepted
  (`status: 2` → `Production`) via a `Dictionary<long, TEnum>` built with `Convert.ToInt64(member)`.
  The original integer branch used `Enum.IsDefined(Type, object)` with a boxed `long`, which throws
  `ArgumentException` whenever the box type differs from the underlying type (`int` here), so every
  integer scalar hard-failed, valid or not (QC-01, fixed TASK-063). Issue #30 was filed anticipating
  exactly this factory shape for the broader audit.
- **Evidence:** `HumlConverterDirectTests` pins every `Read` branch (string / integer valid +
  out-of-range / null / wrong node kind) for both lenient converters and `GuidConverter`.
- **Rejected:** one bespoke converter class per enum.
- **Superseded entries:** TASK-060 `HighlightModeConverter`.

## Converter vs string+parser trade-off
- **Date / task:** TASK-060, TASK-061
- **Rule now:** `huml-schema.md` › Alternative (string?+TryParse).
- **Why:** a converter keeps the field a real enum end-to-end, but `Read()` receives only the value
  node — no key — and, returning a non-nullable `T`, cannot signal "leave this null" for a nullable
  target; so an invalid value on a nullable per-button field becomes indistinguishable from an explicit
  `none`. A string+parser preserves the distinction (raw string available where it is resolved) at the
  cost of the field not being a real enum in the SDK model. Mitigated, not eliminated, when "absent" is
  itself the safe fallback (`LogLevel` via `LenientNullableEnumConverter`). It does not help
  `Highlight`, where `None` is a real member distinct from "no override"; that ambiguity was accepted
  for TASK-060 and comes from the nullable-target/non-nullable-Read mismatch, not the converter class.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Actionable error messages
- **Date / task:** TASK-061
- **Rule now:** `huml-schema.md` › Error messages reach the module author.
- **Why:** `HumlDeserializeException.Message` is usually already good (`"Key 'highlight': Value
  \"updated\" is not a valid member of enum 'ModuleHighlightMode'."`). Before TASK-061 only the generic
  wrapper ("Failed to parse module.huml" etc.) reached the Module Management dialog; detail was only in
  the Serilog file sink / Output window Log pane. TASK-061 made every exception-bearing `SetError` call
  in `ModuleLoader.LoadModule` (Step 1 parse, shadow copy, assembly load/instantiate, `OnLoad`) fold
  `ex.Message` into `record.ErrorMessage` — the field `ModuleManagementDialog.BuildModuleRow` binds (it
  never reads `record.Error`). `GuidConverter.Read` was changed to throw a message naming the bad value
  and line (previously a context-free `Guid.Parse` `FormatException`).
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Schema-wide failure-mode audit
- **Date / task:** TASK-060, TASK-061 (gates enforced TASK-062, TASK-079)
- **Rule now:** per-field doc comments in `ModuleManifest.cs`, `ButtonConfig.cs`, `PulldownItem.cs`,
  `RibbonConfig.cs`; summary in `huml-schema.md`.
- **Why:** audit table at the time:
  - `ModuleManifest.Highlight`: implicit hard-fail → soft-fail (factory, TASK-060 → TASK-061).
  - `ButtonConfig`/`PulldownItem.Highlight`: implicit hard-fail → soft-fail (nullable auto-unwrap).
  - `ModuleManifest.Status`: → soft-fail (`LenientEnumConverter<ModuleStatus>`).
  - `ModuleManifest.LogLevel`: → soft-fail (`LenientNullableEnumConverter<RadKitLogLevel>`).
  - `ButtonConfig`/`PulldownItem.Type`: kept hard-fail deliberately — structural discriminator, no safe
    default; fixed via actionable messages instead.
  - `Guid`, `Id`, `Assembly`, `EntryType`: kept hard-fail (identity).
  - `MinCoreVersion`, `MinRevitVersion`, `MaxRevitVersion`: hard-fail, unenforced gap until RV1-C, now
    enforced by `ModuleCompatibilityGate` (Core, TASK-079/062), called from `LoadModule` after
    `Validate()`, before shadow copy/assembly load. Environment comparisons deliberately live in the
    gate, not `Validate()` (pure manifest shape). See `.claude/rules/loader.md`,
    `docs/conventions/versioning.md`.
  - `Availability`: soft-fail, unchanged (`AvailabilityPresetParser.TryParse`).
  - `PanelConfig.Order`: implicit hard-fail kept deliberately — non-numeric `order:` is a HUML authoring
    error, not a realistic typo class; not worth a converter.
  - Other fields (`Name`, `Text`, `Tooltip`, `Icon`, `Url`, `HelpUrl`, `Command`…): plain strings or
    non-fatally validated by `ValidateRibbon()`.
  No field moved the other direction (soft → hard).
- **Evidence:** `HumlConverterDirectTests`, `ModuleManifestValidationTests`.
- **Rejected:** —
- **Superseded entries:** —

## Huml.Net 0.2.0-rc.3 · integer literals and named values (TASK-153, 2026-12-17)

rc.3 made one breaking change: an integer property refuses a literal with a decimal point or exponent (`2025.0`, `1e3`), as System.Text.Json does, where rc.2 rounded it half-to-even. It also made conversion errors name the value (huml-dotnet #63). Measured through RAD·kit's own paths (`HumlValueErrorTests`, red on rc.2): a manifest's `min-revit-version: 2025.0` now keeps the module out with a parse error naming the key, and `config.huml`'s `log-buffer-size: 1e4` makes the whole file fall back to defaults, as any unreadable value already did. No shipped `.huml` writes an integer as a float, and the existing suite (golden corpus included) passed unchanged on rc.3. `GuidConverter` existed only to name the bad value; with #63 shipped it was deleted, and a malformed guid's error still names it. Not changed: `SettingsTree` (module settings, decision-030) still accepts a whole `3.0` for an integer setting, left to the owner.

## Huml.Net 0.2.0 stable (TASK-153, 2026-12-17)

Adopted the first stable release the day it reached NuGet. It fixed the four points RAD·kit reported on rc.3: errors show a number as written (`2025.0`, not `2025`), a converter's exception arrives as a `HumlDeserializeException` with key and position, parse errors use the same `[line N, col M]` prefix, and the AOT warnings no longer name a future API. `HumlValueErrorTests` now also asserts the literal as written (red on rc.3). Nothing in RAD·kit depended on the changed behaviour: its one converter never throws and no code matches message location text.

## Module settings follow the integer-literal rule (TASK-384, 2026-12-17)

The owner chose consistency (MANUAL-CHECKS item 3, B): `SettingsTree.ToNumber` now refuses any finite double or decimal for an integer property, so a hand-written `3.0` or `1e3` keeps that key's default with the per-key warning, as `3.5` already did. `nan` and `inf` still fail as overflow, keeping their reason. The warning names the form, not the value, because the parsed double prints `3.0` as `3`: the same trap reported upstream for rc.3. Rejected: keeping the leniency (owner's call), and failing the whole file (settings bind per key by design, decision-030). Supersedes the 'not changed' line in the entry above.
