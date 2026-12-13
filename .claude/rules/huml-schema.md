---
paths:
  - "src/RadKit.Revit.SDK/ModuleManifest.cs"
  - "src/RadKit.Revit.SDK/ModuleStatus.cs"
  - "src/RadKit.Revit.SDK/RadKitLogLevel.cs"
  - "src/RadKit.Revit.SDK/Config/**"
  - "**/Loader/ManifestHuml.cs"
  - "**/Loader/LenientEnumConverter.cs"
  - "**/Loader/GuidConverter.cs"
  - "**/Loader/ModuleLoader.cs"
  - "**/Config/CoreConfig.cs"
  - "**/Config/UpdateSourceConfig.cs"
  - "**/Config/ConfigLoader.cs"
  - "**/Updates/FileSystemSource.cs"
  - "**/HumlConverterDirectTests.cs"
  - "**/ModuleManifest*Tests.cs"
---

# HUML schema in C# — failure modes and converters

`.huml` syntax and authoring: `.claude/rules/huml.md`. Which `HumlOptions` to use, POCO constraints and
converter mechanics: the `huml-dotnet` skill. Background and the Huml.Net version story:
`.claude/history/rules/huml.md`.

## Decide the failure mode of every new or changed field

Write the answer to "what happens when this value is missing or wrong?" in the property's doc
comment; never let it fall out of the C# type.

- **`key: null` sets even a non-nullable reference property to null**, past its initialiser. Normalise a new list or
  string field from null before anything reads it, as `CoreConfig.Normalize` does (TASK-282).

- **Soft-fail the element** (warn, apply a safe default, the rest of the module loads) for cosmetic or
  advisory fields: badges, tooltips, availability presets, log level, the module's own `version` (TASK-189).
- **Hard-fail the module** (`ModuleState.Error` via `SetError`) for fields that change identity or
  semantics: `guid`, `id`, `assembly`, `entry-type`, the version gates, a button's `type`.
- **A plain enum property with no converter is implicitly hard-fail** — Huml.Net throws on an unknown
  member while deserialising the whole manifest, before `Validate()`, `ValidateRibbon()` or per-button
  isolation run, so one cosmetic typo takes the module down.
- **For a soft-fail enum, add a branch to `LenientEnumConverterFactory`**
  (`Loader/LenientEnumConverter.cs`): `LenientEnumConverter<T>` for a fixed fallback member,
  `LenientNullableEnumConverter<T>` (claim `T?` directly) when "absent" is the safe fallback. Never
  write another bespoke converter class.
- Alternative: model the field as `string?` and parse downstream with a `TryParse` helper that warns
  and defaults (the `availability` / `AvailabilityPresetParser` pattern). Choose this when "invalid"
  must stay distinguishable from an explicit member — a converter's `Read` sees no key and cannot
  return "leave null" for a non-nullable `T`, which is why a bad per-button `highlight` reads as `None`.
- **Never use `Enum.IsDefined(Type, object)` with a boxed `long`** to validate integer scalars — it
  throws whenever the box type differs from the underlying type; resolve via a
  `Dictionary<long, TEnum>` built with `Convert.ToInt64(member)`.
- Accepted enum names must come from `HumlNamingPolicy.KebabCase.ConvertName(member.ToString())`, so
  the lenient path accepts exactly what native deserialisation would.
- **Extend `HumlConverterDirectTests`** (string / int valid + out-of-range / null / wrong node kind)
  for every new lenient enum.
- Register manifest converters **only in `ManifestHuml.Options`** — every `module.huml` and sidecar
  parse goes through it; a call-site converter splits the format.
- Environment comparisons (Core/Revit version) belong in `ModuleCompatibilityGate`, not in
  `ModuleManifest.Validate()`, which stays pure manifest-shape. See `.claude/rules/loader-gate.md`.
- Renaming an enum member renames its HUML value: keep the old spelling working or accept that it
  soft-fails (`update-available` → `updated` did the latter).

## Error messages reach the module author

- Fold `ex.Message` into the message given to `SetError` — the Module Management dialog renders only
  `record.ErrorMessage`, never `record.Error`, so a generic "Failed to parse module.huml" hides the
  field, value and line.
- A converter that throws must name the bad value and `node.Line` (as `GuidConverter.Read` does).
- Follow `Validate()`'s pattern: `"Invalid module.huml: " + string.Join(...)` with specifics.

## Config and update sources

- `sources::` holds flat `UpdateSourceConfig` records discriminated by a plain `type:` string —
  **no polymorphic deserialisation**. Validate in `UpdateSourceConfig.Validate()`;
  `CoreConfig.Normalize` soft-skips invalid entries, because config never hard-fails.
- `UpdateSidecar` (`Updates/FileSystemSource.cs`) mirrors `ModuleManifest` field types and needs
  `GuidConverter`; a parse failure must downgrade the entry, never drop the asset.
